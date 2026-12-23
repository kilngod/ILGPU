// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: RocmInstructionPrefetchTests.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using System.Buffers.Binary;
using System.Text;
using ILGPUC.Compilers;
using Xunit;

namespace ILGPUC.CompilerService.Tests;

/// <summary>Named hints resolve inside one function or reject before loading.</summary>
public sealed class RocmInstructionPrefetchTests
{
    private static byte[] Image(int lines = 2, int offset = 0, bool backward = false,
        string targetId = "17", ulong targetAddress = 0x1080)
    {
        var code = new byte[1536];
        void U16(int p, ushort v) => BinaryPrimitives.WriteUInt16LittleEndian(
            code.AsSpan(p), v);
        void U32(int p, uint v) => BinaryPrimitives.WriteUInt32LittleEndian(
            code.AsSpan(p), v);
        void U64(int p, ulong v) => BinaryPrimitives.WriteUInt64LittleEndian(
            code.AsSpan(p), v);
        U32(0, 0x464c457f); code[4] = 2; code[5] = 1; U16(18, 224);
        U32(48, 0x4e); U64(40, 1280); U16(58, 64); U16(60, 4);
        U64(32, 64); U16(54, 56); U16(56, 1);
        U32(64, 1); U32(68, 5); U64(72, 128); U64(80, 0x1000);
        U64(96, 512); U64(104, 512); U64(112, 128);
        void Section(int index, uint type, ulong flags, ulong address,
            ulong file, ulong size, uint link = 0)
        {
            int p = 1280 + index * 64;
            U32(p + 4, type); U64(p + 8, flags); U64(p + 16, address);
            U64(p + 24, file); U64(p + 32, size); U32(p + 40, link);
        }
        string site = $"__ilgpu_pf_site_17_{lines}_" +
            (offset < 0 ? "m" + -offset : offset.ToString()) +
            (backward ? "_b_23" : "_f_23");
        string target = "__ilgpu_pf_target_" + targetId;
        byte[] names = Encoding.UTF8.GetBytes("\0kernel\0" + site + "\0" + target + "\0");
        names.CopyTo(code, 640);
        Section(1, 1, 4, 0x1000, 128, 512);
        Section(2, 3, 0, 0, 640, (ulong)names.Length);
        Section(3, 2, 0, 0, 1024, 96, 2);
        void Symbol(int index, uint name, byte kind, ulong value, ulong size)
        {
            int p = 1024 + index * 24;
            U32(p, name); code[p + 4] = kind; U16(p + 6, 1);
            U64(p + 8, value); U64(p + 16, size);
        }
        Symbol(1, 1, 2, 0x1000, 512);
        Symbol(2, 8, 0, 0x1010, 0);
        Symbol(3, (uint)(9 + site.Length), 0, targetAddress, 0);
        U32(132, 0xb8800601); U32(136, 0xb9800601); U32(140, 1);
        U32(144, 0xf404a000 | ((uint)(lines - 1) << 6));
        U32(148, 0xf8000000); U32(152, 0xb9000601);
        return code;
    }

    [Fact]
    public void ForwardHintUsesActualTargetAndPreservesOtherBytes()
    {
        var code = Image(); var before = (byte[])code.Clone();
        string report = RocmInstructionPrefetch.Resolve(code);
        Assert.Contains("lines=2", report);
        Assert.Equal(0xf404a040u,
            BinaryPrimitives.ReadUInt32LittleEndian(code.AsSpan(144)));
        Assert.Equal(0xf8000068u,
            BinaryPrimitives.ReadUInt32LittleEndian(code.AsSpan(148)));
        Assert.Equal(before[..144], code[..144]);
        Assert.Equal(before[152..], code[152..]);
        Assert.Throws<InvalidDataException>(() => RocmInstructionPrefetch.Resolve(code));
    }

    [Fact]
    public void EmptyRegionBecomesTwoNops()
    {
        var code = Image(32, 127);
        Assert.Contains(":nop", RocmInstructionPrefetch.Resolve(code));
        Assert.Equal(0xbf800000u,
            BinaryPrimitives.ReadUInt32LittleEndian(code.AsSpan(144)));
        Assert.Equal(0xbf800000u,
            BinaryPrimitives.ReadUInt32LittleEndian(code.AsSpan(148)));
    }

    [Fact]
    public void BackwardRegionClampsToCompleteFutureLines()
    {
        var code = Image(4, 0, true);
        Assert.Contains("lines=1", RocmInstructionPrefetch.Resolve(code));
        Assert.Equal(0xf404a000u,
            BinaryPrimitives.ReadUInt32LittleEndian(code.AsSpan(144)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void InvalidImageContractsReject(int control)
    {
        byte[] code = control switch
        {
            0 => Image(targetId: "18"),
            1 => Image(targetAddress: 0x1300),
            2 => Image(offset: 129),
            _ => Image(),
        };
        if (control == 3) code[48] = 0x4d;
        if (control == 4) code[144] = 0;
        if (control == 5) code = code[..64];
        Assert.Throws<InvalidDataException>(() => RocmInstructionPrefetch.Resolve(code));
    }
}
