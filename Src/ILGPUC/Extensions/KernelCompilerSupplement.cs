// Copyright (c) 2026 ILGPU Project. Distributed under the repository license.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading;
using ILGPUC.Backends;
using ILGPUC.IR;
using ILGPUC.IR.BasicBlockValues;
using ILGPUC.IR.MethodValues;
using ILGPUC.IR.ModuleValues;
using ILGPUC.IR.PureValues;
using Module = ILGPUC.IR.ModuleValues.Module;

namespace ILGPUC.Extensions;

#pragma warning disable CA1515 // These contracts are consumed by external compiler supplements.

/// <summary>
/// Supplements the shared compiler with external target lowering and emission.
/// The result is provider-defined and need not contain C-style source.
/// </summary>
/// <typeparam name="TResult">The provider's compilation result.</typeparam>
public interface IKernelCompilerSupplement<out TResult>
{
    /// <summary>Gets the namespaced identity used in diagnostics.</summary>
    string Id { get; }

    /// <summary>Consumes read-only IR before any GPU backend transforms.</summary>
    TResult Compile(KernelSupplementContext context);
}

/// <summary>Selects an explicit shared-compiler handoff point.</summary>
public enum KernelSupplementStage
{
    /// <summary>Immediately after frontend construction, before global optimization.</summary>
    AfterFrontend,
    /// <summary>After existing portable optimizations, before backend legalization.</summary>
    AfterPortableOptimization,
}

/// <summary>
/// Minimal in-process entry point for explicitly selected external supplements.
/// Built-in compilation and launch paths are unaffected.
/// </summary>
public static class KernelCompilerSupplementHost
{
    /// <summary>
    /// Compiles through the canonical frontend and invokes a provider before GPU lowering.
    /// FrontendBackend selects existing intrinsic-resolution semantics only; it does not
    /// register a device or constrain the provider's output language or execution topology.
    /// </summary>
    public static TResult Compile<TResult>(
        MethodInfo method,
        IKernelCompilerSupplement<TResult> supplement,
        BackendType frontendBackend,
        KernelSupplementStage stage = KernelSupplementStage.AfterPortableOptimization,
        CompilationProperties? properties = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(method);
        ArgumentNullException.ThrowIfNull(supplement);
        ArgumentException.ThrowIfNullOrWhiteSpace(supplement.Id);
        if (!Enum.IsDefined(frontendBackend))
            throw new ArgumentOutOfRangeException(nameof(frontendBackend));
        if (!Enum.IsDefined(stage))
            throw new ArgumentOutOfRangeException(nameof(stage));
        if (!method.IsStatic || method.ContainsGenericParameters)
            throw new NotSupportedException("An external entry point must be a closed static method.");
        cancellationToken.ThrowIfCancellationRequested();
        properties ??= new CompilationProperties();
        var compiler = new KernelCompiler(properties);
        Module module;
        try
        {
            module = compiler.CompileMethodToModule(
                method, frontendBackend,
                runOptimizations: stage == KernelSupplementStage.AfterPortableOptimization);
        }
        catch (InternalCompilerException exception) when (exception.InnerException is NotSupportedException unsupported)
        {
            // Keep canonical frontend diagnostics/source location while distinguishing
            // an unsupported input from an external supplement implementation failure.
            throw new NotSupportedException($"{exception.Message}: {unsupported.Message}", exception);
        }
        cancellationToken.ThrowIfCancellationRequested();
        var context = new KernelSupplementContext(method, module, stage, cancellationToken);
        try
        {
            return supplement.Compile(context);
        }
        finally
        {
            context.Invalidate();
        }
    }
}

/// <summary>
/// A compilation-scoped read-only view over the canonical IR. Views become invalid
/// when the supplement returns; providers must not retain compiler state in results.
/// This first surface supports inspection, not arbitrary IR rewriting.
/// </summary>
public sealed class KernelSupplementContext
{
    private readonly Module _module;
    private bool _active = true;

    internal KernelSupplementContext(MethodInfo method, Module module,
        KernelSupplementStage stage, CancellationToken cancellationToken)
    {
        SourceMethod = method;
        _module = module;
        Stage = stage;
        CancellationToken = cancellationToken;
    }

    /// <summary>Gets the original closed static method.</summary>
    public MethodInfo SourceMethod { get; }
    /// <summary>Gets the actual handoff stage.</summary>
    public KernelSupplementStage Stage { get; }
    /// <summary>Gets the compilation cancellation token.</summary>
    public CancellationToken CancellationToken { get; }
    /// <summary>Gets the canonical entry point.</summary>
    public KernelMethodView EntryPoint
    {
        get { CheckActive(); return new(this, _module.EntryPoint!); }
    }

    /// <summary>Writes diagnostic IR without reparsing text for code generation.</summary>
    public void WriteIR(TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        CheckActive();
        _module.Dump(writer);
    }

    internal void CheckActive()
    {
        ObjectDisposedException.ThrowIf(!_active, this);
        CancellationToken.ThrowIfCancellationRequested();
    }

    internal void Invalidate() => _active = false;
}

/// <summary>A read-only canonical method view.</summary>
public sealed class KernelMethodView
{
    private readonly KernelSupplementContext _context;
    private readonly Method _method;
    internal KernelMethodView(KernelSupplementContext context, Method method)
        { _context = context; _method = method; }
    /// <summary>Gets the number of parameters.</summary>
    public int ParameterCount { get { _context.CheckActive(); return _method.NumParameters; } }
    /// <summary>Gets the number of reachable basic blocks.</summary>
    public int BlockCount { get { _context.CheckActive(); return _method.Blocks.Count; } }
    /// <summary>Gets the canonical entry block independently of traversal order.</summary>
    public KernelBlockView EntryBlock { get { _context.CheckActive(); return new(_context, _method.Blocks.EntryBlock); } }
    /// <summary>Gets a parameter by position.</summary>
    public KernelValueView GetParameter(int index)
    {
        _context.CheckActive();
        if ((uint)index >= (uint)_method.NumParameters) throw new ArgumentOutOfRangeException(nameof(index));
        return new(_context, _method.Parameters[index]);
    }
    /// <summary>Gets a block in canonical traversal order.</summary>
    public KernelBlockView GetBlock(int index)
    {
        _context.CheckActive();
        if ((uint)index >= (uint)_method.Blocks.Count) throw new ArgumentOutOfRangeException(nameof(index));
        return new(_context, _method.Blocks[index]);
    }
}

/// <summary>A read-only block view, including all effectful values.</summary>
public sealed class KernelBlockView
{
    private readonly KernelSupplementContext _context;
    private readonly BasicBlock _block;
    internal KernelBlockView(KernelSupplementContext context, BasicBlock block)
        { _context = context; _block = block; }
    /// <summary>Gets the compilation-local block identity.</summary>
    public long Id { get { _context.CheckActive(); return _block.Id.Value; } }
    /// <summary>Gets the successor count; conditional order is true then false.</summary>
    public int SuccessorCount { get { _context.CheckActive(); return _block.Successors.Length; } }
    /// <summary>Gets a canonical successor without exposing mutable IR.</summary>
    public KernelBlockView GetSuccessor(int index)
    {
        _context.CheckActive();
        if ((uint)index >= (uint)_block.Successors.Length) throw new ArgumentOutOfRangeException(nameof(index));
        return new(_context, _block.Successors[index]);
    }
    /// <summary>Gets the canonical termination kind.</summary>
    public string Termination { get { _context.CheckActive(); return _block.TerminationKind.ToString(); } }
    /// <summary>Gets the termination operand when present.</summary>
    public KernelValueView? TerminationValue
    {
        get { _context.CheckActive(); return _block.TerminationValue is { } value ? new(_context, value) : null; }
    }
    /// <summary>Enumerates block values so unsupported effects cannot be ignored.</summary>
    public IReadOnlyList<KernelValueView> Values
    {
        get
        {
            _context.CheckActive();
            var values = new List<KernelValueView>(_block.BasicBlockValues.Count);
            foreach (var entry in _block.BasicBlockValues)
            {
                _context.CheckActive();
                values.Add(new(_context, entry.Value));
            }
            return values;
        }
    }
}

/// <summary>
/// Read-only value inspection without publishing the internal mutable IR hierarchy.
/// Unrecognized operations remain visible by canonical kind and must be rejected by
/// supplements that cannot preserve their semantics.
/// </summary>
public sealed class KernelValueView
{
    private readonly KernelSupplementContext _context;
    private readonly Value _value;
    internal KernelValueView(KernelSupplementContext context, Value value)
        { _context = context; _value = value; }
    /// <summary>Gets a compilation-local value identity.</summary>
    public long Id { get { _context.CheckActive(); return _value.Id.Value; } }
    /// <summary>Gets the canonical operation kind.</summary>
    public string Kind { get { _context.CheckActive(); return _value.ValueKind.ToString(); } }
    /// <summary>Gets the canonical basic scalar type or None for a non-scalar.</summary>
    public string ScalarType { get { _context.CheckActive(); return _value.Type.BasicValueType.ToString(); } }
    /// <summary>Gets the source location for diagnostics.</summary>
    public string Location { get { _context.CheckActive(); return _value.Location.FormatErrorMessage(string.Empty); } }
    /// <summary>Gets the operand count.</summary>
    public int OperandCount { get { _context.CheckActive(); return _value.Values.Length; } }
    /// <summary>Gets an operand.</summary>
    public KernelValueView GetOperand(int index)
    {
        _context.CheckActive();
        return new(_context, _value.Values[index]);
    }
    /// <summary>Gets the original managed call target, or null for a non-call or synthetic target.</summary>
    public MethodInfo? CalledMethod
    {
        get { _context.CheckActive(); return (_value as MethodCall)?.Target.Source as MethodInfo; }
    }
    /// <summary>Gets the parameter position, or null for other operations.</summary>
    public int? ParameterIndex { get { _context.CheckActive(); return (_value as Parameter)?.Index; } }
    /// <summary>Gets the binary arithmetic operation, or null.</summary>
    public string? BinaryOperation { get { _context.CheckActive(); return (_value as BinaryArithmeticValue)?.Kind.ToString(); } }
    /// <summary>Gets conversion signedness flags, or null for other operations.</summary>
    public string? ConversionFlags { get { _context.CheckActive(); return (_value as ConvertValue)?.Flags.ToString(); } }
    /// <summary>Gets comparison semantics, or null for other operations.</summary>
    public string? ComparisonOperation { get { _context.CheckActive(); return (_value as CompareValue)?.Kind.ToString(); } }
    /// <summary>Gets comparison flags, or null for other operations.</summary>
    public string? ComparisonFlags { get { _context.CheckActive(); return (_value as CompareValue)?.Flags.ToString(); } }
    /// <summary>Gets arithmetic flags, or null for non-arithmetic operations.</summary>
    public string? ArithmeticFlags { get { _context.CheckActive(); return (_value as ArithmeticValue)?.Flags.ToString(); } }
    /// <summary>Gets the raw primitive constant bits, or null for a non-constant.</summary>
    public long? ConstantBits { get { _context.CheckActive(); return (_value as PrimitiveValue)?.Box.RawValue; } }
    /// <summary>Gets a single structure field index, or null for other operations.</summary>
    public int? FieldIndex
    {
        get { _context.CheckActive(); return _value is GetField field && field.FieldSpan.Span == 1 ? field.FieldSpan.Index : null; }
    }
    /// <summary>Gets whether this is element addressing of a typed view, not a raw pointer.</summary>
    public bool IsViewAddress { get { _context.CheckActive(); return _value is LoadElementAddress { IsViewAccess: true }; } }
    /// <summary>Gets unary arithmetic semantics, or null for other operations.</summary>
    public string? UnaryOperation { get { _context.CheckActive(); return (_value as UnaryArithmeticValue)?.Kind.ToString(); } }
}
