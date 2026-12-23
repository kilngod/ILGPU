// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                        Copyright (c) 2017-2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: UnsignedViewMarshalling.cs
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
    public static void U64(KernelIndex index, ArrayView<ulong> a, ArrayView<ulong> b)
    {
        int i = index.GroupIndex;
        b[i] = unchecked(a[i] * 17UL + 0x8000000000000001UL);
    }
    public static void U32(KernelIndex index, ArrayView<uint> a, ArrayView<uint> b)
    {
        int i = index.GroupIndex;
        b[i] = unchecked(a[i] * 17U + 0x80000001U);
    }
}
static class Program
{
    static void Main()
    {
        using var context = Context.Create(b => b.ROCm());
        using var accelerator = context.GetDevice<ROCmDevice>(0).CreateAccelerator(context);
        var stream = accelerator.DefaultStream;
        ulong[] a = Enumerable.Range(0, 34).Select(i =>
            unchecked((ulong)i * 0x0102030405060708UL)).ToArray();
        uint[] u = Enumerable.Range(0, 34).Select(i =>
            unchecked((uint)i * 0x10203040U)).ToArray();
        using var av = stream.Allocate1D(a);
        using var bv = stream.Allocate1D<ulong>(34);
        using var uv = stream.Allocate1D(u);
        using var vv = stream.Allocate1D<uint>(34);
        for (int repeat = 0; repeat < 3; repeat++)
        {
            bv.CopyFromCPU(stream, Enumerable.Repeat(99UL, 34).ToArray());
            vv.CopyFromCPU(stream, Enumerable.Repeat(99U, 34).ToArray());
            stream.Launch(new KernelConfig((Index1D)1, (Index1D)32),
                index => Kernels.U64(index, av.View.SubView(1, 32),
                    bv.View.SubView(1, 32)));
            stream.Launch(new KernelConfig((Index1D)1, (Index1D)32),
                index => Kernels.U32(index, uv.View.SubView(1, 32),
                    vv.View.SubView(1, 32)));
            stream.Synchronize();
            var actual = bv.GetAsArray1D(stream);
            var actual32 = vv.GetAsArray1D(stream);
            if (actual[0] != 99 || actual[33] != 99 ||
                actual32[0] != 99 || actual32[33] != 99)
                throw new Exception("Unsigned view guard");
            for (int i = 1; i <= 32; i++)
                if (actual[i] != unchecked(a[i] * 17UL + 0x8000000000000001UL) ||
                    actual32[i] != unchecked(u[i] * 17U + 0x80000001U))
                    throw new Exception("Unsigned view payload");
        }
        Console.WriteLine("Unsigned view marshalling passed");
    }
}
