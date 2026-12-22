// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: CpuRuntimeFoldFollowupTests.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPUC.Backends;
using ILGPUC.Tests.Framework;
using System;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;

namespace ILGPUC.Tests.KnownIssues;

/// <summary>
/// Opt-in repro for CPU-001/002 in Docs/ROCm-CPU-Compiler-Followups.md.
/// </summary>
public sealed class CpuRuntimeFoldFollowupTests : ExecutionTestBase
{
    public CpuRuntimeFoldFollowupTests(ITestOutputHelper output)
        : base(output, BackendType.CPU) { }

    [SkippableTheory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public async Task StoredFold_CompilesAndRuns(OptimizationLevel level)
    {
        Skip.If(Environment.GetEnvironmentVariable(
            "ILGPU_RUN_CPU_FOLD_FOLLOWUPS") != "1",
            "Open CPU vectorization follow-up; enable explicitly for PR review.");
        await VerifyProgramOutputAsync(
            "TestPrograms/BasicLoop/RuntimeFoldStorage.cs",
            ["Kernels.ForFold", "Kernels.WhileFold"],
            ["Runtime fold storage passed"],
            new CompilationProperties(OptimizationLevel: level));
    }
}
