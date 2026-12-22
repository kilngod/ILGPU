// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: RocmWarpPrimitiveTests.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPU;
using ILGPUC.Backends;
using ILGPUC.Backends.ROCm;
using ILGPUC.Tests.Framework;
using System;
using System.Reflection;
using Xunit;

namespace ILGPUC.Tests.IRTests;

public sealed class RocmWarpPrimitiveTests
{
    [Theory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public void SideEffectsAndTypedOperandsSurviveRewrites(OptimizationLevel level)
    {
        foreach (var (method, builtin) in new[]
        {
            (nameof(Transpose), "__builtin_amdgcn_global_load_tr_b64_v2i32"),
            (nameof(SparseHalf), "__builtin_amdgcn_swmmac_f32_16x16x32_f16_w32"),
            (nameof(SparseBfloat), "__builtin_amdgcn_swmmac_f32_16x16x32_bf16_w32"),
        })
        {
            string source = Source(method, level, "gfx1201");
            Assert.Contains(builtin, source);
        }
        string prefetch = Source(nameof(Prefetch), level, "gfx1201");
        Assert.Equal(2, prefetch.Split("s_prefetch_inst_pc_rel").Length - 1);
        Assert.Contains("s_getreg_b32", prefetch);
        Assert.Contains("s_setreg_b32", prefetch);
        Assert.Contains("108, null, 0", prefetch);
        Assert.Contains("\\n", prefetch);
    }

    [Theory]
    [InlineData("gfx1100")]
    [InlineData("gfx1250")]
    public void OtherTargetsRejectInsteadOfSubstituting(string architecture)
    {
        Assert.ThrowsAny<Exception>(() => Source(nameof(Transpose),
            OptimizationLevel.O1, architecture));
        Assert.ThrowsAny<Exception>(() => Source(nameof(SparseBfloat),
            OptimizationLevel.O1, architecture));
        Assert.ThrowsAny<Exception>(() => Source(nameof(Prefetch),
            OptimizationLevel.O1, architecture));
    }

    [Theory]
    [InlineData(BackendType.CPU)]
    [InlineData(BackendType.Cuda)]
    [InlineData(BackendType.OpenCL)]
    [InlineData(BackendType.Metal)]
    public void OtherBackendsReject(BackendType backend)
    {
        using var helper = new CompilationHelper(backend);
        Assert.ThrowsAny<Exception>(() => helper.GenerateBackendCode(
            Method(nameof(Transpose)), backend));
    }

    private static MethodInfo Method(string name) =>
        typeof(RocmWarpPrimitiveTests).GetMethod(name,
            BindingFlags.NonPublic | BindingFlags.Static)!;

    private static string Source(string method, OptimizationLevel level, string arch)
    {
        using var helper = new CompilationHelper(BackendType.ROCm);
        return helper.GenerateBackendCode(Method(method), new ROCmBackend(arch),
            new CompilationProperties(OptimizationLevel: level)).SourceCode;
    }

    private static void Transpose(ArrayView<int> a, ArrayView<int> output)
    {
        var value = Warp.LoadTransposedBytesGfx12(ref a[Warp.LaneIndex * 16]);
        output[Warp.LaneIndex * 2] = value.X;
        output[Warp.LaneIndex * 2 + 1] = value.Y;
    }

    private static void Prefetch(ArrayView<int> a, ArrayView<int> output)
    {
        Warp.PrefetchNextInstructionLineGfx12();
        output[0] = a[0];
        Warp.PrefetchNextInstructionLineGfx12();
    }

    private static void SparseHalf(ArrayView<float> output)
    {
        var d = Warp.SparseWmmaFp16F32Wave32Gfx12(default, default, default, 0x4444);
        output[0] = d.Slot0;
    }

    private static void SparseBfloat(ArrayView<float> output)
    {
        var d = Warp.SparseWmmaBf16F32Wave32Gfx12(default, default, default, 0x4444);
        output[0] = d.Slot0;
    }
}
