// Copyright (c) 2026 ILGPU Project
// Licensed under the University of Illinois Open Source License.
using System.Threading.Tasks;
using ILGPUC.Backends;
using ILGPUC.Tests.Framework;
using Xunit;
using Xunit.Abstractions;

namespace ILGPUC.Tests.ExecutionTests;

public sealed class CPU_InlineReciprocalExecutionTests(ITestOutputHelper output)
    : ExecutionTestBase(output, BackendType.CPU)
{
    [SkippableTheory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public async Task InlineBoundedReciprocalPreservesResults(OptimizationLevel level)
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/BasicIf/InlineBoundedReciprocal.cs",
            ["InlineReciprocalKernels.CF32Probe", "InlineReciprocalKernels.CF64Probe"],
            ["pass", "pass", "pass", "pass", "pass", "pass", "pass", "pass"],
            new CompilationProperties(OptimizationLevel: level));
    }
}
