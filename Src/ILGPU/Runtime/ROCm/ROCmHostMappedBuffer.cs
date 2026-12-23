// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                        Copyright (c) 2017-2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: ROCmHostMappedBuffer.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using System;
using static ILGPU.Runtime.ROCm.ROCmAPI;

namespace ILGPU.Runtime.ROCm;

/// <summary>Caller-owned coherent mapped storage for bounded system protocols.</summary>
/// <remarks>
/// Only Windows gfx1201 with native host atomics is admitted. Use aligned Int32
/// release/acquire flags to transfer ownership of ordinary payloads. Never access
/// a payload concurrently with its writer. Complete all submitted work before
/// reset or disposal; this class does not wait or track borrowed views.
/// </remarks>
public sealed class ROCmHostMappedBuffer<T> : MemoryBuffer where T : unmanaged
{
    private IntPtr host;
    private const uint Flags = 0x40000002;

    /// <summary>Allocates positive-length mapped, coherent HIP host memory.</summary>
    public ROCmHostMappedBuffer(ROCmAccelerator accelerator, int length)
        : base(accelerator, length, Interop.SizeOf<T>())
    {
        if (length < 1) throw new ArgumentOutOfRangeException(nameof(length));
        if (!OperatingSystem.IsWindows() ||
            accelerator.Device.Architecture.Split(':')[0] != "gfx1201")
            throw new NotSupportedException("Requires Windows gfx1201.");
        using var binding = accelerator.BindScoped();
        if (CurrentAPI.GetDeviceAttributeValue(
                HipDeviceAttributeKind.CanMapHostMemory, accelerator.DeviceId) != 1 ||
            CurrentAPI.GetDeviceAttributeValue(
                HipDeviceAttributeKind.HostNativeAtomicSupported,
                accelerator.DeviceId) != 1)
            throw new NotSupportedException("Mapped native host atomics unavailable.");
        ROCmException.ThrowIfFailed(CurrentAPI.HostMalloc(
            out host, new IntPtr(LengthInBytes), Flags));
        try
        {
            ROCmException.ThrowIfFailed(CurrentAPI.HostGetFlags(out uint actual, host));
            if ((actual & Flags) != Flags)
                throw new NotSupportedException("Coherent mapping flags differ.");
            ROCmException.ThrowIfFailed(CurrentAPI.HostGetDevicePointer(
                out IntPtr device, host));
            if (device == IntPtr.Zero)
                throw new NotSupportedException("Mapped device pointer is null.");
            NativePtr = device;
        }
        catch
        {
            CurrentAPI.HostFree(host);
            host = IntPtr.Zero;
            throw;
        }
    }

    /// <summary>Borrowed device view; retain storage until completion.</summary>
    public ArrayView<T> View
    {
        get
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            return AsArrayView<T>(0, Length);
        }
    }

    /// <summary>CPU storage; the caller must own each accessed payload/flag.</summary>
    public unsafe Span<T> Span
    {
        get
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            return new Span<T>(host.ToPointer(), checked((int)Length));
        }
    }

    /// <inheritdoc/>
    protected internal override void MemSet(AcceleratorStream stream, byte value,
        in ArrayView<byte> targetView) =>
        ROCmMemoryBuffer.ROCmMemSet(stream as ROCmStream, value, targetView);

    /// <inheritdoc/>
    protected internal override void CopyFrom(AcceleratorStream stream,
        in ArrayView<byte> sourceView, in ArrayView<byte> targetView) =>
        ROCmMemoryBuffer.ROCmCopy(stream as ROCmStream, sourceView, targetView);

    /// <inheritdoc/>
    protected internal override void CopyTo(AcceleratorStream stream,
        in ArrayView<byte> sourceView, in ArrayView<byte> targetView) =>
        ROCmMemoryBuffer.ROCmCopy(stream as ROCmStream, sourceView, targetView);

    /// <inheritdoc/>
    protected override void DisposeAcceleratorObject(bool disposing)
    {
        if (host == IntPtr.Zero) return;
        using var binding = Accelerator!.BindScoped();
        var status = CurrentAPI.HostFree(host);
        host = NativePtr = IntPtr.Zero;
        if (disposing) ROCmException.ThrowIfFailed(status);
    }
}
