using System;

namespace ILGPU.Runtime;

/// <summary>A typed launch ABI implemented by a prepared runtime kernel.</summary>
/// <typeparam name="TArguments">The immutable argument structure understood by the kernel.</typeparam>
public interface IKernelLauncher<TArguments> where TArguments : struct
{
    /// <summary>Submits a kernel with the validated stream ownership and configuration.</summary>
    void Launch(AcceleratorStream stream, in KernelConfig config, in TArguments arguments);
}

partial class AcceleratorStream
{
    /// <summary>Launches a prepared kernel through its typed provider ABI.</summary>
    /// <typeparam name="TArguments">The kernel argument structure.</typeparam>
    /// <param name="kernel">The loaded runtime kernel.</param>
    /// <param name="config">The logical launch dimensions.</param>
    /// <param name="arguments">The kernel arguments.</param>
    public void Launch<TArguments>(Kernel kernel, in KernelConfig config, in TArguments arguments)
        where TArguments : struct
    {
        ArgumentNullException.ThrowIfNull(kernel);
        VerifyNotDisposed();
        ObjectDisposedException.ThrowIf(kernel.IsDisposed || Accelerator!.IsDisposed, kernel);
        if (!ReferenceEquals(kernel.Accelerator, Accelerator))
            throw new ArgumentException("Stream and kernel must belong to the same accelerator.", nameof(kernel));
        if (kernel is not IKernelLauncher<TArguments> launcher)
            throw new NotSupportedException("This kernel does not implement the requested typed launch ABI.");
        var prepared = PrepareKernelLaunch(kernel, config);
        launcher.Launch(this, prepared, arguments);
    }
}
