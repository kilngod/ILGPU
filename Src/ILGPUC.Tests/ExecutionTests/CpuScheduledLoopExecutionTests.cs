// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: CpuScheduledLoopExecutionTests.cs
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

/// <summary>
/// Upstream CPU scheduler regressions from PRs 1623 and 1739.
/// </summary>
public sealed class CpuScheduledLoopExecutionTests(ITestOutputHelper output)
    : ExecutionTestBase(output, BackendType.CPU)
{
    [SkippableFact]
    public async Task LoopBreakFirstIteration_ProducesCorrectOutput()
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/DivergentControlFlow/LoopBreakFirstIteration.cs",
            ["Kernels.LoopBreakFirstIterationKernel"],
            ["0", "0", "1", "3", "6", "10", "15", "21", "28", "0", "0", "1"]);
    }

    [SkippableFact]
    public async Task LoopDivergentContinue_ProducesCorrectOutput()
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/DivergentControlFlow/LoopDivergentContinue.cs",
            ["Kernels.LoopDivergentContinueKernel"],
            ["27", "30", "33", "27", "30", "33", "27", "30", "33", "27", "30", "33"]);
    }

    [SkippableFact]
    public async Task LoopEarlyReturn_ProducesCorrectOutput()
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/DivergentControlFlow/LoopEarlyReturn.cs",
            ["Kernels.LoopEarlyReturnKernel"],
            ["-1", "-1", "7", "5", "4", "3", "3", "2", "2", "-1", "-1", "7"]);
    }

    [SkippableFact]
    public async Task WhileUniformConditionBreak_ProducesCorrectOutput()
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/DivergentControlFlow/WhileUniformConditionBreak.cs",
            ["Kernels.WhileUniformConditionBreakKernel"],
            [
                "0", "1", "202", "603", "1204", "2005", "3006", "4207", "5608", "0", "1",
                "202"
            ]);
    }

    [SkippableFact]
    public async Task NestedLoopInnerBreak_ProducesCorrectOutput()
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/DivergentControlFlow/NestedLoopInnerBreak.cs",
            ["Kernels.NestedLoopInnerBreakKernel"],
            ["4", "14", "30", "52", "80", "80", "80", "80", "80", "4", "14", "30"]);
    }

    [SkippableFact]
    public async Task DoWhileValueAfterLoop_ProducesCorrectOutput()
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/DivergentControlFlow/DoWhileValueAfterLoop.cs",
            ["Kernels.DoWhileValueAfterLoopKernel"],
            [
                "1", "1002", "4003", "9004", "16005", "25006", "36007", "49008", "64009",
                "1", "1002", "4003"
            ]);
    }

    [SkippableFact]
    public async Task LoopPhiSwap_ProducesCorrectOutput()
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/DivergentControlFlow/LoopPhiSwap.cs",
            ["Kernels.LoopPhiSwapKernel"],
            [
                "1", "1001", "1002", "2003", "3005", "5008", "8013", "13021", "21034",
                "1", "1001", "1002"
            ]);
    }

    [SkippableFact]
    public async Task LoopSearchBreakValue_ProducesCorrectOutput()
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/DivergentControlFlow/LoopSearchBreakValue.cs",
            ["Kernels.LoopSearchBreakValueKernel"],
            [
                "60", "821", "112", "33", "164", "85", "216", "77", "268", "60", "821",
                "112"
            ]);
    }

    [SkippableFact]
    public async Task LoopPhiCondition_ProducesCorrectOutput()
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/DivergentControlFlow/LoopPhiCondition.cs",
            ["Kernels.LoopPhiConditionKernel"],
            [
                "140", "361", "252", "243", "264", "355", "146", "367", "258", "140",
                "361", "252"
            ]);
    }

    [SkippableFact]
    public async Task SwitchPhiSelector_ProducesCorrectOutput()
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/DivergentControlFlow/SwitchPhiSelector.cs",
            ["Kernels.SwitchPhiSelectorKernel"],
            [
                "106", "1111", "105", "1101", "106", "1111", "105", "1101", "106",
                "106", "1111", "105"
            ]);
    }
    [SkippableTheory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public async Task LoopWithBreak_AllOptimizationLevels(OptimizationLevel level)
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/BasicLoop/LoopWithBreak.cs",
            ["Kernels.LoopWithBreakKernel"],
            ["15", "15", "15", "15"],
            new CompilationProperties(OptimizationLevel: level));
    }

}
