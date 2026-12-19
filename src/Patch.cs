using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;

static partial class Patch
{
    static string Home, Root, Game, Backup, Local;
    static bool Kingdom;
    const string Table = "data/GameData/TextEAGLE/pc/eng_us";
    const string Fonts = "data/GameData/fonts/";
    static readonly List<Target> Files = new List<Target>();

    static string Hash(byte[] bytes)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant();
    }

    static byte[] Known(string path, string expected)
    {
        byte[] bytes = File.ReadAllBytes(path);
        Check(Hash(bytes) == expected, "Unrecognized file. Check for updates or other mods: " + path);
        return bytes;
    }

    sealed class Target
    {
        public string Relative, Live, Original, Stock;
        public byte[] Before, Clean, After;

        public Target(string name, string expected)
        {
            Relative = name;
            Live = Path.Combine(Root, name);
            Stock = expected;
            Original = Path.Combine(Backup, Path.GetFileName(name));
            Before = File.ReadAllBytes(Live);
            var current = Hash(Before);
            if (File.Exists(Original)) Clean = Known(Original, Stock);
            else
            {
                Check(current == Stock, "Missing original or modified file. Nothing overwritten: " + Live);
                Clean = Before;
            }
            if (current != Stock)
            {
                // A receipt contains only the digest of a previously built mod file.
                string receipt = Receipt(current);
                Check(File.Exists(receipt) && File.ReadAllText(receipt) == current,
                    "Unknown changes. Preserve other mods or check the Steam version: " + Live);
            }
        }

        string Receipt(string digest)
        {
            return Path.Combine(Backup, Path.GetFileName(Relative) + "." + digest + ".installed");
        }

        public void SaveBackup()
        {
            if (!File.Exists(Original)) Write(Original, Clean);
            Known(Original, Stock);
            string hash = Hash(After);
            Write(Receipt(hash), Utf8.GetBytes(hash));
        }
    }

    // Write beside the destination, then replace in a single filesystem operation.
    static void Write(string file, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        string temp = Path.Combine(Path.GetDirectoryName(file), ".msru-" + Guid.NewGuid().ToString("N"));
        try
        {
            File.WriteAllBytes(temp, bytes);
            if (File.Exists(file)) File.Replace(temp, file, null);
            else File.Move(temp, file);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    static void Commit(bool restore)
    {
        if (restore)
            foreach (Target f in Files) f.After = f.Clean;
        else
            foreach (Target f in Files) f.SaveBackup();

        var changed = new Stack<Target>();
        try
        {
            foreach (Target f in Files)
            {
                Known(f.Live, Hash(f.Before));
                if (f.Before.SequenceEqual(f.After)) continue;
                Write(f.Live, f.After);
                changed.Push(f);
                Known(f.Live, Hash(f.After));
                Console.WriteLine("Updated  " + f.Relative);
            }
        }
        catch
        {
            foreach (var f in changed)
            {
                try { Known(f.Live, Hash(f.After)); Write(f.Live, f.Before); }
                catch (Exception ex) { Console.Error.WriteLine("Recovery required for " + f.Live + "  " + ex.Message); }
            }
            throw;
        }
        Console.WriteLine(restore ? "Original game files verified." : "Installed. Start the game in English.");
        if (Directory.Exists(Backup)) Console.WriteLine("Backup  " + Backup);
    }

    static void Identify(string root)
    {
        Root = Path.GetFullPath(root);
        bool original = File.Exists(Path.Combine(Root, "MySims.exe"));
        Kingdom = File.Exists(Path.Combine(Root, "MySimsKingdom.exe"));
        Check(original != Kingdom, "Place the mod folder beside MySims.exe or MySimsKingdom.exe, or pass the Steam game folder.");
        Game = Kingdom ? "kingdom" : "mysims";
        Backup = Path.Combine(Root, "MySims-RU.backup");
        Local = Path.Combine(Home, "_local", Game);
        Console.WriteLine("Game  " + Root);
        Files.Add(new Target(Table + ".str", Kingdom
            ? "7759ee0db3771798ac0454e7b0d1835085525dd984e6996b015fd20a94d68253"
            : "a6b142d2ef13a7758e06924c45224f5c65d457fb18196c875bf6d94e88645198"));
        Files.Add(new Target(Table + ".xml", Kingdom
            ? "7afcd5f4aa87e0c55a53940eda45310d5b76218bcb01bf8ce46ef7cbaba91cea"
            : "95f7efd48a6917b5c1401df5a3fe8db5b608624963528f378050883c7422cdad"));
        if (Kingdom)
            Files.Add(new Target(Fonts + "Montara-BoldGothic.ttf",
                "70968bd5373fa717b1ec7f29813eead6254331c0474b1278c9eeba94f0e17182"));
    }

    static int Run(string[] args)
    {
        Check(args.Length >= 1 && args.Length <= 3,
            "Usage: Run.cmd <check|build|install|restore|editor> [Steam game folder] [MySims source folder]");
        string action = args[0].ToLowerInvariant();
        Home = Path.GetFullPath(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".."));
        Identify(args.Length > 1 ? args[1] : Path.Combine(Home, ".."));
        if (action == "restore") { Commit(true); return 0; }
        Check(new [] { "install", "build", "check", "editor" }.Contains(action), "Unknown action");
        Translate(Files[0].Clean, Files[1].Clean, args.Length > 2 ? args[2] : null);
        if (Kingdom)
            Files[2].After = RuFont.Build(File.ReadAllBytes(Path.Combine(Root, Fonts + "TrebuchetEAbold.ttf")), Files[2].Clean);

        if (action == "install") Commit(false);
        if (action == "build")
        {
            foreach (var f in Files)
            {
                string dir = Path.Combine(Local, "drop-in");
                Write(Path.Combine(dir, f.Relative), f.After);
                string backups = Path.Combine(dir, "MySims-RU.backup");
                Write(Path.Combine(backups, Path.GetFileName(f.Original)), f.Clean);
                string digest = Hash(f.After);
                Write(Path.Combine(backups, Path.GetFileName(f.Relative) + "." + digest + ".installed"), Utf8.GetBytes(digest));
            }
            Console.WriteLine("Private build  " + Path.Combine(Local, "drop-in"));
        }
        if (action == "editor")
        {
            var template = File.ReadAllText(Path.Combine(Home, "src", "editor.html"), Utf8);
            string encoded = Convert.ToBase64String(Utf8.GetBytes(Json.Serialize(Editor)));
            string html = template.Replace("__GAME__", Kingdom ? "MySims Kingdom" : "MySims").Replace("__DATA__", encoded);
            string output = Path.Combine(Local, "Translate.html");
            Write(output, Utf8.GetBytes(html));
            Console.WriteLine("Open the offline editor  " + output);
            if (Environment.GetEnvironmentVariable("MSRU_OPEN_EDITOR") == "1")
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(output) { UseShellExecute = true });
        }
        return 0;
    }

    public static int Main(string[] args)
    {
        try { return Run(args); }
        catch (Exception ex) { Console.Error.WriteLine("ERROR  " + ex.Message); return 1; }
    }
}
