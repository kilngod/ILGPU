// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                        Copyright (c) 2017-2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: Warp.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPU.Intrinsic;
using ILGPU.RadixSort;
using System;
using System.Runtime.CompilerServices;

namespace ILGPU;

/// <summary>
/// Contains warp-wide functions.
/// </summary>
public static partial class Warp
{
    #region General properties

    /// <summary>
    /// Returns the warp size.
    /// </summary>
    public static int Dimension
    {
        [WarpIntrinsic]
        get => throw new InvalidKernelOperationException();
    }

    /// <summary>
    /// Returns the current lane index [0, WarpSize - 1].
    /// </summary>
    public static int LaneIndex
    {
        [WarpIntrinsic]
        get => throw new InvalidKernelOperationException();
    }

    /// <summary>
    /// Returns true if the current lane is the first lane.
    /// </summary>
    public static bool IsFirstLane => LaneIndex == 0;

    /// <summary>
    /// Returns true if the current lane is the last lane.
    /// </summary>
    public static bool IsLastLane => LaneIndex == Dimension - 1;

    /// <summary>
    /// Returns the current warp index in the range [0, NumUsedWarps - 1] in the current
    /// group.
    /// </summary>
    /// <returns>The current warp index in the range [0, NumUsedWarps - 1].</returns>
    public static int Index
    {
        [WarpIntrinsic]
        get => throw new InvalidKernelOperationException();
    }

    /// <summary>
    /// Returns true if the current warp is the first warp in the group.
    /// </summary>
    public static bool IsFirstWarp => Index == 0;

    /// <summary>
    /// Returns a lane bit mask including all lanes in a single warp.
    /// </summary>
    public static int Mask => Dimension - 1;

    /// <summary>
    /// Returns the current warp index in the range [0, NumUsedWarps - 1] in the current
    /// grid.
    /// </summary>
    /// <returns>The current warp index in the range [0, NumUsedWarps - 1].</returns>
    public static long GlobalIndex
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get
        {
            int groupStride = XMath.DivRoundUp(Group.Dimension, Dimension);
            return Grid.Index * groupStride + Index;
        }
    }

    #endregion

    #region Barriers

    /// <summary>
    /// Executes a thread barrier in the scope of a warp.
    /// </summary>
    [WarpIntrinsic]
    public static void Barrier() => throw new InvalidKernelOperationException();

    /// <summary>
    /// Executes a convergent gfx1100 wave32 16x16x16 BF16 matrix multiply and
    /// accumulates into FP32. Every lane must participate in the same call.
    /// </summary>
    /// <param name="a">Sixteen raw BF16 values in the lane's A fragment.</param>
    /// <param name="b">Sixteen raw BF16 values in the lane's B fragment.</param>
    /// <param name="c">Eight FP32 accumulator values for the lane.</param>
    /// <returns>The updated lane accumulator.</returns>
    [WarpIntrinsic]
    public static WmmaFp32Fragment WmmaBf16F32Wave32(
        WmmaBf16Fragment a,
        WmmaBf16Fragment b,
        WmmaFp32Fragment c) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Executes a convergent gfx1201 wave32 BF16 16x16x16 matrix multiply
    /// with FP32 accumulation and native RDNA4 fragment layout.
    /// Every lane must participate in the same call.
    /// </summary>
    [WarpIntrinsic]
    public static WmmaFp32Fragment WmmaBf16F32Wave32Gfx12(
        WmmaBf16Gfx12Fragment a,
        WmmaBf16Gfx12Fragment b,
        WmmaFp32Fragment c) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Computes a convergent gfx1201 wave32 16x16x16 E4M3FnE4M3Fn matrix product
    /// with FP32 accumulation. Every lane in the wave must participate.
    /// </summary>
    /// <param name="a">The first packed FP8 operand fragment.</param>
    /// <param name="b">The second packed FP8 operand fragment.</param>
    /// <param name="c">The FP32 accumulator fragment.</param>
    /// <returns>The updated lane accumulator.</returns>
    [WarpIntrinsic]
    public static WmmaFp32Fragment WmmaE4M3FnE4M3FnF32Wave32Gfx12(
        WmmaFp8Gfx12Fragment a,
        WmmaFp8Gfx12Fragment b,
        WmmaFp32Fragment c) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Computes a convergent gfx1201 wave32 16x16x16 E5M2E5M2 matrix product
    /// with FP32 accumulation. Every lane in the wave must participate.
    /// </summary>
    /// <param name="a">The first packed FP8 operand fragment.</param>
    /// <param name="b">The second packed FP8 operand fragment.</param>
    /// <param name="c">The FP32 accumulator fragment.</param>
    /// <returns>The updated lane accumulator.</returns>
    [WarpIntrinsic]
    public static WmmaFp32Fragment WmmaE5M2E5M2F32Wave32Gfx12(
        WmmaFp8Gfx12Fragment a,
        WmmaFp8Gfx12Fragment b,
        WmmaFp32Fragment c) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Computes a convergent gfx1201 wave32 16x16x16 E4M3FnE5M2 matrix product
    /// with FP32 accumulation. Every lane in the wave must participate.
    /// </summary>
    /// <param name="a">The first packed FP8 operand fragment.</param>
    /// <param name="b">The second packed FP8 operand fragment.</param>
    /// <param name="c">The FP32 accumulator fragment.</param>
    /// <returns>The updated lane accumulator.</returns>
    [WarpIntrinsic]
    public static WmmaFp32Fragment WmmaE4M3FnE5M2F32Wave32Gfx12(
        WmmaFp8Gfx12Fragment a,
        WmmaFp8Gfx12Fragment b,
        WmmaFp32Fragment c) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Computes a convergent gfx1201 wave32 16x16x16 E5M2E4M3Fn matrix product
    /// with FP32 accumulation. Every lane in the wave must participate.
    /// </summary>
    /// <param name="a">The first packed FP8 operand fragment.</param>
    /// <param name="b">The second packed FP8 operand fragment.</param>
    /// <param name="c">The FP32 accumulator fragment.</param>
    /// <returns>The updated lane accumulator.</returns>
    [WarpIntrinsic]
    public static WmmaFp32Fragment WmmaE5M2E4M3FnF32Wave32Gfx12(
        WmmaFp8Gfx12Fragment a,
        WmmaFp8Gfx12Fragment b,
        WmmaFp32Fragment c) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Executes a thread barrier and returns the number of lanes for which
    /// the predicate evaluated to true.
    /// </summary>
    /// <param name="predicate">The predicate to check.</param>
    /// <returns>
    /// The number of lanes for which the predicate evaluated to true.
    /// </returns>
    [WarpIntrinsic]
    public static int BarrierPopCount(bool predicate) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Executes a thread barrier and returns true if all lanes in a block
    /// fulfills the predicate.
    /// </summary>
    /// <param name="predicate">The predicate to check.</param>
    /// <returns>True, if all lanes in a block fulfills the predicate.</returns>
    [WarpIntrinsic]
    public static bool BarrierAnd(bool predicate) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Executes a lanes barrier and returns true if any lanes in a block
    /// fulfills the predicate.
    /// </summary>
    /// <param name="predicate">The predicate to check.</param>
    /// <returns>True, if any lanes in a block fulfills the predicate.</returns>
    [WarpIntrinsic]
    public static bool BarrierOr(bool predicate) =>
        throw new InvalidKernelOperationException();

    #endregion

    #region Shuffle

    /// <summary>
    /// Performs a shuffle operation. It returns the value of the variable
    /// in the context of the specified source lane.
    /// The width of the shuffle operation is the warp size.
    /// </summary>
    /// <typeparam name="T">The value type to shuffle.</typeparam>
    /// <param name="variable">The source variable to shuffle.</param>
    /// <param name="sourceLane">The source lane.</param>
    /// <returns>
    /// The value of the variable in the scope of the desired lane.
    /// </returns>
    /// <remarks>
    /// Note that all threads in a warp should participate in the shuffle operation.
    /// </remarks>
    [WarpIntrinsic]
    public static T Shuffle<T>(T variable, int sourceLane)
        where T : unmanaged =>
        throw new InvalidKernelOperationException();

    #endregion

    #region Shuffle Down

    /// <summary>
    /// Performs a shuffle operation. It returns the value of the variable
    /// in the context of the lane with the id current lane + delta.
    /// The width of the shuffle operation is the warp size.
    /// </summary>
    /// <typeparam name="T">The value type to shuffle.</typeparam>
    /// <param name="variable">The source variable to shuffle.</param>
    /// <param name="delta">The delta to add to the current lane.</param>
    /// <returns>
    /// The value of the variable in the scope of the desired lane.
    /// </returns>
    /// <remarks>
    /// Note that all threads in a warp should participate in the shuffle operation.
    /// </remarks>
    [WarpIntrinsic]
    public static T ShuffleDown<T>(T variable, int delta) where T : unmanaged =>
        throw new InvalidKernelOperationException();

    #endregion

    #region Shuffle Up

    /// <summary>
    /// Performs a shuffle operation. It returns the value of the variable
    /// in the context of the lane with the id current lane - delta.
    /// The width of the shuffle operation is the warp size.
    /// </summary>
    /// <typeparam name="T">The value type to shuffle.</typeparam>
    /// <param name="variable">The source variable to shuffle.</param>
    /// <param name="delta">The delta to subtract to the current lane.</param>
    /// <returns>
    /// The value of the variable in the scope of the desired lane.
    /// </returns>
    /// <remarks>
    /// Note that all threads in a warp should participate in the shuffle operation.
    /// </remarks>
    [WarpIntrinsic]
    public static T ShuffleUp<T>(T variable, int delta) where T : unmanaged =>
        throw new InvalidKernelOperationException();

    #endregion

    #region Shuffle Xor

    /// <summary>
    /// Performs a shuffle operation. It returns the value of the variable
    /// in the context of the lane with the id current lane xor mask.
    /// The width of the shuffle operation is the warp size.
    /// </summary>
    /// <typeparam name="T">The type to shuffle.</typeparam>
    /// <param name="variable">The source variable to shuffle.</param>
    /// <param name="mask">The mask to xor to the current lane.</param>
    /// <returns>
    /// The value of the variable in the scope of the desired lane.
    /// </returns>
    /// <remarks>
    /// Note that all threads in a warp should participate in the shuffle operation.
    /// </remarks>
    [WarpIntrinsic]
    public static T ShuffleXor<T>(T variable, int mask) where T : unmanaged =>
        throw new InvalidKernelOperationException();

    #endregion

    #region Reduce

    /// <summary>
    /// Performs a warp-wide reduction using the given binary operation.
    /// The result is valid in the first lane only.
    /// </summary>
    /// <typeparam name="T">The value type to reduce.</typeparam>
    /// <param name="value">The value from this lane.</param>
    /// <param name="operation">
    /// A binary operation (T, T) -> T. Simple operations like
    /// <c>(a, b) =&gt; a + b</c> are automatically recognized and may be
    /// hardware-accelerated on supported backends.
    /// </param>
    /// <returns>The reduced value (valid in lane 0).</returns>
    [WarpIntrinsic]
    public static T Reduce<T>(T value, Func<T, T, T> operation)
        where T : unmanaged =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Performs a warp-wide reduction using the given binary operation.
    /// The result is broadcast to all lanes.
    /// </summary>
    /// <typeparam name="T">The value type to reduce.</typeparam>
    /// <param name="value">The value from this lane.</param>
    /// <param name="operation">
    /// A binary operation (T, T) -> T. Simple operations like
    /// <c>(a, b) =&gt; a + b</c> are automatically recognized and may be
    /// hardware-accelerated on supported backends.
    /// </param>
    /// <returns>The reduced value (available on all lanes).</returns>
    [WarpIntrinsic]
    public static T AllReduce<T>(T value, Func<T, T, T> operation)
        where T : unmanaged =>
        throw new InvalidKernelOperationException();

    #endregion

    #region Scan

    /// <summary>
    /// Performs a warp-wide inclusive prefix scan using the given binary operation.
    /// </summary>
    /// <typeparam name="T">The value type to scan.</typeparam>
    /// <param name="value">The value from this lane.</param>
    /// <param name="operation">
    /// A binary operation (T, T) -> T. Simple operations like
    /// <c>(a, b) =&gt; a + b</c> are automatically recognized and may be
    /// hardware-accelerated on supported backends.
    /// </param>
    /// <returns>The scanned value for this lane.</returns>
    [WarpIntrinsic]
    public static T InclusiveScan<T>(T value, Func<T, T, T> operation)
        where T : unmanaged =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Performs a warp-wide exclusive prefix scan using the given binary operation.
    /// The first lane receives the identity value.
    /// </summary>
    /// <typeparam name="T">The value type to scan.</typeparam>
    /// <param name="value">The value from this lane.</param>
    /// <param name="identity">
    /// The identity element for the operation (e.g. 0 for addition).
    /// </param>
    /// <param name="operation">
    /// A binary operation (T, T) -> T. Simple operations like
    /// <c>(a, b) =&gt; a + b</c> are automatically recognized and may be
    /// hardware-accelerated on supported backends.
    /// </param>
    /// <returns>The scanned value for this lane.</returns>
    [WarpIntrinsic]
    public static T ExclusiveScan<T>(T value, T identity, Func<T, T, T> operation)
        where T : unmanaged =>
        throw new InvalidKernelOperationException();

    #endregion

    #region Broadcast

    /// <summary>
    /// Performs a broadcast operation that broadcasts the given value
    /// from the specified thread to all other threads in the warp.
    /// </summary>
    /// <typeparam name="T">The type to broadcast.</typeparam>
    /// <param name="value">The value to broadcast.</param>
    /// <remarks>
    /// Note that the source lane must be the same for all threads in the warp.
    /// </remarks>
    [WarpIntrinsic]
    public static T Broadcast<T>(T value) where T : unmanaged =>
        throw new InvalidKernelOperationException();

    #endregion

    #region RadixSort

    /// <summary>
    /// Performs a warp-wide radix sort operation.
    /// </summary>
    /// <typeparam name="T">The element type.</typeparam>
    /// <typeparam name="TRadixSortOperation">
    /// The radix sort operation type.
    /// </typeparam>
    /// <param name="value">The original value in the current lane.</param>
    /// <returns>The sorted value for the current lane.</returns>
    [WarpIntrinsic]
    public static T RadixSort<T, TRadixSortOperation>(T value)
        where T : unmanaged
        where TRadixSortOperation : struct, IRadixSortOperation<T> =>
        throw new InvalidKernelOperationException();

    #endregion
}

#pragma warning disable CA1051 // Fragment slots are part of the device ABI.

/// <summary>A wave32 WMMA input fragment containing raw BF16 storage bits.</summary>
public struct WmmaBf16Fragment
{
    /// <summary>Fragment slot 0.</summary>
    public short Slot0;
    /// <summary>Fragment slot 1.</summary>
    public short Slot1;
    /// <summary>Fragment slot 2.</summary>
    public short Slot2;
    /// <summary>Fragment slot 3.</summary>
    public short Slot3;
    /// <summary>Fragment slot 4.</summary>
    public short Slot4;
    /// <summary>Fragment slot 5.</summary>
    public short Slot5;
    /// <summary>Fragment slot 6.</summary>
    public short Slot6;
    /// <summary>Fragment slot 7.</summary>
    public short Slot7;
    /// <summary>Fragment slot 8.</summary>
    public short Slot8;
    /// <summary>Fragment slot 9.</summary>
    public short Slot9;
    /// <summary>Fragment slot 10.</summary>
    public short Slot10;
    /// <summary>Fragment slot 11.</summary>
    public short Slot11;
    /// <summary>Fragment slot 12.</summary>
    public short Slot12;
    /// <summary>Fragment slot 13.</summary>
    public short Slot13;
    /// <summary>Fragment slot 14.</summary>
    public short Slot14;
    /// <summary>Fragment slot 15.</summary>
    public short Slot15;
}

/// <summary>An eight-slot RDNA4 wave32 operand fragment of raw BF16 bits.</summary>
public struct WmmaBf16Gfx12Fragment
{
    /// <summary>Fragment slot 0.</summary>
    public short Slot0;
    /// <summary>Fragment slot 1.</summary>
    public short Slot1;
    /// <summary>Fragment slot 2.</summary>
    public short Slot2;
    /// <summary>Fragment slot 3.</summary>
    public short Slot3;
    /// <summary>Fragment slot 4.</summary>
    public short Slot4;
    /// <summary>Fragment slot 5.</summary>
    public short Slot5;
    /// <summary>Fragment slot 6.</summary>
    public short Slot6;
    /// <summary>Fragment slot 7.</summary>
    public short Slot7;
}

/// <summary>
/// Eight encoded FP8 operands per gfx1201 wave32 lane, packed low byte first
/// into two Int32 words. The calling intrinsic specifies the operand formats.
/// </summary>
public struct WmmaFp8Gfx12Fragment
{
    /// <summary>The first group of four encoded FP8 values.</summary>
    public int Word0;

    /// <summary>The second group of four encoded FP8 values.</summary>
    public int Word1;
}

/// <summary>A wave32 WMMA FP32 accumulator fragment.</summary>
public struct WmmaFp32Fragment
{
    /// <summary>Fragment slot 0.</summary>
    public float Slot0;
    /// <summary>Fragment slot 1.</summary>
    public float Slot1;
    /// <summary>Fragment slot 2.</summary>
    public float Slot2;
    /// <summary>Fragment slot 3.</summary>
    public float Slot3;
    /// <summary>Fragment slot 4.</summary>
    public float Slot4;
    /// <summary>Fragment slot 5.</summary>
    public float Slot5;
    /// <summary>Fragment slot 6.</summary>
    public float Slot6;
    /// <summary>Fragment slot 7.</summary>
    public float Slot7;
}

#pragma warning restore CA1051
