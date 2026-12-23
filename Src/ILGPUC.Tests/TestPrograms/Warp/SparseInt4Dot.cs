// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: SparseInt4Dot.cs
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
    public static void SparseInt4Dot(KernelIndex index, ArrayView<int> operands,
        ArrayView<int> output)
    {
        int lane = index.GroupIndex;
        var c = new WmmaInt32Fragment
        {
            Slot0 = lane * 8, Slot1 = lane * 8 + 1,
            Slot2 = lane * 8 + 2, Slot3 = lane * 8 + 3,
            Slot4 = lane * 8 + 4, Slot5 = lane * 8 + 5,
            Slot6 = lane * 8 + 6, Slot7 = lane * 8 + 7,
        };
        c = Warp.SparseWmmaInt4I32Wave32Gfx12(operands[0],
            new WarpInt32x2 { X = operands[1], Y = operands[1] }, c, 0x4444);
        c = Warp.SparseWmmaInt4I32Wave32Gfx12(operands[0],
            new WarpInt32x2 { X = operands[1], Y = operands[1] }, c, 0x4444);
        output[lane * 8] = c.Slot0;
        output[lane * 8 + 1] = c.Slot1;
        output[lane * 8 + 2] = c.Slot2;
        output[lane * 8 + 3] = c.Slot3;
        output[lane * 8 + 4] = c.Slot4;
        output[lane * 8 + 5] = c.Slot5;
        output[lane * 8 + 6] = c.Slot6;
        output[lane * 8 + 7] = c.Slot7;
        output[256 + lane] = Warp.Dot4Int8WrapGfx12(
            operands[0], operands[1], int.MaxValue);
    }
}

static class Program
{
    static void Main()
    {
        using var context = Context.Create(b => b.ROCm());
        var device = context.GetDevice<ROCmDevice>(0);
        if (device.Architecture.Split(':')[0] != "gfx1201")
            throw new Exception("INT4 test requires gfx1201");
        using var accelerator = device.CreateAccelerator(context);
        var stream = accelerator.DefaultStream;
        using var operands = stream.Allocate1D<int>(4);
        using var output = stream.Allocate1D<int>(290);
        for (int left = 0; left < 16; left++)
        for (int right = 0; right < 16; right++)
        {
            var input = new[] { -7119, unchecked((int)(left * 0x11111111u)),
                unchecked((int)(right * 0x11111111u)), -7119 };
            operands.CopyFromCPU(stream, input);
            output.CopyFromCPU(stream, Enumerable.Repeat(-7119, 290).ToArray());
            stream.Launch(new KernelConfig((Index1D)1, (Index1D)32),
                index => Kernels.SparseInt4Dot(index, operands.View.SubView(1, 2),
                    output.View.SubView(1, 288)));
            stream.Synchronize();
            var actual = output.GetAsArray1D(stream);
            int a = left < 8 ? left : left - 16;
            int b = right < 8 ? right : right - 16;
            int dotA = unchecked((sbyte)(left * 17));
            int dotB = unchecked((sbyte)(right * 17));
            if (!actual.Skip(257).Take(32).All(value =>
                    value == unchecked(int.MaxValue + 4 * dotA * dotB)))
                throw new Exception("Signed dot/overflow mismatch");
            if (actual[0] != -7119 || actual[289] != -7119 ||
                !actual.Skip(1).Take(256).SequenceEqual(
                    Enumerable.Range(0, 256).Select(i => i + 32 * a * b)) ||
                !operands.GetAsArray1D(stream).SequenceEqual(input))
                throw new Exception("Sparse INT4 signed/accumulator/guard mismatch");
        }
        Console.WriteLine("Sparse INT4 and signed dot passed");
    }
}

