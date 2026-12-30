// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: LoopRegionBoundaryTests.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPU;
using ILGPUC.Backends;
using ILGPUC.IR;
using ILGPUC.Tests.Framework;
using System;
using Regex = System.Text.RegularExpressions.Regex;
using Xunit;

namespace ILGPUC.Tests.BackendTests;

public sealed class LoopRegionBoundaryTests
{
    [Theory]
    [InlineData(BackendType.ROCm, OptimizationLevel.O0)]
    [InlineData(BackendType.ROCm, OptimizationLevel.O1)]
    [InlineData(BackendType.ROCm, OptimizationLevel.O2)]
    [InlineData(BackendType.Cuda, OptimizationLevel.O0)]
    [InlineData(BackendType.Cuda, OptimizationLevel.O1)]
    [InlineData(BackendType.Cuda, OptimizationLevel.O2)]
    [InlineData(BackendType.OpenCL, OptimizationLevel.O0)]
    [InlineData(BackendType.OpenCL, OptimizationLevel.O1)]
    [InlineData(BackendType.OpenCL, OptimizationLevel.O2)]
    [InlineData(BackendType.Metal, OptimizationLevel.O0)]
    [InlineData(BackendType.Metal, OptimizationLevel.O1)]
    [InlineData(BackendType.Metal, OptimizationLevel.O2)]
    public void BranchLoopsDoNotConsumeTheSharedBarrierAndOutput(
        BackendType backend, OptimizationLevel optimization)
    {
        using var helper = new CompilationHelper(backend);
        string source = helper.GenerateBackendCode(
            typeof(LoopRegionBoundaryKernel).GetMethod("Run")!, backend,
            new CompilationProperties { OptimizationLevel = optimization })
            .SourceCode;
        string barrier = backend switch
        {
            BackendType.Metal => "threadgroup_barrier(",
            BackendType.OpenCL => "barrier(",
            _ => "__syncthreads(",
        };
        int sync = source.IndexOf(barrier, StringComparison.Ordinal);
        Assert.True(sync >= 0, "Expected the group barrier in generated source.");
        Assert.Equal(1, ScopeDepth(source, sync));
        var store = Regex.Match(source[sync..],
            @"(?m)^\s*\*\([^;\r\n]+\)\s*=");
        Assert.True(store.Success, "Expected the common output store: " + source[sync..]);
        Assert.Equal(1, ScopeDepth(source, sync + store.Index));
    }

    private static int ScopeDepth(string source, int end)
    {
        int depth = 0;
        for (int i = 0; i < end; i++)
        {
            if (source[i] == '{') depth++;
            else if (source[i] == '}') depth--;
        }
        return depth;
    }
}

static class LoopRegionBoundaryKernel
{
    public static void Run(KernelIndex index, ArrayView<float> data,
        ArrayView<float> output, int seed)
    {
        int group = (int)index.GridIndex, lane = (int)index.GroupIndex;
        if (lane == 0)
        {
            for (int j = 0; j < 30; j++)
            {
                float value = seed * (group + 1) + j - 15f;
                data[group * 32 + j] = value > 0 ? value : 0;
            }
            float bias = 0;
            for (int j = 0; j < 30; j++) bias += data[group * 32 + j];
            data[96 + group] = bias;
            float scale = 0;
            for (int j = 0; j < 30; j++)
                scale += data[group * 32 + j] * (j - 12f) * .25f;
            data[99 + group] = scale;
        }
        Group.Barrier();
        output[group * 32 + lane] = data[96 + group] + data[99 + group] + lane;
    }
}
