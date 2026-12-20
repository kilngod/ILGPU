// Copyright (c) 2026 ILGPU Project
// Licensed under the University of Illinois Open Source License.
using System.Runtime.CompilerServices;
using ILGPU;
using ILGPUC.Backends;
using ILGPUC.IR;
using ILGPUC.Tests.Framework;
using Xunit;

namespace ILGPUC.Tests.BackendTests;

public sealed class NestedNegationTests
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
    public void TwoNegationsDoNotBecomePreDecrement(BackendType backend, OptimizationLevel optimization)
    {
        using var helper = new CompilationHelper(backend);
        foreach (string name in new[] { "Single", "Double" })
        {
            string source = helper.GenerateBackendCode(typeof(NestedNegationKernels).GetMethod(name)!,
                backend, new CompilationProperties { OptimizationLevel = optimization }).SourceCode;
            Assert.DoesNotMatch(@"(?m)^[^/\r\n]*--\s*(?:[A-Za-z_]|\()", source);
            Assert.Contains("-(-", source);
        }
    }
}

static class NestedNegationKernels
{
    [MethodImpl(MethodImplOptions.NoOptimization)]
    public static void Single(Index1D index, ArrayView<float> input, ArrayView<float> output)
    {
        output[index] = -(-input[index]);
        output[index + 4] = input[index];
    }

    [MethodImpl(MethodImplOptions.NoOptimization)]
    public static void Double(Index1D index, ArrayView<double> input, ArrayView<double> output)
    {
        output[index] = -(-input[index]);
        output[index + 4] = input[index];
    }
}
