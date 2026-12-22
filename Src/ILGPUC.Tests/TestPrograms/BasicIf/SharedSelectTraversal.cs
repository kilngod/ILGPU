// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: SharedSelectTraversal.cs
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
    public static void SharedSelect(Index1D index, ArrayView<int> input,
        ArrayView<int> output)
    {
        int peak = int.MinValue;
        int sample0 = input[0];
        peak = ((sample0 & 3) != 1) & (sample0 > peak) ? sample0 : peak;
        int sample1 = input[1];
        peak = ((sample1 & 3) != 1) & (sample1 > peak) ? sample1 : peak;
        int sample2 = input[2];
        peak = ((sample2 & 3) != 1) & (sample2 > peak) ? sample2 : peak;
        int sample3 = input[3];
        peak = ((sample3 & 3) != 1) & (sample3 > peak) ? sample3 : peak;
        int sample4 = input[4];
        peak = ((sample4 & 3) != 1) & (sample4 > peak) ? sample4 : peak;
        int sample5 = input[5];
        peak = ((sample5 & 3) != 1) & (sample5 > peak) ? sample5 : peak;
        int sample6 = input[6];
        peak = ((sample6 & 3) != 1) & (sample6 > peak) ? sample6 : peak;
        int sample7 = input[7];
        peak = ((sample7 & 3) != 1) & (sample7 > peak) ? sample7 : peak;
        int sample8 = input[8];
        peak = ((sample8 & 3) != 1) & (sample8 > peak) ? sample8 : peak;
        int sample9 = input[9];
        peak = ((sample9 & 3) != 1) & (sample9 > peak) ? sample9 : peak;
        int sample10 = input[10];
        peak = ((sample10 & 3) != 1) & (sample10 > peak) ? sample10 : peak;
        int sample11 = input[11];
        peak = ((sample11 & 3) != 1) & (sample11 > peak) ? sample11 : peak;
        int sample12 = input[12];
        peak = ((sample12 & 3) != 1) & (sample12 > peak) ? sample12 : peak;
        int sample13 = input[13];
        peak = ((sample13 & 3) != 1) & (sample13 > peak) ? sample13 : peak;
        int sample14 = input[14];
        peak = ((sample14 & 3) != 1) & (sample14 > peak) ? sample14 : peak;
        int sample15 = input[15];
        peak = ((sample15 & 3) != 1) & (sample15 > peak) ? sample15 : peak;
        int sample16 = input[16];
        peak = ((sample16 & 3) != 1) & (sample16 > peak) ? sample16 : peak;
        int sample17 = input[17];
        peak = ((sample17 & 3) != 1) & (sample17 > peak) ? sample17 : peak;
        int sample18 = input[18];
        peak = ((sample18 & 3) != 1) & (sample18 > peak) ? sample18 : peak;
        int sample19 = input[19];
        peak = ((sample19 & 3) != 1) & (sample19 > peak) ? sample19 : peak;
        int sample20 = input[20];
        peak = ((sample20 & 3) != 1) & (sample20 > peak) ? sample20 : peak;
        int sample21 = input[21];
        peak = ((sample21 & 3) != 1) & (sample21 > peak) ? sample21 : peak;
        int sample22 = input[22];
        peak = ((sample22 & 3) != 1) & (sample22 > peak) ? sample22 : peak;
        int sample23 = input[23];
        peak = ((sample23 & 3) != 1) & (sample23 > peak) ? sample23 : peak;
        output[index] = peak;
    }
}

static class Program
{
    static void Main()
    {
        using var context = Context.Create(b => b.ROCm());
        var device = context.GetPreferredDevice(preferCPU: true);
        using var accelerator = device.CreateAccelerator(context);
        var stream = accelerator.DefaultStream;
        using var input = stream.Allocate1D<int>(26);
        using var output = stream.Allocate1D<int>(7);
        foreach (var data in new[]
        {
            Enumerable.Range(0, 24).Select(i => i - 31).ToArray(),
            Enumerable.Range(0, 24).Select(i => 23 - i).ToArray(),
            Enumerable.Repeat(int.MinValue, 24).ToArray(),
            Enumerable.Range(0, 24).Select(i => i == 7 ? int.MaxValue : 0).ToArray(),
        })
        {
            var guarded = new[] { -7119 }.Concat(data).Append(-7119).ToArray();
            input.CopyFromCPU(stream, guarded);
            output.CopyFromCPU(stream, Enumerable.Repeat(-7119, 7).ToArray());
            stream.Launch((Index1D)5, index => Kernels.SharedSelect(index,
                input.View.SubView(1, 24), output.View.SubView(1, 5)));
            stream.Synchronize();
            var got = output.GetAsArray1D(stream);
            int expected = data.Where(v => (v & 3) != 1)
                .DefaultIfEmpty(int.MinValue).Max();
            if (got[0] != -7119 || got[6] != -7119 ||
                got.Skip(1).Take(5).Any(v => v != expected) ||
                !input.GetAsArray1D(stream).SequenceEqual(guarded))
                throw new Exception("Shared-select value/guard/input mismatch");
        }
        Console.WriteLine("Shared select traversal passed");
    }
}
