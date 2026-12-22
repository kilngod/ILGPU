// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: RuntimeFoldStorage.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

// Runtime for/while folds must store the final accumulator, including zero trips.

using System;
using System.Linq;
using ILGPU;
using ILGPU.Runtime;

static class Kernels
{
    private static short Store(float value)
    {
        int bits = BitConverter.SingleToInt32Bits(value);
        int sign = (bits >> 16) & 0x8000;
        int exponent = (bits >> 23) & 255;
        int fraction = (bits >> 13) & 1023;
        if (exponent < 113) return (short)sign;
        return (short)(sign | ((exponent - 112) << 10) | fraction);
    }

    public static void ForFold(Index1D index, ArrayView<float> input,
        ArrayView<int> output, int length)
    {
        float sum = 0;
        for (int j = 0; j < length; j++) sum += input[j];
        output[index] = Store(sum);
    }

    public static void WhileFold(Index1D index, ArrayView<float> input,
        ArrayView<int> output, int length)
    {
        float sum = 0;
        int remaining = length;
        while (remaining > 0)
        {
            sum += input[remaining - 1];
            remaining = remaining == 1 ? 0 : remaining - 1;
        }
        output[index] = Store(sum);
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
        using var input = stream.Allocate1D(Enumerable.Repeat(1f, 129).ToArray());
        using var output = stream.Allocate1D<int>(4);
        foreach (int length in new[] { 0, 1, 33, 65, 129 })
        {
            stream.Launch((Index1D)4, index =>
                Kernels.ForFold(index, input.View, output.View, length));
            stream.Synchronize();
            int expected = BitConverter.HalfToInt16Bits((System.Half)(float)length);
            if (output.GetAsArray1D().Any(value => value != expected))
                throw new Exception("For-fold final storage value mismatch");
            stream.Launch((Index1D)4, index =>
                Kernels.WhileFold(index, input.View, output.View, length));
            stream.Synchronize();
            if (output.GetAsArray1D().Any(value => value != expected))
                throw new Exception("While-fold final storage value mismatch");
        }
        Console.WriteLine("Runtime fold storage passed");
    }
}
