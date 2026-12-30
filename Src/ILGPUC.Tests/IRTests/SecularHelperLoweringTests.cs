// Copyright (c) 2026 ILGPU Project
// Licensed under the University of Illinois Open Source License.
using System.Runtime.CompilerServices;
using ILGPU;
using ILGPUC.Backends;
using ILGPUC.IR;
using ILGPUC.Tests.Framework;
using Xunit;

namespace ILGPUC.Tests.IRTests;

public sealed class SecularHelperLoweringTests
{
    [Theory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public void NestedDiamondsAndViewHelpersCompile(OptimizationLevel level)
    {
        using var helper = new CompilationHelper(BackendType.ROCm);
        var result = helper.GenerateBackendCode(typeof(SecularHelperKernels).GetMethod(
            nameof(SecularHelperKernels.Root))!, BackendType.ROCm,
            new CompilationProperties { OptimizationLevel = level });
        Assert.Contains("method_Root", result.SourceCode);
    }
}

static class SecularHelperKernels
{
    public static void Root(Index1D index, ArrayView<float> work)
    {
        work[index] = Solve(work, index, work[index]);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static float Solve(ArrayView<float> work, int index, float value)
    {
        // Both outer arms contain a merge, as in the secular bracket updates.
        float result;
        if (value > 0)
            result = value > 1 ? value : -value;
        else
            result = value < -1 ? -value : value;
        work[index + 8] = result;
        return result;
    }
}
