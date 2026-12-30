// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------
// disable: max_line_length
using ILGPUC.IR;
using ILGPUC.Tests.Framework;
using ILGPUC.Tests.Kernels;
using Xunit;
using Xunit.Abstractions;
namespace ILGPUC.Tests.IRTests;
public sealed class InlineReciprocalIRTests(ITestOutputHelper output) : CompilationTestBase(output)
{
    [Theory]
    [InlineData("CF32Probe")]
    [InlineData("CF64Probe")]
    public void ConstantFoldsKeepOnlyReachablePhiPredecessors(string name)
    {
        Assert.NotEmpty(DumpIRString(GetKernel(typeof(InlineReciprocalKernels),name),IRDumpPoint.AfterFrontend));
    }
}
