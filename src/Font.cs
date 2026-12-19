using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

// Kingdom's English PC slot requests "Montara Gothic" by family name.
// Give the game's own Cyrillic-capable Trebuchet EA Bold a local alias.
// No system font installation, game executable changes or bundled font data.
static class RuFont
{
    static string Digest(byte[] data)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(data)).Replace("-", "").ToLowerInvariant();
    }

    static int Read16(byte[] b, int p) { return b[p] * 256 + b[p + 1]; }
    static int Read32(byte[] b, int p) { return (Read16(b, p) << 16) | Read16(b, p + 2); }

    static void Write16(byte[] b, int p, int value)
    {
        b[p] = (byte)(value >> 8);
        b[p + 1] = (byte)(value & 255);
    }

    static void Write32(byte[] b, int p, uint value)
    {
        Write16(b, p, (int)(value >> 16));
        Write16(b, p + 2, (int)(value & 65535));
    }

    static int Table(byte[] b, string tag)
    {
        for (int p = 12; p < 12 + Read16(b, 4) * 16; p += 16)
            if (Encoding.ASCII.GetString(b, p, 4) == tag) return p;
        throw new InvalidDataException("Missing TrueType table " + tag);
    }

    static uint Sum(byte[] b, int start, int length)
    {
        uint result = 0;
        for (int i = start; i < start + length; i += 4)
            result = unchecked(result + (uint)Read32(b, i));
        return result;
    }

    public static byte[] Build(byte[] trebuchet, byte[] montara)
    {
        // Only use the known pair. This also fixes the name table format,
        // encoding IDs and available space for the in-place rewrite.
        if (Digest(trebuchet) != "f6ad6f1e12e2d2a7c1e28b0ea3cb93a653482840b2b6340fb8682f3eb4c75f26" ||
            Digest(montara) != "70968bd5373fa717b1ec7f29813eead6254331c0474b1278c9eeba94f0e17182")
            throw new InvalidDataException("Unrecognized Kingdom fonts. Use the original Steam files.");

        byte[] b = (byte[])trebuchet.Clone();
        int table = Table(b, "name");
        int start = Read32(b, table + 8), length = Read32(b, table + 12);
        int pool = start + Read16(b, start + 4), used = 0;
        var offsets = new Dictionary<string, int>();
        Array.Clear(b, pool, start + length - pool);

        // Preserve the original copyright, designer information, description,
        // version, language entries, style names and all glyph data.
        for (int i = 0; i < Read16(b, start + 2); ++i)
        {
            int record = start + 6 + 12 * i;
            string alias = null;
            switch (Read16(b, record + 6))
            {
                case 1: case 16: alias = "Montara Gothic"; break;
                case 3: alias = "Trebuchet EA Bold for Kingdom RU"; break;
                case 4: case 18: alias = "Montara Gothic Bold"; break;
                case 6: alias = "MontaraGothic-Bold"; break;
            }
            byte[] value;
            if (alias == null)
            {
                value = new byte[Read16(b, record + 8)];
                Array.Copy(trebuchet, pool + Read16(b, record + 10), value, 0, value.Length);
            }
            else
            {
                var encoding = Read16(b, record) == 3 ? Encoding.BigEndianUnicode : Encoding.ASCII;
                value = encoding.GetBytes(alias);
            }
            int offset;
            string key = Convert.ToBase64String(value);
            if (!offsets.TryGetValue(key, out offset))
            {
                if (pool + used + value.Length > start + length)
                    throw new InvalidDataException("TrueType name table overflow.");
                offsets.Add(key, offset = used);
                Array.Copy(value, 0, b, pool + used, value.Length);
                used += value.Length;
            }
            Write16(b, record + 8, value.Length);
            Write16(b, record + 10, offset);
        }

        // All tables in the supported source are padded to four-byte boundaries.
        int adjustment = Read32(b, Table(b, "head") + 8) + 8;
        Write32(b, adjustment, 0);
        Write32(b, table + 4, Sum(b, start, length));
        Write32(b, adjustment, unchecked(0xB1B0AFBAu - Sum(b, 0, b.Length)));
        return b;
    }
}
