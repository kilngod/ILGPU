// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: SparseInt8ExecutionTests.cs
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

/// <summary>Signed INT8 wave accumulation preserves operands and seeded slots.</summary>
public sealed class SparseInt8ExecutionTests(ITestOutputHelper output)
    : ExecutionTestBase(output, BackendType.ROCm)
{
    [SkippableTheory]
    [InlineData(OptimizationLevel.O0)]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public async Task SparseInt8_PreservesSignedProductsAndAccumulators(
        OptimizationLevel level)
    {
        Skip.If(RocmTestConfiguration.Architecture.Split(':')[0] != "gfx1201",
            "Signed INT8 wave32 lowering is qualified only for gfx1201.");
        await VerifyProgramOutputAsync(
            "TestPrograms/Warp/SparseInt8.cs",
            ["Kernels.Int8"],
            ["Sparse INT8 wave accumulation passed"],
            new CompilationProperties(OptimizationLevel: level));
    }
}

