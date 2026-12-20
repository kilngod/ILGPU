// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: MutableViewTests.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

// Recurrence fixtures retain the AMD MIT notices for their source algorithms.
// Copyright (c) 2022-2025 Advanced Micro Devices, Inc. All rights reserved.
// Copyright (c) 2017-2025 Advanced Micro Devices, Inc. All rights reserved.
// Copyright (c) 2022 Advanced Micro Devices, Inc. All rights reserved.
// Copyright (c) 2017-2025 Advanced Micro Devices, Inc. All rights reserved.
// Copyright (c) 2017-2025 Advanced Micro Devices, Inc. All rights reserved.
//
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
//
// The above copyright notice and this permission notice shall be included in
// all copies or substantial portions of the Software.
//
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT.  IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN
// THE SOFTWARE.

using System;
using System.IO;
using System.Runtime.Loader;
using System.Text.RegularExpressions;
using ILGPU;
using ILGPUC.Backends;
using ILGPUC.Tests.Framework;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Xunit;

namespace ILGPUC.Tests.BackendTests;

public sealed class MutableViewTests
{
    [Theory]
    [InlineData(BackendType.ROCm, OptimizationLevel.O1)]
    [InlineData(BackendType.ROCm, OptimizationLevel.O2)]
    [InlineData(BackendType.Cuda, OptimizationLevel.O1)]
    [InlineData(BackendType.Cuda, OptimizationLevel.O2)]
    [InlineData(BackendType.OpenCL, OptimizationLevel.O1)]
    [InlineData(BackendType.OpenCL, OptimizationLevel.O2)]
    [InlineData(BackendType.Metal, OptimizationLevel.O1)]
    [InlineData(BackendType.Metal, OptimizationLevel.O2)]
    public void GuardedInlineHelperReadsBeforeOverlappingWrites(
        BackendType backend, OptimizationLevel optimization)
    {
        string source = Generate("Guarded", backend, optimization);
        bool split = backend is BackendType.OpenCL or BackendType.Metal;
        string state = split ? "param_1_p1_f0" : "param_1_state.Field0";
        string output = split ? "param_5_p2_f0" : "param_2_output.Field0";
        int firstStore = Regex.Match(source,
            @"(?m)^\s+\*\(" + Regex.Escape(state) + @"[^\r\n]+ =").Index;
        Assert.True(firstStore > 0, source);
        string prefix = source[..firstStore];
        Assert.True(Regex.Matches(prefix, @"= \*\(" + Regex.Escape(state)).Count >= 4,
            source);
        Assert.Contains($"*({output} + 1)", source);
    }

    [Theory]
    [InlineData(BackendType.ROCm)]
    [InlineData(BackendType.Cuda)]
    [InlineData(BackendType.OpenCL)]
    [InlineData(BackendType.Metal)]
    public void UnoptimizedLoopRetainsCompatibleViewStorage(BackendType backend)
    {
        string source = Generate("Loop", backend, OptimizationLevel.O0);
        Assert.False(string.IsNullOrWhiteSpace(source));
    }

    static string Generate(string name, BackendType backend,
        OptimizationLevel optimization)
    {
        string directory = Path.Combine(Path.GetTempPath(),
            $"ilgpuc-view-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "MutableViewFixture.dll");
        var compilation = RoslynCompiler.CreateCompilation([Source],
            "MutableViewFixture", OutputKind.DynamicallyLinkedLibrary);
        // Match the source-build pipeline, including temporary view copies in Debug IL.
        compilation = compilation.WithOptions(compilation.Options.WithOptimizationLevel(
            Microsoft.CodeAnalysis.OptimizationLevel.Debug));
        RoslynCompiler.Emit(compilation, path);
        var context = new AssemblyLoadContext($"views-{Guid.NewGuid():N}",
            isCollectible: true);
        context.Resolving += (_, reference) => reference.Name == "ILGPU" ?
            typeof(Index1D).Assembly : null;
        try
        {
            var method = context.LoadFromAssemblyPath(path).GetType("Fixture")!
                .GetMethod(name)!;
            using var helper = new CompilationHelper(backend);
            return helper.GenerateBackendCode(method, backend,
                new CompilationProperties(OptimizationLevel: optimization)
                    .WithMode(CompilationMode.Release)).SourceCode;
        }
        finally
        {
            context.Unload();
            try { Directory.Delete(directory, recursive: true); }
            catch (IOException) { /* The collectible assembly may still be mapped. */ }
            catch (UnauthorizedAccessException)
            { /* Windows may retain the DLL mapping. */ }
        }
    }

    const string Source = """
        using ILGPU;
        using ILGPU.Runtime;
        public static class Fixture
        {
            public static void Guarded(Index1D i,
                ArrayView1D<uint, Stride1D.Dense> state,
                ArrayView1D<uint, Stride1D.Dense> output)
            {
                if (i != 0) return;
                uint word = Advance(state, 3);
                output[0] = word;
                output[1] = Convert(word);
            }
            public static uint Advance(ArrayView1D<uint, Stride1D.Dense> s, int at)
            {
                unchecked
                {
                    uint p = (uint)((4194304UL*s[at+1]+129UL*s[at+2])%2147483647U);
                    uint q = (uint)((32768UL*s[at+3]+32769UL*s[at+5])%2147462579U);
                    s[at+2]=s[at+1]; s[at+1]=s[at]; s[at]=p;
                    s[at+5]=s[at+4]; s[at+4]=s[at+3]; s[at+3]=q;
                    ulong combined=(ulong)p+2147483647U-q;
                    uint correction=(uint)(0UL-((2147483647UL-combined)>>63));
                    return (uint)combined-(2147483647U&correction);
                }
            }
            public static uint Reverse(ArrayView1D<uint, Stride1D.Dense> s, int at)
            {
                unchecked
                {
                    uint p=(uint)((1403580UL*s[at+1]+810728UL*(4294967087U-s[at]))
                        %4294967087U);
                    uint q=(uint)((527612UL*s[at+5]+1370589UL*(4294944443U-s[at+3]))
                        %4294944443U);
                    s[at]=s[at+1]; s[at+1]=s[at+2]; s[at+2]=p;
                    s[at+3]=s[at+4]; s[at+4]=s[at+5]; s[at+5]=q;
                    return p-q;
                }
            }
            public static uint Convert(uint value) => unchecked((uint)(
                Exact(value-1U)*2.000000001396983862));
            public static double Exact(uint word) =>
                (double)(word&65535U)+(double)(word>>16)*65536.0;
            public static void Loop(Index1D i,
                ArrayView1D<uint, Stride1D.Dense> state,
                ArrayView1D<uint, Stride1D.Dense> families,
                ArrayView1D<uint, Stride1D.Dense> output, int at, int count)
            {
                int index=i*12+3;
                for(int j=at;j<at+count;j++)
                {
                    uint word=families[i]==0?Advance(state,index):Reverse(state,index);
                    output[i*64+j*8]=word;
                    for(int k=0;k<6;k++) output[i*64+j*8+2+k]=state[index+k];
                }
            }
        }
        """;
}
