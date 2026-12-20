// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: ROCmCompletionEvent.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using ILGPU.Util;
using System;
using System.Threading;
using System.Threading.Tasks;
using static ILGPU.Runtime.ROCm.ROCmAPI;

namespace ILGPU.Runtime.ROCm;

/// <summary>
/// Reusable completion fence on one borrowed ROCm stream. Does not require profiling.
/// </summary>
/// <remarks>
/// RecordAsync enqueues the event before returning. Completion waits on a worker,
/// following AcceleratorStream.SynchronizeAsync, and does not include work queued
/// after the event. Only one record/wait may be outstanding. Keep the stream and
/// accelerator alive; disposal joins an outstanding wait before releasing the event.
/// </remarks>
public sealed class ROCmCompletionEvent : AcceleratorObject
{
    private readonly object gate = new();
    private readonly ROCmStream stream;
    private IntPtr handle;
    private bool waiting, closing;

    internal ROCmCompletionEvent(ROCmStream stream)
        : base(stream.Accelerator.AsNotNull())
    {
        this.stream = stream;
        using var binding = stream.BindScoped();
        ROCmException.ThrowIfFailed(CurrentAPI.EventCreate(out handle));
    }

    /// <summary>Records a fence and asynchronously waits for that fence only.</summary>
    /// <returns>Completion of all stream work preceding the recorded event.</returns>
    public Task RecordAsync()
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(IsDisposed || closing || stream.IsDisposed,
                this);
            if (waiting)
                throw new InvalidOperationException("A completion wait is in progress.");
            using var binding = stream.BindScoped();
            ROCmException.ThrowIfFailed(
                CurrentAPI.EventRecord(handle, stream.StreamHandle));
            waiting = true;
            try { return Task.Run(Wait); }
            catch
            {
                waiting = false;
                ROCmException.ThrowIfFailed(CurrentAPI.EventSynchronize(handle));
                throw;
            }
        }
    }

    private void Wait()
    {
        try
        {
            using var binding = stream.BindScoped();
            ROCmException.ThrowIfFailed(CurrentAPI.EventSynchronize(handle));
        }
        finally
        {
            lock (gate) { waiting = false; Monitor.PulseAll(gate); }
        }
    }

    /// <inheritdoc/>
    protected override void DisposeAcceleratorObject(bool disposing)
    {
        lock (gate)
        {
            closing = true;
            while (waiting) Monitor.Wait(gate);
            if (handle == IntPtr.Zero) return;
            using var binding = Accelerator.AsNotNull().BindScoped();
            var error = CurrentAPI.EventDestroy(handle);
            handle = IntPtr.Zero;
            if (disposing) ROCmException.ThrowIfFailed(error);
        }
    }
}
