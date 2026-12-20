// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: UnsignedFloatPrecisionTests.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPU;
using ILGPU.Runtime;
using ILGPUC.Backends;
using ILGPUC.IR;
using ILGPUC.Tests.Framework;
using ILGPUC.Tests.Kernels;
using Xunit;

namespace ILGPUC.Tests.BackendTests;

public sealed class UnsignedFloatPrecisionTests
{
    [Fact]
    public void UInt32ToDoubleDoesNotRoundThroughFloat()
    {
        using var helper = new CompilationHelper(BackendType.ROCm);
        string ir = helper.GetNormalizedIR(
            typeof(UnsignedFloatPrecisionKernels).GetMethod(
            nameof(UnsignedFloatPrecisionKernels.Direct))!, IRDumpPoint.AfterFrontend);
        Assert.Matches(@"uitofp i32 [^\r\n]+ to double", ir);
        Assert.DoesNotContain("fpext float", ir);
    }

    [Fact]
    public void ExplicitFloatRoundingSurvivesWidening()
    {
        using var helper = new CompilationHelper(BackendType.ROCm);
        string ir = helper.GetNormalizedIR(
            typeof(UnsignedFloatPrecisionKernels).GetMethod(
            nameof(UnsignedFloatPrecisionKernels.Rounded))!, IRDumpPoint.AfterFrontend);
        Assert.Matches(@"uitofp i32 [^\r\n]+ to float", ir);
        Assert.Contains("fpext float", ir);
    }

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
    public void UInt32ToFloatDoesNotRequireFp64(BackendType backend,
        OptimizationLevel optimization)
    {
        using var helper = new CompilationHelper(backend);
        string source = helper.GenerateBackendCode(typeof(ConvertFloatKernels).GetMethod(
            nameof(ConvertFloatKernels.UIntToFloatKernel))!, backend,
            new CompilationProperties { OptimizationLevel = optimization }).SourceCode;
        Assert.DoesNotContain("double", source);
    }
}

static class UnsignedFloatPrecisionKernels
{
    public static void Direct(Index1D index,
        ArrayView1D<double, Stride1D.Dense> output, uint value)
    {
        output[index] = (double)value;
    }

    public static void Rounded(Index1D index,
        ArrayView1D<double, Stride1D.Dense> output, uint value)
    {
        output[index] = (double)(float)value;
    }
}
