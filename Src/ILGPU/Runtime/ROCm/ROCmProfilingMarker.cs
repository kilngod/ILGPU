// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: ROCmProfilingMarker.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using System;
using ILGPU.Util;
using static ILGPU.Runtime.ROCm.ROCmAPI;

namespace ILGPU.Runtime.ROCm;

/// <summary>
/// A device timing event recorded on its owning HIP stream.
/// </summary>
sealed class ROCmProfilingMarker : ProfilingMarker
{
    private IntPtr eventHandle;

    internal ROCmProfilingMarker(ROCmStream stream)
        : base(stream.Accelerator.AsNotNull())
    {
        using var binding = stream.BindScoped();
        ROCmException.ThrowIfFailed(CurrentAPI.EventCreate(out eventHandle));
        var error = CurrentAPI.EventRecord(eventHandle, stream.StreamHandle);
        if (error != ROCmError.Success)
        {
            CurrentAPI.EventDestroy(eventHandle);
            eventHandle = IntPtr.Zero;
            ROCmException.ThrowIfFailed(error);
        }
    }

    /// <inheritdoc/>
    public override void Synchronize()
    {
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        using var binding = Accelerator.AsNotNull().BindScoped();
        ROCmException.ThrowIfFailed(CurrentAPI.EventSynchronize(eventHandle));
    }

    /// <inheritdoc/>
    public override TimeSpan MeasureFrom(ProfilingMarker marker)
    {
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        if (marker is not ROCmProfilingMarker startMarker ||
            startMarker.Accelerator != Accelerator)
        {
            throw new ArgumentException(
                "Both markers must belong to the same ROCm accelerator.",
                nameof(marker));
        }

        ObjectDisposedException.ThrowIf(startMarker.IsDisposed, startMarker);
        using var binding = Accelerator.AsNotNull().BindScoped();
        startMarker.Synchronize();
        Synchronize();
        ROCmException.ThrowIfFailed(CurrentAPI.EventElapsedTime(
            out float milliseconds, startMarker.eventHandle, eventHandle));
        return TimeSpan.FromMilliseconds(milliseconds);
    }

    /// <inheritdoc/>
    protected override void DisposeAcceleratorObject(bool disposing)
    {
        if (eventHandle == IntPtr.Zero) return;
        var error = CurrentAPI.EventDestroy(eventHandle);
        eventHandle = IntPtr.Zero;
        if (disposing) ROCmException.ThrowIfFailed(error);
    }
}
