// Copyright (c) 2026 ILGPU Project
// Licensed under the University of Illinois Open Source License.
using System;
using System.Text;

namespace ILGPUC.Backends;

/// <summary>Embeds binary data without consuming the assembly's user-string heap.</summary>
static class KernelBinaryEmbedding
{
    public static string Emit(ReadOnlySpan<byte> binary)
    {
        var source = new StringBuilder("private static readonly byte[] KernelBinary = new byte[]\n{\n");
        for (int offset = 0; offset < binary.Length; offset += 32)
        {
            source.Append("    ");
            int end = Math.Min(offset + 32, binary.Length);
            for (int i = offset; i < end; i++)
                source.Append("0x").Append(binary[i].ToString("X2", System.Globalization.CultureInfo.InvariantCulture)).Append(',');
            source.AppendLine();
        }
        return source.Append("};").ToString();
    }
}
