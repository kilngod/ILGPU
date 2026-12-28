// Copyright (c) 2026 ILGPU Project
// Licensed under the University of Illinois Open Source License.
using System.Threading.Tasks;
using ILGPUC.Backends;
using ILGPUC.Tests.Framework;
using Xunit;
using Xunit.Abstractions;

namespace ILGPUC.Tests.ExecutionTests;

public abstract class SecularHelperExecutionTests(ITestOutputHelper output,
    BackendType backend) : ExecutionTestBase(output, backend)
{
    [SkippableTheory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public async Task MultiExitHelperPreservesAllStores(OptimizationLevel level)
    {
        await VerifyProgramOutputAsync("TestPrograms/BasicPhi/SecularHelperEdges.cs",
            ["Kernels.Probe"], ["Helper edges passed"],
            new CompilationProperties(OptimizationLevel: level));
    }
}
public sealed class ROCm_SecularHelperExecutionTests(ITestOutputHelper output)
    : SecularHelperExecutionTests(output, BackendType.ROCm);
public sealed class CPU_SecularHelperExecutionTests(ITestOutputHelper output)
    : SecularHelperExecutionTests(output, BackendType.CPU);
