// Copyright (c) 2026 ILGPU Project
// Licensed under the University of Illinois Open Source License.
using System.Collections.Generic;
using System.Linq;
using ILGPUC.Backends;
using ILGPUC.Backends.CPU;
using ILGPUC.IR;
using ILGPUC.Tests.Framework;
using Xunit;

namespace ILGPUC.Tests.BackendTests;

public sealed class VectorizationAnalysisTests
{
    [Theory]
    [InlineData("BasicLoopKernels.ForLoopKernel")]
    [InlineData("BasicLoopKernels.DivergentLoopKernel")]
    [InlineData("BasicLoopKernels.NestedLoopKernel")]
    [InlineData("BasicPhiKernels.DeepPhiKernel")]
    [InlineData("LocalArrayKernels.AccumulateKernel")]
    [InlineData("StructureKernels.StructLocalBuildKernel")]
    [InlineData("InlineReciprocalKernels.CF32Probe")]
    [InlineData("InlineReciprocalKernels.CF64Probe")]
    public void ScalarClassificationDoesNotDependOnPriorQueries(string name)
    {
        using var helper = new CompilationHelper(BackendType.CPU);
        var method = helper.CompileToModule(KernelRegistry.Resolve(name)).EntryPoint;
        var values = new List<Value>();
        foreach (var block in method)
            foreach (var value in block.Values)
                values.Add(value);
        Assert.NotEmpty(values);
        // Each reference query starts without results from another root.
        // In particular, a recursive Phi guard must not become a durable answer.
        var expected = values.Select(v => new VectorizationAnalysis(method,
            vectorizeFirstParam: true).IsScalar(v)).ToArray();
        foreach (bool reverse in new[] { false, true })
        {
            var analysis = new VectorizationAnalysis(method, vectorizeFirstParam: true);
            for (int i = 0; i < values.Count; ++i)
            {
                int at = reverse ? values.Count - 1 - i : i;
                Assert.Equal(expected[at], analysis.IsScalar(values[at]));
            }
        }
    }
}
