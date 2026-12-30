// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------
// disable: max_line_length

// Derived reciprocal arithmetic: Copyright (c) 2026 ILGPU.Maths contributors.
// Distributed under the MIT license, reproduced below.
// MIT License
// 
// Copyright (c) 2026 ILGPU.Maths contributors
// 
// Permission is hereby granted, free of charge, to any person obtaining a copy
// of this software and associated documentation files (the "Software"), to deal
// in the Software without restriction, including without limitation the rights
// to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
// copies of the Software, and to permit persons to whom the Software is
// furnished to do so, subject to the following conditions:
// 
// The above copyright notice and this permission notice shall be included in all
// copies or substantial portions of the Software.
// 
// THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
// IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
// FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
// AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
// LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
// OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
// SOFTWARE.

using System;
using System.Linq;
using ILGPU;
using ILGPU.Runtime;
static class InlineReciprocalKernels
{
    public static void CF32Probe(KernelIndex index,ArrayView<float> a,ArrayView<float> b,ArrayView<int> info)
    {
        if(info[0]!=0)return;
        float sumReal=1,sumImaginary=0;var dr=a[0];var di=a[1];
                var divisionA = sumReal; var divisionB = sumImaginary;
                var divisionC = dr; var divisionD = di;
                var numeratorMagnitude = System.MathF.Max(System.MathF.Abs(divisionA), System.MathF.Abs(divisionB));
                var denominatorMagnitude = System.MathF.Max(System.MathF.Abs(divisionC), System.MathF.Abs(divisionD));
                bool divisionNonzero = denominatorMagnitude != 0;
                int divisionExponent = 0;
                // Normalize by exact powers of two before forming either product sum.
                // Each loop takes at most five iterations for finite IEEE inputs.
                if (numeratorMagnitude >= 4294967296f && numeratorMagnitude <= 3.4028234663852886E+38f) { divisionA *= 2.3283064365386963E-10f; divisionB *= 2.3283064365386963E-10f; numeratorMagnitude *= 2.3283064365386963E-10f; divisionExponent += 32; }
if (numeratorMagnitude >= 4294967296f && numeratorMagnitude <= 3.4028234663852886E+38f) { divisionA *= 2.3283064365386963E-10f; divisionB *= 2.3283064365386963E-10f; numeratorMagnitude *= 2.3283064365386963E-10f; divisionExponent += 32; }
if (numeratorMagnitude >= 4294967296f && numeratorMagnitude <= 3.4028234663852886E+38f) { divisionA *= 2.3283064365386963E-10f; divisionB *= 2.3283064365386963E-10f; numeratorMagnitude *= 2.3283064365386963E-10f; divisionExponent += 32; }
if (numeratorMagnitude >= 4294967296f && numeratorMagnitude <= 3.4028234663852886E+38f) { divisionA *= 2.3283064365386963E-10f; divisionB *= 2.3283064365386963E-10f; numeratorMagnitude *= 2.3283064365386963E-10f; divisionExponent += 32; }
if (numeratorMagnitude >= 4294967296f && numeratorMagnitude <= 3.4028234663852886E+38f) { divisionA *= 2.3283064365386963E-10f; divisionB *= 2.3283064365386963E-10f; numeratorMagnitude *= 2.3283064365386963E-10f; divisionExponent += 32; }

                if (numeratorMagnitude > 0 && numeratorMagnitude < 1) { divisionA *= 4294967296f; divisionB *= 4294967296f; numeratorMagnitude *= 4294967296f; divisionExponent -= 32; }
if (numeratorMagnitude > 0 && numeratorMagnitude < 1) { divisionA *= 4294967296f; divisionB *= 4294967296f; numeratorMagnitude *= 4294967296f; divisionExponent -= 32; }
if (numeratorMagnitude > 0 && numeratorMagnitude < 1) { divisionA *= 4294967296f; divisionB *= 4294967296f; numeratorMagnitude *= 4294967296f; divisionExponent -= 32; }
if (numeratorMagnitude > 0 && numeratorMagnitude < 1) { divisionA *= 4294967296f; divisionB *= 4294967296f; numeratorMagnitude *= 4294967296f; divisionExponent -= 32; }
if (numeratorMagnitude > 0 && numeratorMagnitude < 1) { divisionA *= 4294967296f; divisionB *= 4294967296f; numeratorMagnitude *= 4294967296f; divisionExponent -= 32; }

                if (denominatorMagnitude >= 4294967296f && denominatorMagnitude <= 3.4028234663852886E+38f) { divisionC *= 2.3283064365386963E-10f; divisionD *= 2.3283064365386963E-10f; denominatorMagnitude *= 2.3283064365386963E-10f; divisionExponent -= 32; }
if (denominatorMagnitude >= 4294967296f && denominatorMagnitude <= 3.4028234663852886E+38f) { divisionC *= 2.3283064365386963E-10f; divisionD *= 2.3283064365386963E-10f; denominatorMagnitude *= 2.3283064365386963E-10f; divisionExponent -= 32; }
if (denominatorMagnitude >= 4294967296f && denominatorMagnitude <= 3.4028234663852886E+38f) { divisionC *= 2.3283064365386963E-10f; divisionD *= 2.3283064365386963E-10f; denominatorMagnitude *= 2.3283064365386963E-10f; divisionExponent -= 32; }
if (denominatorMagnitude >= 4294967296f && denominatorMagnitude <= 3.4028234663852886E+38f) { divisionC *= 2.3283064365386963E-10f; divisionD *= 2.3283064365386963E-10f; denominatorMagnitude *= 2.3283064365386963E-10f; divisionExponent -= 32; }
if (denominatorMagnitude >= 4294967296f && denominatorMagnitude <= 3.4028234663852886E+38f) { divisionC *= 2.3283064365386963E-10f; divisionD *= 2.3283064365386963E-10f; denominatorMagnitude *= 2.3283064365386963E-10f; divisionExponent -= 32; }

                if (denominatorMagnitude > 0 && denominatorMagnitude < 1) { divisionC *= 4294967296f; divisionD *= 4294967296f; denominatorMagnitude *= 4294967296f; divisionExponent += 32; }
if (denominatorMagnitude > 0 && denominatorMagnitude < 1) { divisionC *= 4294967296f; divisionD *= 4294967296f; denominatorMagnitude *= 4294967296f; divisionExponent += 32; }
if (denominatorMagnitude > 0 && denominatorMagnitude < 1) { divisionC *= 4294967296f; divisionD *= 4294967296f; denominatorMagnitude *= 4294967296f; divisionExponent += 32; }
if (denominatorMagnitude > 0 && denominatorMagnitude < 1) { divisionC *= 4294967296f; divisionD *= 4294967296f; denominatorMagnitude *= 4294967296f; divisionExponent += 32; }
if (denominatorMagnitude > 0 && denominatorMagnitude < 1) { divisionC *= 4294967296f; divisionD *= 4294967296f; denominatorMagnitude *= 4294967296f; divisionExponent += 32; }

                var divisionNorm = divisionC * divisionC + divisionD * divisionD;
                var qr = divisionNonzero ? (divisionA * divisionC + divisionB * divisionD) / divisionNorm : divisionA;
                var qi = divisionNonzero ? (divisionB * divisionC - divisionA * divisionD) / divisionNorm : divisionB;
                if (divisionExponent > 0) { qr *= 4294967296f; qi *= 4294967296f; divisionExponent -= 32; }
if (divisionExponent > 0) { qr *= 4294967296f; qi *= 4294967296f; divisionExponent -= 32; }
if (divisionExponent > 0) { qr *= 4294967296f; qi *= 4294967296f; divisionExponent -= 32; }
if (divisionExponent > 0) { qr *= 4294967296f; qi *= 4294967296f; divisionExponent -= 32; }
if (divisionExponent > 0) { qr *= 4294967296f; qi *= 4294967296f; divisionExponent -= 32; }
if (divisionExponent > 0) { qr *= 4294967296f; qi *= 4294967296f; divisionExponent -= 32; }
if (divisionExponent > 0) { qr *= 4294967296f; qi *= 4294967296f; divisionExponent -= 32; }
if (divisionExponent > 0) { qr *= 4294967296f; qi *= 4294967296f; divisionExponent -= 32; }
if (divisionExponent > 0) { qr *= 4294967296f; qi *= 4294967296f; divisionExponent -= 32; }
if (divisionExponent > 0) { qr *= 4294967296f; qi *= 4294967296f; divisionExponent -= 32; }

                if (divisionExponent < 0) { qr *= 2.3283064365386963E-10f; qi *= 2.3283064365386963E-10f; divisionExponent += 32; }
if (divisionExponent < 0) { qr *= 2.3283064365386963E-10f; qi *= 2.3283064365386963E-10f; divisionExponent += 32; }
if (divisionExponent < 0) { qr *= 2.3283064365386963E-10f; qi *= 2.3283064365386963E-10f; divisionExponent += 32; }
if (divisionExponent < 0) { qr *= 2.3283064365386963E-10f; qi *= 2.3283064365386963E-10f; divisionExponent += 32; }
if (divisionExponent < 0) { qr *= 2.3283064365386963E-10f; qi *= 2.3283064365386963E-10f; divisionExponent += 32; }
if (divisionExponent < 0) { qr *= 2.3283064365386963E-10f; qi *= 2.3283064365386963E-10f; divisionExponent += 32; }
if (divisionExponent < 0) { qr *= 2.3283064365386963E-10f; qi *= 2.3283064365386963E-10f; divisionExponent += 32; }
if (divisionExponent < 0) { qr *= 2.3283064365386963E-10f; qi *= 2.3283064365386963E-10f; divisionExponent += 32; }
if (divisionExponent < 0) { qr *= 2.3283064365386963E-10f; qi *= 2.3283064365386963E-10f; divisionExponent += 32; }
if (divisionExponent < 0) { qr *= 2.3283064365386963E-10f; qi *= 2.3283064365386963E-10f; divisionExponent += 32; }

                if (!divisionNonzero) { qr = sumReal; qi = sumImaginary; }
        b[0]=qr;b[1]=qi;
    }

    public static void CF64Probe(KernelIndex index,ArrayView<double> a,ArrayView<double> b,ArrayView<int> info)
    {
        if(info[0]!=0)return;
        double sumReal=1,sumImaginary=0;var dr=a[0];var di=a[1];
                var divisionA = sumReal; var divisionB = sumImaginary;
                var divisionC = dr; var divisionD = di;
                var numeratorMagnitude = System.Math.Max(System.Math.Abs(divisionA), System.Math.Abs(divisionB));
                var denominatorMagnitude = System.Math.Max(System.Math.Abs(divisionC), System.Math.Abs(divisionD));
                bool divisionNonzero = denominatorMagnitude != 0;
                int divisionExponent = 0;
                // Normalize by exact powers of two before forming either product sum.
                // Each loop takes at most five iterations for finite IEEE inputs.
                if (numeratorMagnitude >= 1.157920892373162E+77d && numeratorMagnitude <= 1.7976931348623157E+308d) { divisionA *= 8.636168555094445E-78d; divisionB *= 8.636168555094445E-78d; numeratorMagnitude *= 8.636168555094445E-78d; divisionExponent += 256; }
if (numeratorMagnitude >= 1.157920892373162E+77d && numeratorMagnitude <= 1.7976931348623157E+308d) { divisionA *= 8.636168555094445E-78d; divisionB *= 8.636168555094445E-78d; numeratorMagnitude *= 8.636168555094445E-78d; divisionExponent += 256; }
if (numeratorMagnitude >= 1.157920892373162E+77d && numeratorMagnitude <= 1.7976931348623157E+308d) { divisionA *= 8.636168555094445E-78d; divisionB *= 8.636168555094445E-78d; numeratorMagnitude *= 8.636168555094445E-78d; divisionExponent += 256; }
if (numeratorMagnitude >= 1.157920892373162E+77d && numeratorMagnitude <= 1.7976931348623157E+308d) { divisionA *= 8.636168555094445E-78d; divisionB *= 8.636168555094445E-78d; numeratorMagnitude *= 8.636168555094445E-78d; divisionExponent += 256; }
if (numeratorMagnitude >= 1.157920892373162E+77d && numeratorMagnitude <= 1.7976931348623157E+308d) { divisionA *= 8.636168555094445E-78d; divisionB *= 8.636168555094445E-78d; numeratorMagnitude *= 8.636168555094445E-78d; divisionExponent += 256; }

                if (numeratorMagnitude > 0 && numeratorMagnitude < 1) { divisionA *= 1.157920892373162E+77d; divisionB *= 1.157920892373162E+77d; numeratorMagnitude *= 1.157920892373162E+77d; divisionExponent -= 256; }
if (numeratorMagnitude > 0 && numeratorMagnitude < 1) { divisionA *= 1.157920892373162E+77d; divisionB *= 1.157920892373162E+77d; numeratorMagnitude *= 1.157920892373162E+77d; divisionExponent -= 256; }
if (numeratorMagnitude > 0 && numeratorMagnitude < 1) { divisionA *= 1.157920892373162E+77d; divisionB *= 1.157920892373162E+77d; numeratorMagnitude *= 1.157920892373162E+77d; divisionExponent -= 256; }
if (numeratorMagnitude > 0 && numeratorMagnitude < 1) { divisionA *= 1.157920892373162E+77d; divisionB *= 1.157920892373162E+77d; numeratorMagnitude *= 1.157920892373162E+77d; divisionExponent -= 256; }
if (numeratorMagnitude > 0 && numeratorMagnitude < 1) { divisionA *= 1.157920892373162E+77d; divisionB *= 1.157920892373162E+77d; numeratorMagnitude *= 1.157920892373162E+77d; divisionExponent -= 256; }

                if (denominatorMagnitude >= 1.157920892373162E+77d && denominatorMagnitude <= 1.7976931348623157E+308d) { divisionC *= 8.636168555094445E-78d; divisionD *= 8.636168555094445E-78d; denominatorMagnitude *= 8.636168555094445E-78d; divisionExponent -= 256; }
if (denominatorMagnitude >= 1.157920892373162E+77d && denominatorMagnitude <= 1.7976931348623157E+308d) { divisionC *= 8.636168555094445E-78d; divisionD *= 8.636168555094445E-78d; denominatorMagnitude *= 8.636168555094445E-78d; divisionExponent -= 256; }
if (denominatorMagnitude >= 1.157920892373162E+77d && denominatorMagnitude <= 1.7976931348623157E+308d) { divisionC *= 8.636168555094445E-78d; divisionD *= 8.636168555094445E-78d; denominatorMagnitude *= 8.636168555094445E-78d; divisionExponent -= 256; }
if (denominatorMagnitude >= 1.157920892373162E+77d && denominatorMagnitude <= 1.7976931348623157E+308d) { divisionC *= 8.636168555094445E-78d; divisionD *= 8.636168555094445E-78d; denominatorMagnitude *= 8.636168555094445E-78d; divisionExponent -= 256; }
if (denominatorMagnitude >= 1.157920892373162E+77d && denominatorMagnitude <= 1.7976931348623157E+308d) { divisionC *= 8.636168555094445E-78d; divisionD *= 8.636168555094445E-78d; denominatorMagnitude *= 8.636168555094445E-78d; divisionExponent -= 256; }

                if (denominatorMagnitude > 0 && denominatorMagnitude < 1) { divisionC *= 1.157920892373162E+77d; divisionD *= 1.157920892373162E+77d; denominatorMagnitude *= 1.157920892373162E+77d; divisionExponent += 256; }
if (denominatorMagnitude > 0 && denominatorMagnitude < 1) { divisionC *= 1.157920892373162E+77d; divisionD *= 1.157920892373162E+77d; denominatorMagnitude *= 1.157920892373162E+77d; divisionExponent += 256; }
if (denominatorMagnitude > 0 && denominatorMagnitude < 1) { divisionC *= 1.157920892373162E+77d; divisionD *= 1.157920892373162E+77d; denominatorMagnitude *= 1.157920892373162E+77d; divisionExponent += 256; }
if (denominatorMagnitude > 0 && denominatorMagnitude < 1) { divisionC *= 1.157920892373162E+77d; divisionD *= 1.157920892373162E+77d; denominatorMagnitude *= 1.157920892373162E+77d; divisionExponent += 256; }
if (denominatorMagnitude > 0 && denominatorMagnitude < 1) { divisionC *= 1.157920892373162E+77d; divisionD *= 1.157920892373162E+77d; denominatorMagnitude *= 1.157920892373162E+77d; divisionExponent += 256; }

                var divisionNorm = divisionC * divisionC + divisionD * divisionD;
                var qr = divisionNonzero ? (divisionA * divisionC + divisionB * divisionD) / divisionNorm : divisionA;
                var qi = divisionNonzero ? (divisionB * divisionC - divisionA * divisionD) / divisionNorm : divisionB;
                if (divisionExponent > 0) { qr *= 1.157920892373162E+77d; qi *= 1.157920892373162E+77d; divisionExponent -= 256; }
if (divisionExponent > 0) { qr *= 1.157920892373162E+77d; qi *= 1.157920892373162E+77d; divisionExponent -= 256; }
if (divisionExponent > 0) { qr *= 1.157920892373162E+77d; qi *= 1.157920892373162E+77d; divisionExponent -= 256; }
if (divisionExponent > 0) { qr *= 1.157920892373162E+77d; qi *= 1.157920892373162E+77d; divisionExponent -= 256; }
if (divisionExponent > 0) { qr *= 1.157920892373162E+77d; qi *= 1.157920892373162E+77d; divisionExponent -= 256; }
if (divisionExponent > 0) { qr *= 1.157920892373162E+77d; qi *= 1.157920892373162E+77d; divisionExponent -= 256; }
if (divisionExponent > 0) { qr *= 1.157920892373162E+77d; qi *= 1.157920892373162E+77d; divisionExponent -= 256; }
if (divisionExponent > 0) { qr *= 1.157920892373162E+77d; qi *= 1.157920892373162E+77d; divisionExponent -= 256; }
if (divisionExponent > 0) { qr *= 1.157920892373162E+77d; qi *= 1.157920892373162E+77d; divisionExponent -= 256; }
if (divisionExponent > 0) { qr *= 1.157920892373162E+77d; qi *= 1.157920892373162E+77d; divisionExponent -= 256; }

                if (divisionExponent < 0) { qr *= 8.636168555094445E-78d; qi *= 8.636168555094445E-78d; divisionExponent += 256; }
if (divisionExponent < 0) { qr *= 8.636168555094445E-78d; qi *= 8.636168555094445E-78d; divisionExponent += 256; }
if (divisionExponent < 0) { qr *= 8.636168555094445E-78d; qi *= 8.636168555094445E-78d; divisionExponent += 256; }
if (divisionExponent < 0) { qr *= 8.636168555094445E-78d; qi *= 8.636168555094445E-78d; divisionExponent += 256; }
if (divisionExponent < 0) { qr *= 8.636168555094445E-78d; qi *= 8.636168555094445E-78d; divisionExponent += 256; }
if (divisionExponent < 0) { qr *= 8.636168555094445E-78d; qi *= 8.636168555094445E-78d; divisionExponent += 256; }
if (divisionExponent < 0) { qr *= 8.636168555094445E-78d; qi *= 8.636168555094445E-78d; divisionExponent += 256; }
if (divisionExponent < 0) { qr *= 8.636168555094445E-78d; qi *= 8.636168555094445E-78d; divisionExponent += 256; }
if (divisionExponent < 0) { qr *= 8.636168555094445E-78d; qi *= 8.636168555094445E-78d; divisionExponent += 256; }
if (divisionExponent < 0) { qr *= 8.636168555094445E-78d; qi *= 8.636168555094445E-78d; divisionExponent += 256; }

                if (!divisionNonzero) { qr = sumReal; qi = sumImaginary; }
        b[0]=qr;b[1]=qi;
    }

}

static class Program
{
    static void Main()
    {
        using var context=Context.Create(b=>b.Default());
        using var accelerator=context.GetPreferredDevice(preferCPU: true).CreateAccelerator(context);
        var stream=accelerator.DefaultStream;
        using(var a=stream.Allocate1D<float>(3))
        using(var b=stream.Allocate1D<float>(3))
        using(var info=stream.Allocate1D<int>(2))
        {
            foreach(int phase in new[]{0,1,0})
            {
                float dr=(float)(2+phase),di=(float)(.5-phase*.25);
                a.CopyFromCPU(stream,new[]{dr,di,(float)777});
                b.CopyFromCPU(stream,new[]{(float)777,(float)777,(float)777});
                info.CopyFromCPU(stream,new[]{0,777});
                stream.Launch(new KernelConfig((Index1D)1,(Index1D)1),index=>InlineReciprocalKernels.CF32Probe(index,a.View,b.View,info.View));
                stream.Synchronize();
                var actual=b.GetAsArray1D();double denominator=(double)dr*dr+(double)di*di;
                bool passed=Math.Abs(actual[0]-dr/denominator)<5e-6&&Math.Abs(actual[1]+di/denominator)<5e-6&&actual[2]==777;
                passed &= a.GetAsArray1D().SequenceEqual(new[]{dr,di,(float)777})&&info.GetAsArray1D().SequenceEqual(new[]{0,777});
                Console.WriteLine(passed?"pass":"FAIL");
            }
            b.CopyFromCPU(stream,new[]{(float)777,(float)777,(float)777});info.CopyFromCPU(stream,new[]{1,777});
            stream.Launch(new KernelConfig((Index1D)1,(Index1D)1),index=>InlineReciprocalKernels.CF32Probe(index,a.View,b.View,info.View));stream.Synchronize();
            Console.WriteLine(b.GetAsArray1D().All(x=>x==777)&&info.GetAsArray1D().SequenceEqual(new[]{1,777})?"pass":"FAIL");
        }
        using(var a=stream.Allocate1D<double>(3))
        using(var b=stream.Allocate1D<double>(3))
        using(var info=stream.Allocate1D<int>(2))
        {
            foreach(int phase in new[]{0,1,0})
            {
                double dr=(double)(2+phase),di=(double)(.5-phase*.25);
                a.CopyFromCPU(stream,new[]{dr,di,(double)777});
                b.CopyFromCPU(stream,new[]{(double)777,(double)777,(double)777});
                info.CopyFromCPU(stream,new[]{0,777});
                stream.Launch(new KernelConfig((Index1D)1,(Index1D)1),index=>InlineReciprocalKernels.CF64Probe(index,a.View,b.View,info.View));
                stream.Synchronize();
                var actual=b.GetAsArray1D();double denominator=(double)dr*dr+(double)di*di;
                bool passed=Math.Abs(actual[0]-dr/denominator)<5e-12&&Math.Abs(actual[1]+di/denominator)<5e-12&&actual[2]==777;
                passed &= a.GetAsArray1D().SequenceEqual(new[]{dr,di,(double)777})&&info.GetAsArray1D().SequenceEqual(new[]{0,777});
                Console.WriteLine(passed?"pass":"FAIL");
            }
            b.CopyFromCPU(stream,new[]{(double)777,(double)777,(double)777});info.CopyFromCPU(stream,new[]{1,777});
            stream.Launch(new KernelConfig((Index1D)1,(Index1D)1),index=>InlineReciprocalKernels.CF64Probe(index,a.View,b.View,info.View));stream.Synchronize();
            Console.WriteLine(b.GetAsArray1D().All(x=>x==777)&&info.GetAsArray1D().SequenceEqual(new[]{1,777})?"pass":"FAIL");
        }
    }
}
