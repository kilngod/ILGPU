// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                        Copyright (c) 2017-2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: Warp.Architecture.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPU.Intrinsic;
using System.Runtime.InteropServices;

namespace ILGPU;

public static partial class Warp
{
    /// <summary>
    /// Loads the gfx1201 wave32 byte-transpose fragment. All lanes participate;
    /// lane L supplies base+64*L bytes, with a 256-byte-aligned global base and
    /// 2048 readable bytes. No bounds, alignment or convergence checks occur here.
    /// </summary>
    [WarpIntrinsic]
    public static WarpInt32x2 LoadTransposedBytesGfx12(ref int address) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Executes gfx1201 sparse 16x16x32 BF16 multiplication with FP32 accumulation.
    /// All 32 lanes participate with native A/B fragments and valid 2:4 metadata.
    /// This low-level intrinsic performs no metadata validation or conversion.
    /// </summary>
    [WarpIntrinsic]
    public static WmmaFp32Fragment SparseWmmaBf16F32Wave32Gfx12(
        WarpInt16x8 a, WarpInt16x16 b, WmmaFp32Fragment c, int metadata) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Executes the corresponding gfx1201 sparse FP16 instruction. Operands are
    /// raw FP16 bits; metadata, convergence and layouts follow the native ABI.
    /// </summary>
    [WarpIntrinsic]
    public static WmmaFp32Fragment SparseWmmaFp16F32Wave32Gfx12(
        WarpInt16x8 a, WarpInt16x16 b, WmmaFp32Fragment c, int metadata) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Prefetches one aligned, in-kernel instruction line at the following local
    /// target on gfx1201. Preserves the scalar-prefetch MODE bit. It is a hint,
    /// not a data-memory fence, cache-residency guarantee or performance promise.
    /// </summary>
    [WarpIntrinsic]
    public static void PrefetchNextInstructionLineGfx12() =>
        throw new InvalidKernelOperationException();
}

/// <summary>Two raw Int32 words from the byte-transpose instruction.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct WarpInt32x2
{
    /// <summary>First word.</summary>
    public int X;
    /// <summary>Second word.</summary>
    public int Y;
}

/// <summary>8 raw 16-bit lane operands; the operation defines encoding/layout.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct WarpInt16x8
{
    /// <summary>Raw slot 0.</summary>
    public short Slot0;
    /// <summary>Raw slot 1.</summary>
    public short Slot1;
    /// <summary>Raw slot 2.</summary>
    public short Slot2;
    /// <summary>Raw slot 3.</summary>
    public short Slot3;
    /// <summary>Raw slot 4.</summary>
    public short Slot4;
    /// <summary>Raw slot 5.</summary>
    public short Slot5;
    /// <summary>Raw slot 6.</summary>
    public short Slot6;
    /// <summary>Raw slot 7.</summary>
    public short Slot7;
}

/// <summary>16 raw 16-bit lane operands; the operation defines encoding/layout.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct WarpInt16x16
{
    /// <summary>Raw slot 0.</summary>
    public short Slot0;
    /// <summary>Raw slot 1.</summary>
    public short Slot1;
    /// <summary>Raw slot 2.</summary>
    public short Slot2;
    /// <summary>Raw slot 3.</summary>
    public short Slot3;
    /// <summary>Raw slot 4.</summary>
    public short Slot4;
    /// <summary>Raw slot 5.</summary>
    public short Slot5;
    /// <summary>Raw slot 6.</summary>
    public short Slot6;
    /// <summary>Raw slot 7.</summary>
    public short Slot7;
    /// <summary>Raw slot 8.</summary>
    public short Slot8;
    /// <summary>Raw slot 9.</summary>
    public short Slot9;
    /// <summary>Raw slot 10.</summary>
    public short Slot10;
    /// <summary>Raw slot 11.</summary>
    public short Slot11;
    /// <summary>Raw slot 12.</summary>
    public short Slot12;
    /// <summary>Raw slot 13.</summary>
    public short Slot13;
    /// <summary>Raw slot 14.</summary>
    public short Slot14;
    /// <summary>Raw slot 15.</summary>
    public short Slot15;
}
