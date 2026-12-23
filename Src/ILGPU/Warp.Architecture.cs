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
    /// Sparse 16x16x32 Fp16 inputs and F16 accumulator/result on gfx1201
    /// wave32. Fragments carry raw 16-bit encodings in native lane order.
    /// Every lane must participate with valid 2:4 metadata. Each returned
    /// fragment is rounded at the instruction boundary before reuse.
    /// </summary>
    [WarpIntrinsic]
    public static WarpInt16x8 SparseWmmaFp16F16Wave32Gfx12(
        WarpInt16x8 a, WarpInt16x16 b, WarpInt16x8 c, int metadata) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Sparse 16x16x32 Bf16 inputs and Bf16 accumulator/result on gfx1201
    /// wave32. Fragments carry raw 16-bit encodings in native lane order.
    /// Every lane must participate with valid 2:4 metadata. Each returned
    /// fragment is rounded at the instruction boundary before reuse.
    /// </summary>
    [WarpIntrinsic]
    public static WarpInt16x8 SparseWmmaBf16Bf16Wave32Gfx12(
        WarpInt16x8 a, WarpInt16x16 b, WarpInt16x8 c, int metadata) =>
        throw new InvalidKernelOperationException();


    /// <summary>
    /// Sparse 16x16x32 E4M3/E4M3, FP32 accumulation on gfx1201 wave32.
    /// A/B pack eight/sixteen OCP bytes, low byte first. Supply native lane
    /// fragments and valid 2:4 metadata in every lane; no implicit pruning.
    /// </summary>
    [WarpIntrinsic]
    public static WmmaFp32Fragment SparseWmmaE4M3E4M3F32Wave32Gfx12(
        WarpInt32x2 a, WarpInt32x4 b, WmmaFp32Fragment c, int metadata) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Sparse 16x16x32 E4M3/E5M2, FP32 accumulation on gfx1201 wave32.
    /// A/B pack eight/sixteen OCP bytes, low byte first. Supply native lane
    /// fragments and valid 2:4 metadata in every lane; no implicit pruning.
    /// </summary>
    [WarpIntrinsic]
    public static WmmaFp32Fragment SparseWmmaE4M3E5M2F32Wave32Gfx12(
        WarpInt32x2 a, WarpInt32x4 b, WmmaFp32Fragment c, int metadata) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Sparse 16x16x32 E5M2/E4M3, FP32 accumulation on gfx1201 wave32.
    /// A/B pack eight/sixteen OCP bytes, low byte first. Supply native lane
    /// fragments and valid 2:4 metadata in every lane; no implicit pruning.
    /// </summary>
    [WarpIntrinsic]
    public static WmmaFp32Fragment SparseWmmaE5M2E4M3F32Wave32Gfx12(
        WarpInt32x2 a, WarpInt32x4 b, WmmaFp32Fragment c, int metadata) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Sparse 16x16x32 E5M2/E5M2, FP32 accumulation on gfx1201 wave32.
    /// A/B pack eight/sixteen OCP bytes, low byte first. Supply native lane
    /// fragments and valid 2:4 metadata in every lane; no implicit pruning.
    /// </summary>
    [WarpIntrinsic]
    public static WmmaFp32Fragment SparseWmmaE5M2E5M2F32Wave32Gfx12(
        WarpInt32x2 a, WarpInt32x4 b, WmmaFp32Fragment c, int metadata) =>
        throw new InvalidKernelOperationException();


    /// <summary>
    /// Marks one aligned instruction target in the current gfx1201 kernel.
    /// The constant ID (0..1023) must be unique in the compiled kernel.
    /// This marker has no data-memory synchronization or residency guarantee.
    /// </summary>
    [WarpIntrinsic]
    public static void MarkInstructionTargetGfx12(int target) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Hints an instruction region around a named target in the same generated gfx1201
    /// device function. All arguments must be constants: ID 0..1023, lines 1..32,
    /// offset -128..127, site ID 0..1023. Backward regions end at the target line;
    /// forward
    /// regions begin there. The final code-object resolver bounds the region
    /// to complete in-function lines after this site, or emits two NOPs.
    /// Preserves the scalar-prefetch MODE bit; does not promise residency.
    /// </summary>
    [WarpIntrinsic]
    public static void PrefetchInstructionsGfx12(int target, int cacheLines,
        int offsetLines, bool backward, int site) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Executes signed sparse INT8 16x16x32 on gfx1201 wave32, with wrapping
    /// Int32 accumulation. A packs eight bytes, B sixteen bytes, low byte first.
    /// All lanes must supply native fragments and valid 2:4 metadata.
    /// </summary>
    [WarpIntrinsic]
    public static WmmaInt32Fragment SparseWmmaInt8I32Wave32Gfx12(
        WarpInt32x2 a, WarpInt32x4 b, WmmaInt32Fragment c, int metadata) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Adds four signed, low-byte-first INT8 products to c modulo 2^32 on
    /// gfx1201. This is lane-local, non-saturating arithmetic, not a fence.
    /// </summary>
    [WarpIntrinsic]
    public static int Dot4Int8WrapGfx12(int a, int b, int c) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Executes signed INT4 16x16x16 multiplication with Int32 accumulation on
    /// gfx1201 wave32. Each operand packs eight two's-complement nibbles in
    /// increasing bit order. All 32 lanes participate with the native layout;
    /// accumulation is not clamped. This primitive performs no layout checks.
    /// </summary>
    [WarpIntrinsic]
    public static WmmaInt32Fragment WmmaInt4I32Wave32Gfx12(
        int a, int b, WmmaInt32Fragment c) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Executes signed sparse INT4 16x16x32 multiplication on gfx1201 wave32.
    /// A packs eight compressed nibbles, B packs sixteen dense nibbles in X/Y.
    /// All lanes participate with valid native 2:4 metadata. Int32 accumulation
    /// wraps without saturation. No layout or metadata checks occur here.
    /// </summary>
    [WarpIntrinsic]
    public static WmmaInt32Fragment SparseWmmaInt4I32Wave32Gfx12(
        int a, WarpInt32x2 b, WmmaInt32Fragment c, int metadata) =>
        throw new InvalidKernelOperationException();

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

/// <summary>Eight raw Int32 accumulator slots in native wave32 order.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct WmmaInt32Fragment
{
    /// <summary>Accumulator slot 0.</summary>
    public int Slot0;
    /// <summary>Accumulator slot 1.</summary>
    public int Slot1;
    /// <summary>Accumulator slot 2.</summary>
    public int Slot2;
    /// <summary>Accumulator slot 3.</summary>
    public int Slot3;
    /// <summary>Accumulator slot 4.</summary>
    public int Slot4;
    /// <summary>Accumulator slot 5.</summary>
    public int Slot5;
    /// <summary>Accumulator slot 6.</summary>
    public int Slot6;
    /// <summary>Accumulator slot 7.</summary>
    public int Slot7;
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

/// <summary>Four raw Int32 words in operation-defined lane order.</summary>
[StructLayout(LayoutKind.Sequential)]
public struct WarpInt32x4
{
    /// <summary>Word 0.</summary>
    public int X;
    /// <summary>Word 1.</summary>
    public int Y;
    /// <summary>Word 2.</summary>
    public int Z;
    /// <summary>Word 3.</summary>
    public int W;
}
