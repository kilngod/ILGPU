// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: LoopExitValueTests.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPU;
using ILGPU.Runtime;
using ILGPUC.IR;
using ILGPUC.Backends;
using ILGPUC.Tests.Framework;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using Xunit;

namespace ILGPUC.Tests.IRTests;

/// <summary>Header predicates must use the final loop-carried accumulator.</summary>
public sealed class LoopExitValueTests
{
    [Theory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public void HeaderPredicateIsPlacedAfterLoop(
        OptimizationLevel level)
    {
        using var helper = new CompilationHelper(BackendType.ROCm);
        var method = typeof(LoopExitValueTests).GetMethod(nameof(Kernel),
            BindingFlags.NonPublic | BindingFlags.Static)!;
        var result = helper.GenerateBackendCode(method, BackendType.ROCm,
            new CompilationProperties(OptimizationLevel: level));
        var comparisons = Regex.Matches(result.SourceCode,
            @"(?m)^\s*(\w+)\s*=.*(?:!=|==).*;\s*$");
        int loop = result.SourceCode.IndexOf("for (");
        Assert.True(loop >= 0, result.SourceCode);
        int end = result.SourceCode.IndexOf('}', loop);
        Assert.True(comparisons.Cast<Match>().Any(match => match.Index > end),
            result.SourceCode);
    }

    private static void Kernel(KernelIndex index, ArrayView<int> input,
        ArrayView<int> output, int length)
    {
        int item = index.GroupIndex;
        if (item >= 8) return;
        int seen = 0;
        for (int j = 0; j < length; ++j)
            seen |= input[item * length + j];
        if (seen == 1)
            output[item * 2 + 1] = 123 + item;
        else
            output[item * 2 + 1] = 0;
        output[item * 2] = seen;
    }
}
