// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                        Copyright (c) 2017-2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: Atomic.Architecture.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPU.Intrinsic;

namespace ILGPU;

public static partial class Atomic
{
    /// <summary>
    /// Loads an aligned global Int32 flag with acquire, agent-scope ordering
    /// on gfx1201. A matching release publishes ordinary device payloads.
    /// This does not admit host/system interoperability or progress guarantees.
    /// </summary>
    [AtomicIntrinsic]
    public static int LoadAcquireDeviceGfx12(ref int flag) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Stores an aligned global Int32 flag with release, agent-scope ordering
    /// on gfx1201. The caller owns flag lifetime and publication protocol.
    /// </summary>
    [AtomicIntrinsic]
    public static void StoreReleaseDeviceGfx12(ref int flag, int value) =>
        throw new InvalidKernelOperationException();
    /// <summary>
    /// Loads an aligned Int32 with system-scope acquire ordering on gfx1201.
    /// Host interoperability requires coherent mapped storage and native host
    /// atomics. Allocation, lifetime and a bounded protocol remain caller-owned.
    /// </summary>
    [AtomicIntrinsic]
    public static int LoadAcquireSystemGfx12(ref int flag) =>
        throw new InvalidKernelOperationException();

    /// <summary>
    /// Stores an aligned Int32 with system-scope release ordering on gfx1201.
    /// This does not provide host notification, waiting or progress guarantees.
    /// </summary>
    [AtomicIntrinsic]
    public static void StoreReleaseSystemGfx12(ref int flag, int value) =>
        throw new InvalidKernelOperationException();
}
