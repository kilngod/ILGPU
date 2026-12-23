// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: SparseInt4DotExecutionTests.cs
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

/// <summary>Signed INT4 wave accumulation preserves operands and seeded slots.</summary>
public sealed class SparseInt4DotExecutionTests(ITestOutputHelper output)
    : ExecutionTestBase(output, BackendType.ROCm)
{
    [SkippableTheory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public async Task SparseInt4Dot_PreservesSignedProductsAndAccumulators(
        OptimizationLevel level)
    {
        Skip.If(RocmTestConfiguration.Architecture.Split(':')[0] != "gfx1201",
            "Signed INT4 wave32 lowering is qualified only for gfx1201.");
        await VerifyProgramOutputAsync(
            "TestPrograms/Warp/SparseInt4Dot.cs",
            ["Kernels.SparseInt4Dot"],
            ["Sparse INT4 and signed dot passed"],
            new CompilationProperties(OptimizationLevel: level));
    }
}

