// Copyright (c) 2026 ILGPU Project
// Licensed under the University of Illinois Open Source License.
using System;
using System.Runtime.CompilerServices;
using ILGPU;
using ILGPU.Runtime;

static class Kernels
{
    public static void Probe(Index1D index, ArrayView<int> output)
    {
        int lane = index.X;
        output[lane + 16] = Solve(lane, output, out int value);
        output[lane] = value;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int Solve(int limit, ArrayView<int> output, out int value)
    {
        int left = 3, right = 11;
        value = -999;
        for (int i = 0; i < limit; i++)
        {
            int previous = left;
            left = right;
            right = previous + i;
            if (i == 2 && limit == 4)
            {
                value = left + right;
                return 17;
            }
            if (i == 3 && limit == 6)
                break;
        }
        output[8 + limit] = left;
        value = left - right;
        return 23;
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
        using var output = stream.Allocate1D<int>(24);
        output.CopyFromCPU(stream, new int[] {
            777,777,777,777,777,777,777,777,777,777,777,777,
            777,777,777,777,777,777,777,777,777,777,777,777 });
        stream.Launch((Index1D)8, index => Kernels.Probe(index, output.View));
        stream.Synchronize();
        int[] expected = [ -8,8,-9,7,17,6,-10,5,3,11,3,12,777,15,5,20,
            23,23,23,23,17,23,23,23 ];
        int[] actual = output.GetAsArray1D();
        for (int i = 0; i < expected.Length; i++)
            if (actual[i] != expected[i])
                throw new Exception($"Helper edge {i}: {actual[i]} != {expected[i]}");
        Console.WriteLine("Helper edges passed");
    }
}
