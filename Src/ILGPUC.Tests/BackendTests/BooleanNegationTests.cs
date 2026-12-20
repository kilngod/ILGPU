// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: BooleanNegationTests.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using System.Runtime.CompilerServices;
using ILGPU;
using ILGPU.Runtime;
using ILGPUC.Backends;
using ILGPUC.Tests.Framework;
using ILGPUC.Tests.Kernels;
using Xunit;

namespace ILGPUC.Tests.BackendTests;

public sealed class BooleanNegationTests
{
    [Theory]
    [InlineData(BackendType.ROCm)]
    [InlineData(BackendType.Cuda)]
    [InlineData(BackendType.OpenCL)]
    [InlineData(BackendType.Metal)]
    public void BooleanNotUsesLogicalOperator(BackendType backend)
    {
        using var helper = new CompilationHelper(backend);
        string source = helper.GenerateBackendCode(
            typeof(BooleanNegationKernels).GetMethod(nameof(BooleanNegationKernels.NegateKernel))!,
            backend).SourceCode;
        Assert.Matches(@"!\s*param_", source);
        Assert.DoesNotContain("~", source);
    }

    [Fact]
    public void ExplicitlyUnoptimizedHipLoopPreservesItsCfg()
    {
        using var helper = new CompilationHelper(BackendType.ROCm);
        string source = helper.GenerateBackendCode(
            typeof(BooleanNegationKernels).GetMethod(
                nameof(BooleanNegationKernels.BoundedLoopKernel))!,
            BackendType.ROCm).SourceCode;
        Assert.Contains("switch (_state)", source);
        Assert.Contains("return;", source);
    }

    [Fact]
    public void IntegerNotRetainsBitwiseOperator()
    {
        using var helper = new CompilationHelper(BackendType.ROCm);
        string source = helper.GenerateBackendCode(
            typeof(UnaryIntOpKernels).GetMethod("NotKernel")!.MakeGenericMethod(
                typeof(int)), BackendType.ROCm).SourceCode;
        Assert.Contains("~", source);
    }

}

static class BooleanNegationKernels
{
    [MethodImpl(MethodImplOptions.NoOptimization)]
    public static void BoundedLoopKernel(Index1D index,
        ArrayView1D<int, Stride1D.Dense> output, int limit)
    {
        int sum = 0, at = 0, active = 1;
        while (active != 0)
        {
            if (at >= limit) active = 0;
            else
            {
                sum += at++;
                if (sum > 17) active = 0;
            }
        }
        output[index] = sum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    public static bool Negate(bool value) => !value;

    public static void NegateKernel(Index1D index,
        ArrayView1D<bool, Stride1D.Dense> input,
        ArrayView1D<int, Stride1D.Dense> output) =>
        output[index] = Negate(input[index]) ? 1 : 0;
}
