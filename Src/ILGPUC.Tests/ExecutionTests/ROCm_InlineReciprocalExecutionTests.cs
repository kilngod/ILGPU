// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------
// disable: max_line_length
using ILGPUC.Backends;
using ILGPUC.Tests.Framework;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;
namespace ILGPUC.Tests.ExecutionTests;
public sealed class ROCm_InlineReciprocalExecutionTests(ITestOutputHelper output)
    : ExecutionTestBase(output,BackendType.ROCm)
{
    [SkippableFact]
    public async Task InlineBoundedReciprocal_PreservesFoldedPhisAndStores()
    {
        await VerifyProgramOutputAsync(
            "TestPrograms/BasicIf/InlineBoundedReciprocal.cs",
            ["InlineReciprocalKernels.CF32Probe", "InlineReciprocalKernels.CF64Probe"],
            ["pass", "pass", "pass", "pass", "pass", "pass", "pass", "pass"]);
    }
}
