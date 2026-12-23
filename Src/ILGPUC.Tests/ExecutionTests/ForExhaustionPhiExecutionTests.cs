// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: ForExhaustionPhiExecutionTests.cs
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
/// Natural and break edges preserve loop-carried results, including zero trips.
/// </summary>
public sealed class ForExhaustionPhiExecutionTests(ITestOutputHelper output)
    : ExecutionTestBase(output, BackendType.ROCm)
{
    [SkippableTheory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public async Task ForExhaustionAndBreakPhis(
        OptimizationLevel level)
    {
        Skip.If(RocmTestConfiguration.Architecture.Split(':')[0] != "gfx1201",
            "This execution regression is scoped to gfx1201.");
        await VerifyProgramOutputAsync(
            "TestPrograms/Warp/ForExhaustionPhi.cs",
            ["Kernels.Probe", "Kernels.AtomicProbe"],
            ["For exhaustion and break phis passed"],
            new CompilationProperties(OptimizationLevel: level));
    }
}

