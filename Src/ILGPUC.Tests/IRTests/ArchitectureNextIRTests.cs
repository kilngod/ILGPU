// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: ArchitectureNextIRTests.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPU;
using ILGPUC.Backends;
using ILGPUC.Backends.ROCm;
using ILGPUC.IR;
using ILGPUC.IR.Analyses;
using ILGPUC.IR.BasicBlockValues;
using ILGPUC.IR.Transformations;
using ILGPUC.Tests.Framework;
using System;
using System.Collections.Generic;
using System.Reflection;
using Xunit;

namespace ILGPUC.Tests.IRTests;

public sealed class ArchitectureNextIRTests
{
    private static MethodInfo Method(string name) => typeof(ArchitectureNextIRTests)
        .GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic)!;
    private static string Source(string name, OptimizationLevel level)
    {
        using var helper = new CompilationHelper(BackendType.ROCm);
        return helper.GenerateBackendCode(Method(name), new ROCmBackend("gfx1201"),
            new CompilationProperties(OptimizationLevel: level)).SourceCode;
    }

    [Theory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public void PollLoadIsPlacedExactlyOnce(OptimizationLevel level)
    {
        using var helper = new CompilationHelper(BackendType.ROCm);
        var properties = new CompilationProperties(OptimizationLevel: level);
        var module = helper.CompileToModule(Method(nameof(Poll)), properties,
            BackendType.ROCm);
        var types = new TypeInformationManager();
        var optimized = level.CreateTransformer().Apply(properties, types, module);
        foreach (var method in optimized.Methods)
        {
            var seen = new HashSet<BasicBlockValue>();
            foreach (var block in CodePlacement.Create(method))
                foreach (var value in block.Values)
                    if (value is BasicBlockValue basic)
                        Assert.True(seen.Add(basic),
                            "Side effect placed more than once.");
        }
        Assert.Equal(1, Source(nameof(Poll), level)
            .Split("__hip_atomic_load").Length - 1);
    }

    [Theory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public void TypedMappingsAndScopesSurvive(OptimizationLevel level)
    {
        string source = Source(nameof(Publish), level);
        Assert.Contains("__ATOMIC_RELEASE, __HIP_MEMORY_SCOPE_AGENT", source);
        Assert.Contains("__ATOMIC_ACQUIRE, __HIP_MEMORY_SCOPE_AGENT", source);
        source = Source(nameof(SparseInt8), level);
        Assert.Contains("__builtin_amdgcn_swmmac_i32_16x16x32_iu8_w32", source);
        source = Source(nameof(Named), level);
        Assert.Contains("__ilgpu_pf_target_17", source);
        Assert.Contains("__ilgpu_pf_site_17_2_0_f_23", source);
    }

    [Theory]
    [InlineData(nameof(Dynamic))]
    [InlineData(nameof(Invalid))]
    [InlineData(nameof(TooManyLines))]
    public void InvalidHintsRejectBeforeNativeCompilation(string name)
    {
        Assert.ThrowsAny<Exception>(() => Source(name, OptimizationLevel.O1));
    }

    [Theory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public void SystemScopesAreNotAgentScopes(OptimizationLevel level)
    {
        string source = Source(nameof(SystemPublish), level);
        Assert.Contains("__ATOMIC_RELEASE, __HIP_MEMORY_SCOPE_SYSTEM", source);
        Assert.Contains("__ATOMIC_ACQUIRE, __HIP_MEMORY_SCOPE_SYSTEM", source);
        Assert.DoesNotContain("__HIP_MEMORY_SCOPE_AGENT", source);
        Assert.Equal(1, source.Split("__hip_atomic_load").Length - 1);
        Assert.Equal(1, source.Split("__hip_atomic_store").Length - 1);
    }
    private static void SystemPublish(ArrayView<int> flags, ArrayView<int> output)
    {
        Atomic.StoreReleaseSystemGfx12(ref flags[0], 1);
        output[0] = Atomic.LoadAcquireSystemGfx12(ref flags[0]);
    }
    private static void Poll(ArrayView<int> flags, ArrayView<int> output)
    {
        int observed = 0;
        for (int poll = 0; poll < 64; ++poll)
        {
            observed = Atomic.LoadAcquireDeviceGfx12(ref flags[0]);
            if (observed == 1) break;
        }
        output[0] = observed;
    }
    private static void Publish(ArrayView<int> flags, ArrayView<int> output)
    {
        Atomic.StoreReleaseDeviceGfx12(ref flags[0], 1);
        output[0] = Atomic.LoadAcquireDeviceGfx12(ref flags[0]);
    }
    private static void SparseInt8(ArrayView<int> output)
    {
        var d = Warp.SparseWmmaInt8I32Wave32Gfx12(default, default, default, 0x4444);
        output[0] = d.Slot0;
    }
    private static void Named(ArrayView<int> output)
    {
        Warp.PrefetchInstructionsGfx12(17, 2, 0, false, 23);
        Warp.MarkInstructionTargetGfx12(17);
        output[0] = 1;
    }
    private static void Dynamic(ArrayView<int> output)
    {
        Warp.PrefetchInstructionsGfx12(output[0], 2, 0, false, 23);
    }
    private static void TooManyLines(ArrayView<int> output)
    {
        Warp.PrefetchInstructionsGfx12(17, 33, 0, false, 23);
    }
    private static void Invalid(ArrayView<int> output)
    {
        Warp.PrefetchInstructionsGfx12(17, 0, 0, false, 23);
    }
    [Theory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public void SparseFp8PairsRetainTheirOwnBuiltins(OptimizationLevel level)
    {
        string source = Source(nameof(Fp8Pairs), level);
        foreach (string pair in new[] { "fp8_fp8", "fp8_bf8", "bf8_fp8", "bf8_bf8" })
            Assert.Contains("__builtin_amdgcn_swmmac_f32_16x16x32_" + pair, source);
    }
    private static void Fp8Pairs(ArrayView<float> output)
    {
        var a = default(WarpInt32x2);
        var b = default(WarpInt32x4);
        var c = default(WmmaFp32Fragment);
        output[0] = Warp.SparseWmmaE4M3E4M3F32Wave32Gfx12(a, b, c, 0x4444).Slot0;
        output[1] = Warp.SparseWmmaE4M3E5M2F32Wave32Gfx12(a, b, c, 0x4444).Slot0;
        output[2] = Warp.SparseWmmaE5M2E4M3F32Wave32Gfx12(a, b, c, 0x4444).Slot0;
        output[3] = Warp.SparseWmmaE5M2E5M2F32Wave32Gfx12(a, b, c, 0x4444).Slot0;
    }

    [Theory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public void ReducedAccumulatorsPreserveRaw16BitFragments(OptimizationLevel level)
    {
        string source = Source(nameof(Reduced), level);
        Assert.Contains("__builtin_amdgcn_swmmac_f16_16x16x32_f16_w32", source);
        Assert.Contains("__builtin_amdgcn_swmmac_bf16_16x16x32_bf16_w32", source);
    }
    private static void Reduced(ArrayView<short> output)
    {
        var a = default(WarpInt16x8);
        var b = default(WarpInt16x16);
        output[0] = Warp.SparseWmmaFp16F16Wave32Gfx12(a, b, a, 0x4444).Slot0;
        output[1] = Warp.SparseWmmaBf16Bf16Wave32Gfx12(a, b, a, 0x4444).Slot0;
    }

}
