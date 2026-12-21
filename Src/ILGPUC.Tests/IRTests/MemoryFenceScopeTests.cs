// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: MemoryFenceScopeTests.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPU;
using ILGPUC.Backends;
using ILGPUC.Tests.Framework;
using System.Reflection;
using Xunit;

namespace ILGPUC.Tests.IRTests;

/// <summary>Checks scope preservation through optimization and source emission.</summary>
public sealed class MemoryFenceScopeTests
{
    [Theory]
    [InlineData(BackendType.ROCm, OptimizationLevel.O0)]
    [InlineData(BackendType.ROCm, OptimizationLevel.O1)]
    [InlineData(BackendType.ROCm, OptimizationLevel.O2)]
    [InlineData(BackendType.Cuda, OptimizationLevel.O0)]
    [InlineData(BackendType.Cuda, OptimizationLevel.O1)]
    [InlineData(BackendType.Cuda, OptimizationLevel.O2)]
    public void ScopesRemainDistinct(BackendType backend, OptimizationLevel opt)
    {
        foreach (var (name, intrinsic) in new[]
        {
            (nameof(GroupFence), "__threadfence_block();"),
            (nameof(DeviceFence), "__threadfence();"),
            (nameof(SystemFence), "__threadfence_system();"),
        })
        {
            using var helper = new CompilationHelper(backend);
            var method = typeof(MemoryFenceScopeTests).GetMethod(name,
                BindingFlags.NonPublic | BindingFlags.Static)!;
            string source = helper.GenerateBackendCode(method, backend,
                new CompilationProperties(OptimizationLevel: opt)).SourceCode;
            Assert.Contains(intrinsic, source);
        }
    }

    [Fact]
    public void CpuSystemFenceRemainsFullMemoryBarrier()
    {
        using var helper = new CompilationHelper(BackendType.CPU);
        var method = typeof(MemoryFenceScopeTests).GetMethod(nameof(SystemFence),
            BindingFlags.NonPublic | BindingFlags.Static)!;
        Assert.Contains("System.Threading.Thread.MemoryBarrier()",
            helper.GenerateBackendCode(method, BackendType.CPU).SourceCode);
    }

    internal static void GroupFence(ArrayView<int> data)
    {
        data[0] = 1;
        Group.MemoryFence();
        data[1] = 2;
    }

    internal static void DeviceFence(ArrayView<int> data)
    {
        data[0] = 1;
        Grid.MemoryFence();
        data[1] = 2;
    }

    internal static void SystemFence(ArrayView<int> data)
    {
        data[0] = 1;
        Grid.SystemMemoryFence();
        data[1] = 2;
    }
}
