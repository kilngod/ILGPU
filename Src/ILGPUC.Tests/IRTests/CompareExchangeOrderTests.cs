// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: CompareExchangeOrderTests.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPU;
using ILGPUC.Backends;
using ILGPUC.IR;
using ILGPUC.IR.BasicBlockValues;
using ILGPUC.IR.PureValues;
using ILGPUC.IR.Transformations;
using ILGPUC.Tests.Framework;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using Xunit;

namespace ILGPUC.Tests.IRTests;

/// <summary>Checks the distinct ILGPU and framework CAS argument contracts.</summary>
public sealed class CompareExchangeOrderTests
{
    [Theory]
    [InlineData(false, OptimizationLevel.O0)]
    [InlineData(false, OptimizationLevel.O1)]
    [InlineData(false, OptimizationLevel.O2)]
    [InlineData(true, OptimizationLevel.O0)]
    [InlineData(true, OptimizationLevel.O1)]
    [InlineData(true, OptimizationLevel.O2)]
    public void UnsignedCasUsesSupportedHipInstruction(bool wide,
        OptimizationLevel optimization)
    {
        using var helper = new CompilationHelper(BackendType.ROCm);
        var method = typeof(CompareExchangeOrderTests).GetMethod(
            wide ? nameof(UnsignedLongKernel) : nameof(UnsignedKernel),
            BindingFlags.NonPublic | BindingFlags.Static)!;
        var result = helper.GenerateBackendCode(method, BackendType.ROCm,
            new CompilationProperties(OptimizationLevel: optimization));
        Assert.Contains("atomicCAS", result.SourceCode);
    }

    [Theory]
    [InlineData(false, OptimizationLevel.O0)]
    [InlineData(false, OptimizationLevel.O1)]
    [InlineData(false, OptimizationLevel.O2)]
    [InlineData(true, OptimizationLevel.O0)]
    [InlineData(true, OptimizationLevel.O1)]
    [InlineData(true, OptimizationLevel.O2)]
    public void CompareAndReplacementRetainTheirRoles(bool framework,
        OptimizationLevel optimization)
    {
        using var helper = new CompilationHelper(BackendType.ROCm);
        var properties = new CompilationProperties(OptimizationLevel: optimization);
        var method = typeof(CompareExchangeOrderTests).GetMethod(
            framework ? nameof(FrameworkKernel) : nameof(AtomicKernel),
            BindingFlags.NonPublic | BindingFlags.Static)!;
        var module = helper.CompileToModule(method, properties, BackendType.ROCm);
        var optimized = optimization.CreateTransformer().Apply(
            properties, new TypeInformationManager(), module);
        var atomics = new List<AtomicCAS>();
        foreach (var irMethod in optimized.Methods)
            irMethod.ForEachValue<AtomicCAS>(atomics.Add);
        var atomic = Assert.Single(atomics);
        Assert.Equal(37, Assert.IsType<PrimitiveValue>(atomic.Value).Int32Value);
        Assert.Equal(11, Assert.IsType<PrimitiveValue>(atomic.Compare).Int32Value);
    }

    internal static void AtomicKernel(ArrayView<int> values) =>
        values[1] = Atomic.CompareExchange(ref values[0], 11, 37);

    internal static void FrameworkKernel(ArrayView<int> values) =>
        values[1] = Interlocked.CompareExchange(ref values[0], 37, 11);

    internal static void UnsignedKernel(ArrayView<int> values) =>
        values[1] = unchecked((int)Atomic.CompareExchange(
            ref Unsafe.As<int, uint>(ref values[0]), 11u, 37u));

    internal static void UnsignedLongKernel(ArrayView<long> values) =>
        values[1] = unchecked((long)Atomic.CompareExchange(
            ref Unsafe.As<long, ulong>(ref values[0]), 11ul, 37ul));
}
