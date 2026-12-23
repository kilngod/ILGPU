// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: ForExhaustionPhi.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using System;
using System.Linq;
using ILGPU;
using ILGPU.Runtime;
using ILGPU.Runtime.ROCm;

static class Kernels
{
    public static void Probe(KernelIndex index, ArrayView<int> input,
        ArrayView<int> settings, ArrayView<int> output)
    {
        int lane = index.GroupIndex, observed = -7;
        for (int poll = settings[1]; poll < settings[0]; ++poll)
        {
            observed = input[lane * 64 + poll];
            if (observed == 1) break;
        }
        output[lane] = observed;
    }
    public static void AtomicProbe(KernelIndex index, ArrayView<int> input,
        ArrayView<int> settings, ArrayView<int> output)
    {
        int lane = index.GroupIndex, observed = -7;
        for (int poll = settings[1]; poll < settings[0]; ++poll)
        {
            observed = Atomic.LoadAcquireDeviceGfx12(ref input[lane * 64 + poll]);
            if (observed == 1) break;
        }
        Atomic.StoreReleaseDeviceGfx12(ref output[lane], observed);
    }
}
static class Program
{
    static void Main()
    {
        using var context = Context.Create(b => b.ROCm());
        using var accelerator = context.GetDevice<ROCmDevice>(0)
            .CreateAccelerator(context);
        var stream = accelerator.DefaultStream;
        using var input = stream.Allocate1D<int>(2050);
        using var settings = stream.Allocate1D<int>(2);
        using var output = stream.Allocate1D<int>(34);
        foreach (int bound in new[] { 0, 1, 4, 64 })
        foreach (int start in new[] { 0, 2 })
        foreach (int fixture in new[] { 0, 1, 2, 3, 4 })
        {
            var a = Enumerable.Repeat(-7119, 2050).ToArray();
            for (int lane = 0; lane < 32; ++lane)
                for (int poll = 0; poll < 64; ++poll)
                    a[1 + lane * 64 + poll] = fixture == 1 ? 1 :
                        fixture == 2 && poll == bound - 1 ? 1 :
                        fixture == 3 ? lane + 2 : fixture == 4 ? poll + 2 : 0;
            input.CopyFromCPU(stream, a);
            settings.CopyFromCPU(stream, new[] { bound, start });
            output.CopyFromCPU(stream, Enumerable.Repeat(-7119, 34).ToArray());
            stream.Launch(new KernelConfig((Index1D)1, (Index1D)32),
                index => Kernels.Probe(index, input.View.SubView(1, 2048),
                    settings.View, output.View.SubView(1, 32)));
            stream.Synchronize(); var plain = output.GetAsArray1D(stream);
            output.CopyFromCPU(stream, Enumerable.Repeat(-7119, 34).ToArray());
            stream.Launch(new KernelConfig((Index1D)1, (Index1D)32),
                index => Kernels.AtomicProbe(index, input.View.SubView(1, 2048),
                    settings.View, output.View.SubView(1, 32)));
            stream.Synchronize(); var actual = output.GetAsArray1D(stream);
            if (!plain.SequenceEqual(actual))
                throw new Exception("Ordinary/acquire loop results differ");
            for (int lane = 0; lane < 32; ++lane)
            {
                int expected = -7;
                for (int poll = start; poll < bound; ++poll)
                {
                    expected = a[1 + lane * 64 + poll];
                    if (expected == 1) break;
                }
                if (actual[1 + lane] != expected)
                    throw new Exception(
                        $"For exit phi: {bound}/{start}/{fixture}/{lane}");
            }
            if (actual[0] != -7119 || actual[33] != -7119 ||
                !input.GetAsArray1D(stream).SequenceEqual(a))
                throw new Exception("For exit guard/input mismatch");
        }
        Console.WriteLine("For exhaustion and break phis passed");
    }
}
