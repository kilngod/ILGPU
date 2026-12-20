// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: ROCmPinnedBuffer.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPU.Runtime.CPU;
using System;
using System.Diagnostics.CodeAnalysis;
using static ILGPU.Runtime.ROCm.ROCmAPI;

namespace ILGPU.Runtime.ROCm;

/// <summary>HIP-owned page-locked host storage for asynchronous ROCm transfers.</summary>
/// <remarks>
/// Span is CPU storage, never a device kernel argument. Copy calls enqueue only.
/// Keep this buffer and the borrowed device buffer/stream alive and do not access
/// Span while a transfer is pending. Dispose only after its completion fence.
/// </remarks>
public sealed class ROCmPinnedBuffer<T> : AcceleratorObject where T : unmanaged
{
    private IntPtr pointer;
    [SuppressMessage("Usage", "CA2213:Disposable fields should be disposed",
        Justification = "Disposed by the accelerator-object disposal override.")]
    private CPUMemoryBuffer? buffer;

    /// <summary>Allocates HIP page-locked host memory on the given accelerator.</summary>
    /// <param name="accelerator">The owning ROCm accelerator.</param>
    /// <param name="length">A positive number of host elements.</param>
    public ROCmPinnedBuffer(ROCmAccelerator accelerator, int length)
        : base(accelerator)
    {
        if (length < 1) throw new ArgumentOutOfRangeException(nameof(length));
        Length = length;
        using var binding = accelerator.BindScoped();
        ROCmException.ThrowIfFailed(CurrentAPI.HostMalloc(out pointer,
            new IntPtr(checked((long)length * Interop.SizeOf<T>())), 0));
        try { buffer = CPUMemoryBuffer.Create(pointer, length, Interop.SizeOf<T>()); }
        catch { CurrentAPI.HostFree(pointer); pointer = IntPtr.Zero; throw; }
    }

    /// <summary>The number of elements in this host allocation.</summary>
    public int Length { get; }

    /// <summary>CPU access; the caller must first complete pending transfers.</summary>
    public unsafe Span<T> Span
    {
        get
        {
            ObjectDisposedException.ThrowIf(IsDisposed, this);
            return new Span<T>(pointer.ToPointer(), Length);
        }
    }

    /// <summary>Enqueues host-to-device copying without a stream wait.</summary>
    /// <param name="stream">A live stream on the owning accelerator.</param>
    /// <param name="target">A contiguous view on the same accelerator.</param>
    /// <param name="count">The number of elements to copy.</param>
    public void CopyToDevice(ROCmStream stream, ArrayView1D<T, Stride1D.Dense> target,
        int count)
    {
        Validate(stream, target, count);
        using var binding = stream.BindScoped();
        IContiguousArrayView raw = target.BaseView;
        raw.Buffer.CopyFrom(stream, buffer!.AsArrayView<T>(0, count).Cast<byte>(),
            raw.IndexInBytes);
    }

    /// <summary>Enqueues device-to-host copying without a stream wait.</summary>
    /// <param name="stream">A live stream on the owning accelerator.</param>
    /// <param name="source">A contiguous view on the same accelerator.</param>
    /// <param name="count">The number of elements to copy.</param>
    public void CopyFromDevice(ROCmStream stream, ArrayView1D<T, Stride1D.Dense> source,
        int count)
    {
        Validate(stream, source, count);
        using var binding = stream.BindScoped();
        IContiguousArrayView raw = source.BaseView;
        raw.Buffer.CopyTo(stream, raw.IndexInBytes,
            buffer!.AsArrayView<T>(0, count).Cast<byte>());
    }

    private void Validate(ROCmStream stream, ArrayView1D<T, Stride1D.Dense> view,
        int count)
    {
        ObjectDisposedException.ThrowIf(IsDisposed || stream.IsDisposed, this);
        IContiguousArrayView raw = view.BaseView;
        if (count < 1 || count > Length || count > view.Length ||
            raw.Buffer is null || raw.Buffer.IsDisposed ||
            stream.Accelerator != Accelerator || raw.Buffer.Accelerator != Accelerator)
            throw new ArgumentException("Pinned transfer extent/context differs.");
    }

    /// <inheritdoc/>
    protected override void DisposeAcceleratorObject(bool disposing)
    {
        buffer?.Dispose();
        buffer = null;
        if (pointer == IntPtr.Zero) return;
        using var binding = Accelerator!.BindScoped();
        var error = CurrentAPI.HostFree(pointer);
        pointer = IntPtr.Zero;
        if (disposing) ROCmException.ThrowIfFailed(error);
    }
}
