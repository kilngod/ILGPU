// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                        Copyright (c) 2017-2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: UnsignedViewMarshallingTests.cs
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

public sealed class UnsignedViewMarshallingTests(ITestOutputHelper output)
    : ExecutionTestBase(output, BackendType.ROCm)
{
    [SkippableTheory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public async Task UnsignedViewsPreserveAddressLengthAndBits(OptimizationLevel level)
    {
        await VerifyProgramOutputAsync("TestPrograms/Warp/UnsignedViewMarshalling.cs",
            ["Kernels.U64", "Kernels.U32"], ["Unsigned view marshalling passed"],
            new CompilationProperties(OptimizationLevel: level));
    }
}
