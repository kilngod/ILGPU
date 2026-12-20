// Copyright (c) 2026 ILGPU Project
// Licensed under the University of Illinois Open Source License.

using System.Reflection.Metadata.Ecma335;
using ILGPUC.Backends;
using ILGPUC.Tests.Framework;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Xunit;

namespace ILGPUC.Tests.NonKernelTests;

public sealed class KernelBinaryEmbeddingTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(65537)]
    public void BinaryUsesDataSectionAndRoundTrips(int length)
    {
        byte[] bytes = new byte[length];
        for (int i = 0; i < length; i++) bytes[i] = (byte)(i * 73 + i / 251);
        string source = "public static class BinaryProbe { " + KernelBinaryEmbedding.Emit(bytes) +
            " public static byte[] Read() => KernelBinary; }";
        var compilation = RoslynCompiler.CreateCompilation([source], "BinaryProbe" + length)
            .WithOptions(new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        Assert.DoesNotContain(compilation.SyntaxTrees.Single().GetRoot().DescendantNodes().OfType<LiteralExpressionSyntax>(),
            literal => literal.Token.Value is string);
        using var stream = new MemoryStream();
        var result = compilation.Emit(stream);
        Assert.True(result.Success, string.Join("\n", result.Diagnostics));
        byte[] assembly = stream.ToArray();
        using var pe = new PEReader(new MemoryStream(assembly));
        Assert.True(pe.GetMetadataReader().GetHeapSize(HeapIndex.UserString) < 1024);
        var method = Assembly.Load(assembly).GetType("BinaryProbe")!.GetMethod("Read")!;
        Assert.Equal(bytes, (byte[])method.Invoke(null, null)!);
    }
}
