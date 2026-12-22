// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: DeepPhi.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------


// disable: max_line_length
// Test program: DeepPhi
// Kernel with deep nesting requiring multiple phi nodes.
// Values 100, 150, 200, 250, 300, 350 exercise all joins and boundaries.
// Expected output: 1 2 2 3 3 4

using System;
using ILGPU;
using ILGPU.Runtime;

static class Kernels
{
    public static void DeepPhiKernel(
        Index1D index, ArrayView1D<int, Stride1D.Dense> data, int value)
    {
        int result;
        if (value > 100)
        {
            if (value > 200)
            {
                if (value > 300)
                    result = 4;
                else
                    result = 3;
            }
            else
            {
                result = 2;
            }
        }
        else
        {
            result = 1;
        }

        data[index] = result;
    }
}

static class Program
{
    static void Main()
    {
        using var context = Context.Create(b => b.Default());
        using var accelerator = context.GetPreferredDevice(preferCPU: true)
            .CreateAccelerator(context);
        var stream = accelerator.DefaultStream;

        using var buffer = stream.Allocate1D<int>(1);
        foreach (int value in new[] { 100, 150, 200, 250, 300, 350 })
        {
            stream.Launch((Index1D)1, index =>
                Kernels.DeepPhiKernel(index, buffer.View, value));
            stream.Synchronize();
            Console.WriteLine(buffer.GetAsArray1D()[0]);
        }
    }
}
