// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: RuntimeFoldExecutionTests.cs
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

/// <summary>Stored results must observe the final structured GPU loop header.</summary>
public sealed class RuntimeFoldExecutionTests : ExecutionTestBase
{
    public RuntimeFoldExecutionTests(ITestOutputHelper output)
        : base(output, BackendType.ROCm) { }

    [SkippableTheory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public async Task RuntimeFoldStorage_UsesFinalHeaderValues(
        OptimizationLevel level)
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/BasicLoop/RuntimeFoldStorage.cs",
            ["Kernels.ForFold", "Kernels.WhileFold"],
            ["Runtime fold storage passed"],
            new CompilationProperties(OptimizationLevel: level));
    }
}
