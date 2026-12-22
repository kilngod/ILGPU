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
