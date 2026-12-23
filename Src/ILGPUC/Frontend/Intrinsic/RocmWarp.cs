// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: RocmWarp.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPUC.IR;
using ILGPUC.Util;
using ILGPUC.IR.BasicBlockValues;
using System;

namespace ILGPUC.Frontend.Intrinsic;

partial class Intrinsics
{
    private static Value? Warp_SparseWmmaFp16F16Wave32Gfx12(
        ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.SparseFp16Acc16, 4);
    private static Value? Warp_SparseWmmaBf16Bf16Wave32Gfx12(
        ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.SparseBf16Acc16, 4);

    private static Value? Warp_SparseWmmaE4M3E4M3F32Wave32Gfx12(
        ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.SparseE4M3E4M3, 4);
    private static Value? Warp_SparseWmmaE4M3E5M2F32Wave32Gfx12(
        ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.SparseE4M3E5M2, 4);
    private static Value? Warp_SparseWmmaE5M2E4M3F32Wave32Gfx12(
        ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.SparseE5M2E4M3, 4);
    private static Value? Warp_SparseWmmaE5M2E5M2F32Wave32Gfx12(
        ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.SparseE5M2E5M2, 4);

    private static Value? Atomic_LoadAcquireSystemGfx12(ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.LoadAcquireSystem, 1);
    private static Value? Atomic_StoreReleaseSystemGfx12(ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.StoreReleaseSystem, 2);
    private static Value? Atomic_LoadAcquireDeviceGfx12(ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.LoadAcquireAgent, 1);
    private static Value? Atomic_StoreReleaseDeviceGfx12(ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.StoreReleaseAgent, 2);
    private static Value? Warp_PrefetchInstructionsGfx12(ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.PrefetchNamed, 5);
    private static Value? Warp_MarkInstructionTargetGfx12(ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.PrefetchTarget, 1);
    private static Value? Warp_SparseWmmaInt8I32Wave32Gfx12(ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.SparseInt8, 4);
    private static Value? Warp_SparseWmmaInt4I32Wave32Gfx12(ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.SparseInt4, 4);
    private static Value? Warp_Dot4Int8WrapGfx12(ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.Dot4Int8, 3);
    private static Value? Warp_WmmaInt4I32Wave32Gfx12(ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.DenseInt4, 3);
    private static Value? Warp_LoadTransposedBytesGfx12(ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.TransposeBytes, 1);
    private static Value? Warp_SparseWmmaBf16F32Wave32Gfx12(ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.SparseBf16, 4);
    private static Value? Warp_SparseWmmaFp16F32Wave32Gfx12(ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.SparseFp16, 4);
    private static Value? Warp_PrefetchNextInstructionLineGfx12(
        ref InvocationContext c) =>
        BuildRocmWave(ref c, RocmWarpOperation.PrefetchNextLine, 0);

    private static Value? BuildRocmWave(ref InvocationContext c,
        RocmWarpOperation operation, int count)
    {
        if (c.BackendType != Backends.BackendType.ROCm)
            throw new NotSupportedException("ROCm wave primitive requires gfx1201.");
        var type = c.ModuleBuilder.CreateType(c.Method.GetReturnType());
        var operands = ValueBuilderList.Create(type.Generation, count);
        for (int i = 0; i < count; ++i)
            operands.Add(c.Pull());
        return c.Builder.CreateRocmWarpPrimitive(c.Location, type,
            operation, ref operands);
    }
}
