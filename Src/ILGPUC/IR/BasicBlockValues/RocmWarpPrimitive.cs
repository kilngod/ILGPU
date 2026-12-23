// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: RocmWarpPrimitive.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPUC.IR.ModuleValues;

namespace ILGPUC.IR.BasicBlockValues;

/// <summary>Nonportable wave operations with memory/convergence effects.</summary>
enum RocmWarpOperation
{
    TransposeBytes,
    SparseBf16,
    SparseFp16,
    PrefetchNextLine,
    DenseInt4,
    Dot4Int8,
    SparseInt4,
    SparseInt8,
    PrefetchNamed,
    PrefetchTarget,
    LoadAcquireAgent,
    StoreReleaseAgent,
    LoadAcquireSystem,
    StoreReleaseSystem,
    SparseE4M3E4M3,
    SparseE4M3E5M2,
    SparseE5M2E4M3,
    SparseE5M2E5M2,
    SparseFp16Acc16,
    SparseBf16Acc16,
}

/// <summary>
/// A side-effecting wave primitive. MemoryValue prevents speculative movement,
/// dead-call removal and if-conversion across its memory/convergence contract.
/// </summary>
sealed partial class RocmWarpPrimitive : MemoryValue
{
    public RocmWarpPrimitive(in BasicBlockValueInitializer initializer,
        TypeValue type, RocmWarpOperation operation, ref ValueBuilderList operands)
        : base(initializer, type)
    {
        Operation = operation;
        Seal(ref operands);
    }

    public RocmWarpOperation Operation { get; }

    public override Value? Rewrite<TRewriter>(in TRewriter rewriter)
    {
        var operands = ValueBuilderList.Create(
            rewriter.Builder.Generation, Values.Length);
        foreach (var operand in Values)
            operands.Add(rewriter.Rewrite(operand));
        return rewriter.Builder.CreateRocmWarpPrimitive(
            Location, (TypeValue)rewriter.Rewrite(Type)!, Operation, ref operands);
    }

    protected override string ToPrefixString() => $"rocm_wave_{Operation}";
    protected override string ToArgString() => ToArgString(0);
}
