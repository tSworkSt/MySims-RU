using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;
using System.Web.Script.Serialization;

static partial class Patch
{
    internal static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
    static readonly JavaScriptSerializer Json = new JavaScriptSerializer { MaxJsonLength = 32 * 1024 * 1024 };
    static readonly Regex Token = new Regex(@"\$[a-zA-Z0-9_]+\$|\[(?:Sim [Nn]ame|town name)\]|%s|<[^>\r\n]+>|\x60|\\+n");
    static readonly Regex Cyrillic = new Regex(@"[\u0410-\u044f\u0401\u0451]");
    static string Norm(string text) { return text.Replace("\r\n", "\n"); }

    static void Check(bool ok, string error)
    {
        if (!ok) throw new InvalidDataException(error);
    }

    static string Signature(string text)
    {
        return String.Join("|", Token.Matches(text).Cast<Match>()
            .Select(m => m.Value).OrderBy(t => t, StringComparer.Ordinal));
    }

    static void Validate(string id, string en, string value)
    {
        Check(value.Length > 0 && value.Trim().Length != 0, "Blank text at " + id);
        Check(!value.Any(ch => (ch < 32 && ch != '\n') || ch == 0xfffd), "Invalid character at " + id);
        XmlConvert.VerifyXmlChars(value);
        Check(Signature(en) == Signature(value) &&
              en.Count(c => c == '$') == value.Count(c => c == '$') &&
              en.Count(c => c == '<') == value.Count(c => c == '<') &&
              en.Count(c => c == '>') == value.Count(c => c == '>'),
              "Check placeholders / formatting at " + id + "  " + Signature(en));
    }

    sealed class Row
    {
        public uint Key;
        public string Value;
    }

    // MySims v1 is little endian. Kingdom v3 uses big endian throughout.
    // Key bytes come from the target table, never from a translated string.
    static uint Swap(uint n)
    {
        return (n >> 24) | ((n >> 8) & 0xff00u) | ((n << 8) & 0xff0000u) | (n << 24);
    }

    static List<Row> Decode(byte[] data, bool kingdom)
    {
        using (var input = new BinaryReader(new MemoryStream(data)))
        {
            Func<uint> word = () => kingdom ? Swap(input.ReadUInt32()) : input.ReadUInt32();
            Check(word() == (kingdom ? 3u : 1u), "Unexpected STR version");
            uint count = word();
            Check(count > 0 && count <= data.Length / 9, "Invalid STR count");
            var list = new List<Row>();
            var seen = new HashSet<uint>();
            for (int i = 0; i < count; ++i)
            {
                uint key = word(), size = word();
                Check(seen.Add(key) && size < data.Length - input.BaseStream.Position, "Bad STR record " + i);
                string text = Utf8.GetString(input.ReadBytes((int)size));
                Check(input.ReadByte() == 0 && !text.Contains('\0'), "Invalid STR terminator");
                list.Add(new Row { Key = key, Value = text });
            }
            Check(input.BaseStream.Position == data.Length, "Trailing STR data");
            return list;
        }
    }

    static byte[] Encode(List<Row> rows, bool kingdom)
    {
        using (var stream = new MemoryStream())
        using (var output = new BinaryWriter(stream))
        {
            Action<uint> word = n => output.Write(kingdom ? Swap(n) : n);
            word(kingdom ? 3u : 1u);
            word((uint)rows.Count);
            foreach (var row in rows)
            {
                byte[] text = Utf8.GetBytes(row.Value);
                word(row.Key);
                word((uint)text.Length);
                output.Write(text);
                output.Write((byte)0);
            }
            return stream.ToArray();
        }
    }

    static XElement[] ReadXml(byte[] bytes, List<Row> rows)
    {
        using (var input = XmlReader.Create(new MemoryStream(bytes),
            new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null }))
        {
            var doc = XDocument.Load(input, LoadOptions.PreserveWhitespace);
            var items = doc.Element("LanguageStrings").Element("ENG_US").Elements("String").ToArray();
            Check(items.Length == rows.Count, "XML and STR size mismatch");
            for (int i = 0; i < rows.Count; ++i)
                Check(items[i].Element("text").Value == Norm(rows[i].Value), "XML/STR mismatch at " + i);
            return items;
        }
    }

    static byte[] WriteXml(byte[] original, List<Row> rows)
    {
        // Keep the original BOM, declaration, ENG_US tag and all shipping metadata.
        int index = 0;
        string xml = Regex.Replace(Utf8.GetString(original), @"<text />|<text>[\s\S]*?</text>", m => {
            string v = Norm(rows[index++].Value);
            if (v == "") return "<text />";
            return "<text>" + v.Replace("&", "&amp;").Replace("<", "&lt;")
                .Replace(">", "&gt;").Replace("\n", "\r\n") + "</text>";
        });
        Check(index == rows.Count, "Unexpected XML layout");
        return Utf8.GetBytes(xml);
    }

    static Dictionary<string, string> ReadLocale(string group)
    {
        Check(Regex.IsMatch(group, @"^[a-z0-9-]+$"), "Invalid locale group");
        string path = Path.Combine(Home, "locales", "ru-RU", Game, group + ".json");
        string raw = File.ReadAllText(path, Utf8);
        var values = Json.Deserialize<Dictionary<string, string>>(raw);
        // The serializer alone silently accepts repeated keys. Count string pairs as well.
        const string quoted = @"""(?:[^""\\\x00-\x1f]|\\(?:[""\\/bfnrt]|u[0-9a-fA-F]{4}))*""";
        string pair = quoted + @"\s*:\s*" + quoted;
        var matches = Regex.Matches(raw, @"\G\s*(?:\{|,)\s*(" + pair + @")");
        Check(matches.Count == values.Count && matches.Count != 0 && raw.TrimStart().StartsWith("{")
              && raw.Substring(matches[matches.Count-1].Index + matches[matches.Count-1].Length).Trim() == "}",
              "Expected JSON strings and unique keys in " + path);
        return values;
    }

    static Dictionary<uint, string> Legacy(string source)
    {
        string[] candidates = source == null
            ? new [] { Root, Path.GetFullPath(Path.Combine(Root, "..", "MySims")) }
            : new [] { Path.GetFullPath(source) };
        if (source != "-")
        foreach (var folder in candidates)
        foreach (string name in new [] { "data", "SimsRevData" })
        {
            string dir = Path.Combine(folder, name, "GameData", "Text", "pc");
            string en = Path.Combine(dir, "mspc_eng_us.str");
            string ru = Path.Combine(dir, "mspc_rus_ru.str");
            if (!File.Exists(en) || !File.Exists(ru)) continue;
            var english = Decode(Known(en, "4d3ee47c9dec6832e18dbbbc76a1f0659f1d06883657257b6020f9081550a84d"), false);
            var russian = Decode(Known(ru, "f332cb887b078a39b542af44f975c2be46a9823287b868f75899a9b3b453e9b9"), false);
            Check(english.Select(r => r.Key).SequenceEqual(russian.Select(r => r.Key)), "Legacy key mismatch");
            Console.WriteLine("Russian source  " + dir);
            LegacyEnglish = english.ToDictionary(r => r.Key, r => r.Value);
            return russian.ToDictionary(r => r.Key, r => r.Value);
        }
        Check(source == "-" || (source == null && Kingdom),
              "Missing MySims legacy files. Pass the original MySims or Steam MySims folder as source.");
        Console.WriteLine("No legacy source selected or found. Only community translations will be applied.");
        return new Dictionary<uint,string>();
    }

    static Dictionary<uint,string> LegacyEnglish;
    static readonly List<object> Editor = new List<object>();

    static void Translate(byte[] bin, byte[] xml, string source)
    {
        var rows = Decode(bin, Kingdom);
        var items = ReadXml(xml, rows);
        var legacy = Legacy(source);
        var catalog = File.ReadAllLines(Path.Combine(Home, "catalog", Game + ".tsv"), Utf8).Skip(1).ToArray();
        Check(catalog.Length == rows.Count, "Catalog size mismatch");
        var groups = new Dictionary<string, Dictionary<string,string>>();
        int inherited = 0, custom = 0, locked = 0, cyrillic = 0;
        for (int i = 0; i < rows.Count; ++i)
        {
            var fields = catalog[i].Split('\t');
            string id = items[i].Element("id").Value, en = Norm(rows[i].Value);
            Check(fields.Length == 5 && fields[0] == id, "Catalog ID mismatch at " + id);
            string group = fields[1];
            if (group == "-") { ++locked; continue; }
            Check(Signature(en) == fields[4], "Catalog token mismatch at " + id);
            if (!groups.ContainsKey(group)) groups.Add(group, ReadLocale(group));
            string ru;
            Check(groups[group].TryGetValue(id, out ru), "Missing locale ID " + id);
            groups[group].Remove(id);
            string fallback = "";
            if (fields[3] != "-" && legacy.Count > 0)
            {
                uint key = Convert.ToUInt32(fields[3], 16);
                Check(LegacyEnglish[key] == en, "Legacy English changed at " + id);
                fallback = legacy[key];
                Validate(id, en, fallback);
            }
            if (ru.Length > 0) { Validate(id, en, ru); ++custom; }
            else if (fallback.Length > 0) ++inherited;
            Editor.Add(new { id = id, group = group, en = en, @base = fallback, ru = ru,
                origin = fallback == "" ? "english" : "legacy", version = fields[2] });
            string translated = ru != "" ? ru : fallback;
            if (translated != "")
            {
                rows[i].Value = Kingdom ? translated.Replace("\n", "\r\n") : translated;
                if (Cyrillic.IsMatch(translated)) ++cyrillic;
            }
        }
        foreach (var pair in groups) if (pair.Value.Count > 0)
            throw new InvalidDataException("Unknown ID in " + pair.Key + ": " + pair.Value.Keys.First());
        var encoded = Encode(rows, Kingdom);
        var result = Decode(encoded, Kingdom);
        Check(rows.Select(r => r.Key).SequenceEqual(result.Select(r => r.Key))
           && rows.Select(r => r.Value).SequenceEqual(result.Select(r => r.Value)), "STR roundtrip failed");
        var localized = WriteXml(xml, rows);
        var parsed = ReadXml(localized, result);
        Check(items.Select(x => x.Element("id").Value).SequenceEqual(parsed.Select(x => x.Element("id").Value)),
              "XML IDs changed");
        Files[0].After = encoded;
        Files[1].After = localized;
        Console.WriteLine("Rows {0}   Legacy {1}   Community {2}   English {3}   Protected {4}",
              rows.Count, inherited, custom, rows.Count - inherited - custom - locked, locked);
        Console.WriteLine("Rows containing Russian letters  {0} / {1}", cyrillic, rows.Count);
    }
}
