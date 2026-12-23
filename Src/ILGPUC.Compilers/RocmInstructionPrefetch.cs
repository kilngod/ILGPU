// ---------------------------------------------------------------------------------------
//                                        ILGPU
//                           Copyright (c) 2026 ILGPU Project
//                                    www.ilgpu.net
//
// File: RocmInstructionPrefetch.cs
//
// This file is part of ILGPU and is distributed under the University of Illinois Open
// Source License. See LICENSE.txt for details.
// ---------------------------------------------------------------------------------------

using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;

namespace ILGPUC.Compilers;

/// <summary>Resolves named hints only in compiler-produced gfx1201 ELF images.</summary>
internal static class RocmInstructionPrefetch
{
    private sealed record Section(int Offset, int Size, int Link, ulong Address,
        uint Type, ulong Flags);
    private sealed record Symbol(string Name, int Section, ulong Address,
        ulong Size, int Type);

    internal static string Resolve(byte[] code)
    {
        void Require(bool valid, string message)
        {
            if (!valid) throw new InvalidDataException("Named prefetch: " + message);
        }
        ReadOnlySpan<byte> At(int position, int size)
        {
            Require(position >= 0 && size >= 0 && position <= code.Length - size,
                "ELF range is outside the image.");
            return code.AsSpan(position, size);
        }
        ushort U16(int p) => BinaryPrimitives.ReadUInt16LittleEndian(At(p, 2));
        uint U32(int p) => BinaryPrimitives.ReadUInt32LittleEndian(At(p, 4));
        ulong U64(int p) => BinaryPrimitives.ReadUInt64LittleEndian(At(p, 8));
        Require(code.Length >= 64 && U32(0) == 0x464c457f &&
            code[4] == 2 && code[5] == 1 && U16(18) == 224 &&
            (U32(48) & 255) == 0x4e, "Requires little-endian gfx1201 AMDGPU ELF64.");
        int start = checked((int)U64(40)), count = U16(60);
        Require(U16(58) == 64 && count > 0, "Unsupported section table.");
        var sections = new List<Section>();
        for (int index = 0; index < count; ++index)
        {
            int p = checked(start + index * 64);
            sections.Add(new(checked((int)U64(p + 24)), checked((int)U64(p + 32)),
                checked((int)U32(p + 40)), U64(p + 16), U32(p + 4), U64(p + 8)));
        }
        var symbols = new List<Symbol>();
        foreach (var section in sections.Where(s => s.Type == 2))
        {
            Require(section.Link > 0 && section.Link < sections.Count &&
                section.Size % 24 == 0, "Unsupported symbol table.");
            var strings = sections[section.Link];
            for (int offset = 0; offset < section.Size; offset += 24)
            {
                int p = checked(section.Offset + offset);
                int name = checked((int)U32(p));
                Require(name >= 0 && name < strings.Size, "Invalid symbol name.");
                var text = At(checked(strings.Offset + name), strings.Size - name);
                int end = text.IndexOf((byte)0);
                Require(end >= 0, "Unterminated symbol name.");
                symbols.Add(new(Encoding.UTF8.GetString(text[..end]), U16(p + 6),
                    U64(p + 8), U64(p + 16), At(p + 4, 1)[0] & 15));
            }
        }
        var sites = symbols.Where(s => s.Name.StartsWith(
            "__ilgpu_pf_site_", StringComparison.Ordinal)).ToArray();
        var targets = symbols.Where(s => s.Name.StartsWith(
            "__ilgpu_pf_target_", StringComparison.Ordinal)).ToArray();
        Require(sites.Length > 0 && targets.Length > 0, "Missing sites or targets.");
        Require(symbols.Where(s => s.Name.StartsWith("__ilgpu_pf_",
            StringComparison.Ordinal)).GroupBy(s => s.Name).All(g => g.Count() == 1),
            "Duplicate marker symbols.");
        var report = new List<string>();
        foreach (var site in sites)
        {
            var match = Regex.Match(site.Name,
                @"^__ilgpu_pf_site_(\d+)_(\d+)_(m?\d+)_(f|b)_(\d+)$");
            Require(match.Success, "Malformed site symbol.");
            int lines = int.Parse(match.Groups[2].Value);
            string rawOffset = match.Groups[3].Value;
            int extra = rawOffset.StartsWith('m')
                ? -int.Parse(rawOffset[1..]) : int.Parse(rawOffset);
            Require(int.Parse(match.Groups[1].Value) is >= 0 and <= 1023 &&
                int.Parse(match.Groups[5].Value) is >= 0 and <= 1023 &&
                lines is >= 1 and <= 32 && extra is >= -128 and <= 127,
                "Site domain is invalid.");
            var candidates = targets.Where(t => t.Name ==
                "__ilgpu_pf_target_" + match.Groups[1].Value).ToArray();
            Require(candidates.Length == 1, "Missing or ambiguous target.");
            var target = candidates[0];
            Require(site.Section > 0 && site.Section < sections.Count &&
                site.Section == target.Section, "Cross-section target.");
            var section = sections[site.Section];
            Require(section.Type == 1 && (section.Flags & 4) != 0,
                "Markers are not in executable code.");
            var functions = symbols.Where(s => s.Type == 2 &&
                s.Section == site.Section && s.Size > 0 &&
                s.Address <= site.Address && site.Address - s.Address < s.Size &&
                s.Address <= target.Address && target.Address - s.Address < s.Size)
                .ToArray();
            Require(functions.Length == 1, "Markers must share one function.");
            var function = functions[0];
            Require(function.Address >= section.Address &&
                function.Address - section.Address <= (ulong)section.Size &&
                function.Size <= (ulong)section.Size -
                    (function.Address - section.Address),
                "Function is outside its executable section.");
            Require(U16(54) == 56 && U16(56) > 0,
                "Executable load-segment alignment is unknown.");
            bool alignedSegment = false;
            for (int index = 0; index < U16(56); ++index)
            {
                int p = checked((int)U64(32) + index * 56);
                if (U32(p) != 1 || (U32(p + 4) & 1) == 0) continue;
                ulong address = U64(p + 16), size = U64(p + 32);
                alignedSegment |= U64(p + 48) >= 128 &&
                    function.Address >= address &&
                    function.Address - address <= size &&
                    function.Size <= size - (function.Address - address) &&
                    address % 128 == U64(p + 8) % 128;
            }
            Require(alignedSegment, "Function lacks an aligned executable load segment.");
            long pc = checked((long)site.Address + 8);
            long endAddress = checked((long)(function.Address + function.Size));
            long aligned = checked((long)target.Address) & ~127L;
            long regionStart = aligned + extra * 128L;
            long regionEnd = regionStart + lines * 128L;
            if (match.Groups[4].Value == "b")
            {
                regionEnd = aligned + 128 + extra * 128L;
                regionStart = regionEnd - lines * 128L;
            }
            // Conservative C# subset: complete future lines only. No partial
            // trailing line or negative-PC hint is silently admitted.
            regionStart = Math.Max(regionStart, (pc & ~127L) + 128);
            regionEnd = Math.Min(regionEnd, endAddress & ~127L);
            int usable = checked((int)((regionEnd - regionStart) / 128));
            long displacement = regionStart - pc;
            int position = checked(section.Offset +
                (int)(site.Address - section.Address));
            uint first = U32(position), second = U32(position + 4);
            Require((first & ~0x7c0u) == 0xf404a000u &&
                ((first >> 6) & 31) == lines - 1 && second == 0xf8000000u,
                "Expected unpatched placeholder instruction.");
            if (usable <= 0)
            {
                BinaryPrimitives.WriteUInt32LittleEndian(
                    code.AsSpan(position), 0xbf800000);
                BinaryPrimitives.WriteUInt32LittleEndian(
                    code.AsSpan(position + 4), 0xbf800000);
                report.Add(site.Name + ":nop");
                continue;
            }
            Require(usable <= lines && displacement >= 0 && displacement < (1 << 23),
                "Prefetch displacement or line count is not representable.");
            BinaryPrimitives.WriteUInt32LittleEndian(code.AsSpan(position),
                (first & ~0x7c0u) | ((uint)(usable - 1) << 6));
            BinaryPrimitives.WriteUInt32LittleEndian(code.AsSpan(position + 4),
                0xf8000000u | (uint)displacement);
            report.Add($"{site.Name}:pc={pc}:target={regionStart}:lines={usable}");
        }
        return string.Join(Environment.NewLine, report);
    }
}
