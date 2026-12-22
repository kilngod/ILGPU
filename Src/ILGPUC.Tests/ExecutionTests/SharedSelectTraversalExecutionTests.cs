// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: SharedSelectTraversalExecutionTests.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPUC.Backends;
using ILGPUC.Tests.Framework;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;

namespace ILGPUC.Tests.ExecutionTests;

/// <summary>Narrow IR queries must not expand shared scalar DAGs exponentially.</summary>
public sealed class SharedSelectTraversalExecutionTests(ITestOutputHelper output)
    : ExecutionTestBase(output, BackendType.ROCm)
{
    [SkippableTheory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public async Task SharedSelectTraversal_PreservesValuesAndGuards(
        OptimizationLevel level)
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/BasicIf/SharedSelectTraversal.cs",
            ["Kernels.SharedSelect"],
            ["Shared select traversal passed"],
            new CompilationProperties(OptimizationLevel: level));
    }
}
