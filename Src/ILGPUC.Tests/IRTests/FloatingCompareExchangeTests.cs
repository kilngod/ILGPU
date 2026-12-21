// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: FloatingCompareExchangeTests.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPU;
using ILGPUC.Backends;
using ILGPUC.Tests.Framework;
using System.Reflection;
using System.Threading;
using Xunit;

namespace ILGPUC.Tests.IRTests;

/// <summary>Checks floating CAS source generation through both public APIs.</summary>
public sealed class FloatingCompareExchangeTests
{
    [Theory]
    [InlineData(false, false, OptimizationLevel.O0)]
    [InlineData(false, false, OptimizationLevel.O1)]
    [InlineData(false, false, OptimizationLevel.O2)]
    [InlineData(false, true, OptimizationLevel.O0)]
    [InlineData(false, true, OptimizationLevel.O1)]
    [InlineData(false, true, OptimizationLevel.O2)]
    [InlineData(true, false, OptimizationLevel.O0)]
    [InlineData(true, false, OptimizationLevel.O1)]
    [InlineData(true, false, OptimizationLevel.O2)]
    [InlineData(true, true, OptimizationLevel.O0)]
    [InlineData(true, true, OptimizationLevel.O1)]
    [InlineData(true, true, OptimizationLevel.O2)]
    public void FloatingCasCompilesAsBitwiseCas(bool wide, bool framework,
        OptimizationLevel optimization)
    {
        using var helper = new CompilationHelper(BackendType.ROCm);
        string name = (framework ? "Framework" : "Atomic") +
            (wide ? "Double" : "Single");
        var method = typeof(FloatingCompareExchangeTests).GetMethod(name,
            BindingFlags.NonPublic | BindingFlags.Static)!;
        var result = helper.GenerateBackendCode(method, BackendType.ROCm,
            new CompilationProperties(OptimizationLevel: optimization));
        Assert.Contains("atomicCAS", result.SourceCode);
    }

    internal static void AtomicSingle(ArrayView<float> data) =>
        data[3] = Atomic.CompareExchange(ref data[0], data[1], data[2]);

    internal static void FrameworkSingle(ArrayView<float> data) =>
        data[3] = Interlocked.CompareExchange(ref data[0], data[2], data[1]);

    internal static void AtomicDouble(ArrayView<double> data) =>
        data[3] = Atomic.CompareExchange(ref data[0], data[1], data[2]);

    internal static void FrameworkDouble(ArrayView<double> data) =>
        data[3] = Interlocked.CompareExchange(ref data[0], data[2], data[1]);
}
