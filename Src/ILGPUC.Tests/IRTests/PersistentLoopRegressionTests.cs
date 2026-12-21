// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: PersistentLoopRegressionTests.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPU;
using ILGPU.Runtime;
using ILGPUC.Backends;
using ILGPUC.IR;
using ILGPUC.IR.MethodValues;
using ILGPUC.IR.Transformations;
using ILGPUC.Tests.Framework;
using System.Reflection;
using System.Numerics;
using System.Runtime.CompilerServices;
using Xunit;

namespace ILGPUC.Tests.IRTests;

/// <summary>Regressions for nested ticket loops with invariant view operands.</summary>
public sealed class PersistentLoopRegressionTests
{
    [Fact]
    public void O0LateGenericInliningRetainsPhiPredecessors()
    {
        using var helper = new CompilationHelper(BackendType.ROCm);
        var method = typeof(PersistentLoopRegressionTests).GetMethod(
            nameof(GenericLoopKernel),
            BindingFlags.NonPublic | BindingFlags.Static)!;
        var result = helper.GenerateBackendCode(method, BackendType.ROCm,
            new CompilationProperties(OptimizationLevel: OptimizationLevel.O0));
        Assert.False(string.IsNullOrWhiteSpace(result.SourceCode));
    }

    [Theory]
    [InlineData(OptimizationLevel.O1)]
    [InlineData(OptimizationLevel.O2)]
    public void NestedTicketLoopRetainsDefinitionsAndExternalReturn(
        OptimizationLevel level)
    {
        using var helper = new CompilationHelper(BackendType.ROCm);
        var properties = new CompilationProperties(OptimizationLevel: level);
        var method = typeof(PersistentLoopRegressionTests).GetMethod(
            nameof(TicketKernel), BindingFlags.NonPublic | BindingFlags.Static)!;
        var module = helper.CompileToModule(method, properties, BackendType.ROCm);
        var optimized = level.CreateTransformer().Apply(
            properties, new TypeInformationManager(), module);

        int phiCount = 0;
        foreach (var irMethod in optimized.Methods)
        foreach (var block in irMethod.Blocks)
        foreach (var phi in block.PhiValues)
        {
            ++phiCount;
            Assert.True(phi.NumArguments > 0,
                "A reachable loop phi must retain an incoming definition.");
            Assert.Equal(block.Predecessors.Length, phi.NumArguments);
        }
        Assert.True(phiCount > 0);

        var flow = ControlFlowReconstructor.Reconstruct(optimized.EntryPoint);
        CheckReturns(flow, false);
    }

    private static void CheckReturns(ControlFlowStructure structure, bool inLoop)
    {
        foreach (var element in structure.Elements)
        {
            switch (element)
            {
                case BasicBlock block:
                    Assert.False(inLoop &&
                        block.TerminationKind == BlockTerminationKind.Return,
                        "The common loop exit must be emitted after the loop.");
                    break;
                case LoopStatement loop:
                    CheckReturns(loop.Body, true);
                    break;
                case IfStatement branch:
                    CheckReturns(branch.TrueBranch, inLoop);
                    CheckReturns(branch.FalseBranch, inLoop);
                    break;
            }
        }
    }

    /// <summary>
    /// Claims finite tiles while an inlined helper contains another loop.
    /// </summary>
    internal static void TicketKernel(KernelIndex index,
        ArrayView<int> workspace, ArrayView<float> output, int tiles)
    {
        for (int attempt = 0; attempt < tiles + 1; ++attempt)
        {
            if (index.GroupIndex == 0)
                workspace[1 + index.GridIndex] = Atomic.Add(ref workspace[0], 1);
            Group.Barrier();
            int tile = workspace[1 + index.GridIndex];
            if (tile >= tiles)
                break;
            FillTile(index, output, tile);
            Group.Barrier();
        }
    }

    internal static void GenericLoopKernel(KernelIndex index, ArrayView<float> output)
    {
        for (int outer = 0; outer < 3; ++outer)
            GenericFill(index, output, outer, -0.5f, 0f);
    }

    private static void GenericFill<T>(KernelIndex index, ArrayView<T> output,
        int tile, T alpha, T beta)
        where T : unmanaged, IAdditionOperators<T, T, T>,
            IMultiplyOperators<T, T, T>
    {
        int lane = index.GroupIndex;
        T sum = default;
        for (int inner = 0; inner < 2; ++inner)
        {
            sum += output[inner];
            Group.Barrier();
        }
        if (lane >= 3)
            return;
        output[tile * 3 + lane] = Combine(alpha, sum, beta, default, false);
    }

    private static T Combine<T>(T alpha, T sum, T beta, T prior, bool accumulate)
        where T : unmanaged, IAdditionOperators<T, T, T>,
            IMultiplyOperators<T, T, T> =>
        accumulate ? alpha * sum + beta * prior : alpha * sum;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static void FillTile(KernelIndex index, ArrayView<float> output,
        int tile)
    {
        int lane = index.GroupIndex;
        float sum = 0;
        for (int inner = 0; inner < 2; ++inner)
        {
            sum += lane + inner;
            Group.Barrier();
        }
        if (lane >= 3)
            return;
        output[tile * 3 + lane] = sum;
    }
}
