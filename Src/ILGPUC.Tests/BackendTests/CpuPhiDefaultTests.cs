// Copyright (c) 2026 ILGPU Project
// Licensed under the University of Illinois Open Source License.
using System.IO;
using System.Linq;
using ILGPU;
using ILGPUC.Backends;
using ILGPUC.Tests.Framework;
using Microsoft.CodeAnalysis;
using Xunit;

namespace ILGPUC.Tests.BackendTests;

public sealed class CpuPhiDefaultTests
{
    [Theory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public void ParallelLoopPhisWithDefaultStructCompile(OptimizationLevel level)
    {
        using var helper = new CompilationHelper(BackendType.CPU);
        var source = helper.GenerateBackendCode(
            typeof(CpuPhiDefaultKernel).GetMethod(nameof(CpuPhiDefaultKernel.Run))!,
            BackendType.CPU, new CompilationProperties(OptimizationLevel: level)
                .WithMode(CompilationMode.Release)).SourceCode;
        var compilation = RoslynCompiler.CreateCompilation([source],
            "CpuPhiDefaultGenerated", OutputKind.DynamicallyLinkedLibrary);
        using var output = new MemoryStream();
        var result = compilation.Emit(output);
        Assert.True(result.Success, string.Join("\n", result.Diagnostics.Where(
            d => d.Severity == DiagnosticSeverity.Error)));
    }
}

static class CpuPhiDefaultKernel
{
    public struct Pair
    {
        public double Real;
        public double Imaginary;
    }

    public static void Run(Index1D index, ArrayView<double> input,
        ArrayView<double> output, int count)
    {
        Pair value = default;
        double total = 0;
        for (int j = 0; j < count; ++j)
        {
            total += value.Real;
            value = new Pair { Real = input[index + j], Imaginary = total };
        }
        output[index] = value.Real + value.Imaginary;
    }
}
