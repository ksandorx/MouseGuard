using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using Microsoft.Win32;

namespace MouseGuard
{
    internal sealed class Translation
    {
        internal readonly string Code;
        internal readonly Dictionary<string,string> Text = new Dictionary<string,string>();
        internal Translation(string code) { Code = code; }
        internal string Native { get { return Text["Native"]; } }
        internal string English { get { return Text["English"]; } }
        internal bool Bonus { get { return Code == "pirate" || Code == "emoji"; } }
        internal bool Rtl { get { return Code == "ar" || Code == "fa" || Code == "he" || Code == "ur"; } }
        internal string Search;
        public override string ToString()
        {
            return Native == English ? Native : Native + "   ·   " + English;
        }
    }

    internal static class Words
    {
        private const string Key = @"HKEY_CURRENT_USER\Software\MouseGuard";
        internal static readonly Dictionary<string,Translation> All =
            new Dictionary<string,Translation>(StringComparer.OrdinalIgnoreCase);
        internal static readonly string[] Codes;
        internal static int Choice { get; private set; }
        private static Translation active;
        internal static Translation Current { get { return active; } }
        internal static bool Rtl { get { return active.Rtl; } }
        internal static string Name { get { return Choice == 0 ? Automatic + " · Windows" : active.Native; } }

        static Words()
        {
            using (var stream = typeof(Words).Assembly.GetManifestResourceStream("Languages.gz"))
            using (var zip = new GZipStream(stream, CompressionMode.Decompress))
            using (var reader = new StreamReader(zip, Encoding.UTF8))
            {
                string line;
                Translation current = null;
                while ((line = reader.ReadLine()) != null)
                {
                    if (line.Length == 0 || line.StartsWith("#")) continue;
                    if (line.StartsWith("[") && line.EndsWith("]"))
                    {
                        current = new Translation(line.Substring(1, line.Length-2));
                        All.Add(current.Code, current);
                        continue;
                    }
                    int pos = line.IndexOf('=');
                    if (current == null || pos < 1 || pos == line.Length-1)
                        throw new InvalidDataException("Invalid translation: " + line);
                    current.Text.Add(line.Substring(0, pos), line.Substring(pos + 1));
                }
            }
            List<string> ids = new List<string>(All.Keys);
            foreach (Translation t in All.Values)
            {
                t.Search = Fold(t.Code + " " + t.Native + " " + t.English + " " + t.Text["Russian"]);
                if (All["en"].Text.Count != t.Text.Count) throw new InvalidDataException(t.Code);
                foreach (string key in All["en"].Text.Keys)
                    if (!t.Text.ContainsKey(key)) throw new InvalidDataException(t.Code + "/" + key);
            }
            ids.Sort(delegate(string a, string b) {
                int group = All[a].Bonus.CompareTo(All[b].Bonus);
                return group == 0 ? string.CompareOrdinal(All[a].English, All[b].English) : group;
            });
            ids.Insert(0, "auto");
            Codes = ids.ToArray();
            active = All["en"];
        }
        internal static string Fold(string value)
        {
            var result = new StringBuilder();
            foreach (char c in value.Normalize(NormalizationForm.FormD).ToLowerInvariant())
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) result.Append(c);
            }
            return result.ToString();
        }
        internal static List<Translation> Find(string query)
        {
            string key = Fold(query.Trim());
            List<Translation> matches = new List<Translation>();
            for (int i = 1; i < Codes.Length; i++)
            {
                Translation t = All[Codes[i]];
                if (key == t.Code || key == Fold(t.Native) || key == Fold(t.English))
                    matches.Insert(0, t);
                else if (t.Search.Contains(key)) matches.Add(t);
            }
            return matches;
        }
        internal static string Resolve(string preference, string systemLanguage)
        {
            bool auto = preference == "auto";
            string code = (auto ? systemLanguage : preference) ?? "";
            code = code.Split('-', '_')[0].ToLowerInvariant();
            switch (code)
            {
                case "nb": case "nn": code = "no"; break;
                case "tl": code = "fil"; break;
                case "iw": code = "he"; break;
                case "in": code = "id"; break;
            }
            Translation t;
            return All.TryGetValue(code, out t) && !(auto && t.Bonus) ? t.Code : "en";
        }
        internal static void Load()
        {
            string saved = "auto";
            try { saved = Registry.GetValue(Key, "Language", "auto") as string; }
            catch (Exception) { /* Honor Windows defaults if settings are inaccessible. */ }
            Select(Math.Max(0, Array.IndexOf(Codes, saved)), false);
        }
        internal static void Select(int choice, bool persist)
        {
            if (choice < 0 || choice >= Codes.Length) throw new ArgumentOutOfRangeException("choice");
            if (persist) Registry.SetValue(Key, "Language", Codes[choice], RegistryValueKind.String);
            Choice = choice;
            active = All[Resolve(Codes[choice], CultureInfo.CurrentUICulture.Name)];
        }
        private static string Get(string key) { return active.Text[key]; }

        internal static string Title { get { return Get("Title"); } }
        internal static string Collision { get { return Get("Collision"); } }
        internal static string NoAction { get { return Get("NoAction"); } }
        internal static string Connected { get { return Get("Connected"); } }
        internal static string Disconnected { get { return Get("Disconnected"); } }
        internal static string AutoFreed { get { return Get("AutoFreed"); } }
        internal static string Retry { get { return Get("Retry"); } }
        internal static string Nudged { get { return Get("Nudged"); } }
        internal static string Denied { get { return Get("Denied"); } }
        internal static string ManualFreed { get { return Get("ManualFreed"); } }
        internal static string AlreadyFree { get { return Get("AlreadyFree"); } }
        internal static string Paused { get { return Get("Paused"); } }
        internal static string Waiting { get { return Get("Waiting"); } }
        internal static string Rechecking { get { return Get("Rechecking"); } }
        internal static string Captured { get { return Get("Captured"); } }
        internal static string Basic { get { return Get("Basic"); } }
        internal static string Active { get { return Get("Active"); } }
        internal static string Release { get { return Get("Release"); } }
        internal static string MenuPause { get { return Get("MenuPause"); } }
        internal static string MenuResume { get { return Get("MenuResume"); } }
        internal static string Assist { get { return Get("Assist"); } }
        internal static string Startup { get { return Get("Startup"); } }
        internal static string Exit { get { return Get("Exit"); } }
        internal static string Settings { get { return Get("Settings"); } }
        internal static string Login { get { return Get("Login"); } }
        internal static string Releases { get { return Get("Releases"); } }
        internal static string Moves { get { return Get("Moves"); } }
        internal static string Disconnects { get { return Get("Disconnects"); } }
        internal static string AssistDetails { get { return Get("AssistDetails"); } }
        internal static string Pause { get { return Get("Pause"); } }
        internal static string Resume { get { return Get("Resume"); } }
        internal static string Footer { get { return Get("Footer"); } }
        internal static string Disabled { get { return Get("Disabled"); } }
        internal static string Idle { get { return Get("Idle"); } }
        internal static string Restricted { get { return Get("Restricted"); } }
        internal static string Free { get { return Get("Free"); } }
        internal static string Since { get { return Get("Since"); } }
        internal static string AssistOff { get { return Get("AssistOff"); } }
        internal static string NoSignal { get { return Get("NoSignal"); } }
        internal static string Test { get { return Get("Test"); } }
        internal static string Signal { get { return Get("Signal"); } }
        internal static string Seconds { get { return Get("Seconds"); } }
        internal static string Minutes { get { return Get("Minutes"); } }
        internal static string ManualHelp { get { return Get("ManualHelp"); } }
        internal static string CaptureHelp { get { return Get("CaptureHelp"); } }
        internal static string BasicHelp { get { return Get("BasicHelp"); } }
        internal static string SignalHelp { get { return Get("SignalHelp"); } }
        internal static string Language { get { return Get("Language"); } }
        internal static string Automatic { get { return Get("Automatic"); } }
        internal static string License { get { return Get("License"); } }
    }
}
