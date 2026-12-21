using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using UnityEngine;

namespace RobotDockingStation
{
    /// <summary>RDS-only locale preference. Never changes the game's locale.</summary>
    internal static class RdsLocalization
    {
        internal const string Auto = "auto";
        internal const string English = "en";
        internal const string Portuguese = "pt-BR";
        internal const string ChineseSimplified = "zh-CN";
        internal const string Korean = "ko";
        internal const string Russian = "ru";

        internal static string GameLocale => Localization.GetLocale()?.Code;
        internal static string EffectiveLanguage => Resolve(GlobalOptions.Current.Language, GameLocale);
        internal static bool IsPortuguese => EffectiveLanguage == Portuguese;

        private static readonly Regex LocalePattern = new Regex(@"^[a-zA-Z]{2,3}(?:[-_][a-zA-Z0-9]{2,8}){0,3}$");
        private static readonly Regex FormatField = new Regex(@"\{[0-9]+(?:,-?[0-9]+)?(?::[^{}]+)?\}");
        private static readonly Regex Markup = new Regex(@"<[^<>]+>");
        private static string LocaleCode(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            string code = value.Trim();
            if (!LocalePattern.IsMatch(code)) return null;
            var parts = code.Replace('_', '-').Split('-');
            parts[0] = parts[0].ToLowerInvariant();
            for (int i = 1; i < parts.Length; i++)
                parts[i] = parts[i].Length == 2 ? parts[i].ToUpperInvariant() :
                    parts[i].Length == 4 ? char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1).ToLowerInvariant() :
                    parts[i].ToLowerInvariant();
            return string.Join("-", parts);
        }

        private static readonly Lazy<Dictionary<string, string>> En =
            new Lazy<Dictionary<string, string>>(() => LoadCatalog(English));
        private static readonly Dictionary<string, Lazy<Dictionary<string, string>>> BuiltIn =
            new Dictionary<string, Lazy<Dictionary<string, string>>>(StringComparer.Ordinal)
            {
                { English, En },
                { Portuguese, new Lazy<Dictionary<string, string>>(() => LoadCatalog(Portuguese)) },
                { ChineseSimplified, new Lazy<Dictionary<string, string>>(() => LoadCatalog(ChineseSimplified)) },
                { Korean, new Lazy<Dictionary<string, string>>(() => LoadCatalog(Korean)) },
                { Russian, new Lazy<Dictionary<string, string>>(() => LoadCatalog(Russian)) }
            };
        private static readonly Lazy<Dictionary<string, Dictionary<string, string>>> External =
            new Lazy<Dictionary<string, Dictionary<string, string>>>(LoadExternal);
        internal static string UserDirectory => Path.Combine(UnityEngine.Application.persistentDataPath, "RDS", "Translations");

        private static bool Available(string code) => code != null &&
            (BuiltIn.ContainsKey(code) || External.Value.ContainsKey(code));

        // Exact community locale first, then language family, then original aliases.
        internal static string NormalizePreference(string value)
        {
            string code = LocaleCode(value);
            if (code == null) return Auto;
            if (Available(code)) return code;
            string parent = code.Split('-')[0];
            if (Available(parent)) return parent;
            if (parent == "pt") return Portuguese;
            // Common simplified-Chinese locale aliases; do not substitute
            // simplified for explicitly traditional Chinese without a catalog.
            if (code == "zh" || code == "zh-SG" || code == "zh-Hans" || code == "zh-Hans-CN" || code == "zh-Hans-SG")
                return ChineseSimplified;
            return Auto;
        }
        internal static string Resolve(string preference, string gameLocale)
        {
            string choice = NormalizePreference(preference);
            if (choice != Auto) return choice;
            string game = NormalizePreference(gameLocale);
            return game != Auto ? game : English;
        }

        internal static string NextPreference(string current)
        {
            var choices = new List<string> { Auto, English, Portuguese, ChineseSimplified, Korean, Russian };
            choices.AddRange(External.Value.Keys.Where(k => !BuiltIn.ContainsKey(k))
                .OrderBy(k => k, StringComparer.Ordinal));
            int index = choices.IndexOf(current);
            return choices[(index + 1) % choices.Count];
        }
        internal static string PreferenceName(string current) =>
            current == English ? "English" : current == Portuguese ? "Português (Brasil)" :
            current == ChineseSimplified ? "简体中文 (zh-CN)" :
            current == Korean ? "한국어 (ko)" :
            current == Russian ? "Русский (ru)" :
            current == Auto ? "Auto / Automático" : current;

        internal static string Text(string english, string portuguese) => IsPortuguese ? portuguese : english;

        private static Dictionary<string, string> LoadCatalog(string locale)
        {
            try
            {
                using (var stream = typeof(RdsLocalization).Assembly.GetManifestResourceStream("RDS.Translations." + locale + ".json"))
                {
                    if (stream == null) throw new InvalidOperationException("Embedded catalog not found");
                    using (var reader = new StreamReader(stream))
                        return JsonConvert.DeserializeObject<Dictionary<string, string>>(reader.ReadToEnd())
                            ?? new Dictionary<string, string>();
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[RobotDockingStation] Localization catalog fallback locale=" + locale + ": " + ex.Message);
                return new Dictionary<string, string>();
            }
        }

        // Reject mismatched arguments and rich-text tags before they reach the UI.
        // Current catalog uses ordinary .NET numeric format fields, no custom syntax.
        private static bool SameFields(string original, string translation)
        {
            var a = FormatField.Matches(original).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value).OrderBy(s => s, StringComparer.Ordinal);
            var b = FormatField.Matches(translation).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value).OrderBy(s => s, StringComparer.Ordinal);
            return a.SequenceEqual(b);
        }

        private static bool SameFormat(string original, string translation)
        {
            if (!SameFields(original, translation)) return false;
            if (!Markup.Matches(original).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value)
                .SequenceEqual(Markup.Matches(translation).Cast<System.Text.RegularExpressions.Match>().Select(m => m.Value))) return false;
            try
            {
                // Parse with the actual .NET formatter; rejects stray braces and bad indexes.
                string.Format(System.Globalization.CultureInfo.InvariantCulture, translation, new object[32]);
                return true;
            }
            catch (FormatException) { return false; }
        }

        private static Dictionary<string, string> ReadExternal(string path)
        {
            if (new FileInfo(path).Length > 4 * 1024 * 1024)
                throw new InvalidDataException("Catalog exceeds 4 MiB");
            // Strictly require a flat string-to-string object; no duplicate keys.
            var data = new Dictionary<string, string>(StringComparer.Ordinal);
            using (var stream = new StreamReader(path, new UTF8Encoding(false, true)))
            using (var reader = new JsonTextReader(stream))
            {
                reader.DateParseHandling = DateParseHandling.None;
                if (!reader.Read() || reader.TokenType != JsonToken.StartObject)
                    throw new InvalidDataException("Expected JSON object");
                while (reader.Read() && reader.TokenType != JsonToken.EndObject)
                {
                    if (reader.TokenType != JsonToken.PropertyName)
                        throw new InvalidDataException("Expected translation key");
                    string key = (string)reader.Value;
                    if (!reader.Read() || reader.TokenType != JsonToken.String)
                        throw new InvalidDataException("Expected string for " + key);
                    data.Add(key, (string)reader.Value);
                }
                if (reader.TokenType != JsonToken.EndObject || reader.Read())
                    throw new InvalidDataException("Unexpected end or trailing data");
            }
            return data;
        }

        private static Dictionary<string, Dictionary<string, string>> LoadExternal()
        {
            var result = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
            try
            {
                Directory.CreateDirectory(UserDirectory);
                foreach (string path in Directory.GetFiles(UserDirectory, "*.json").OrderBy(p => p, StringComparer.Ordinal))
                {
                    string code = LocaleCode(Path.GetFileNameWithoutExtension(path));
                    if (code == null || result.ContainsKey(code))
                    {
                        Debug.LogWarning("[RobotDockingStation] RDSLocalization ignoring invalid or duplicate locale file: " + Path.GetFileName(path));
                        continue;
                    }
                    try
                    {
                        var valid = new Dictionary<string, string>();
                        int skipped = 0;
                        foreach (var pair in ReadExternal(path))
                        {
                            if (En.Value.TryGetValue(pair.Key, out var reference) &&
                                !string.IsNullOrWhiteSpace(pair.Value) && SameFormat(reference, pair.Value))
                                valid.Add(pair.Key, pair.Value);
                            else skipped++;
                        }
                        if (valid.Count > 0) result.Add(code, valid);
                        Debug.Log("[RobotDockingStation] RDSLocalization external locale=" + code +
                            " accepted=" + valid.Count + " ignored=" + skipped);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[RobotDockingStation] RDSLocalization invalid catalog " + Path.GetFileName(path) + ": " + ex.Message);
                    }
                }
                Debug.Log("[RobotDockingStation] RDSLocalization translations directory=" + UserDirectory);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[RobotDockingStation] RDSLocalization external folder unavailable: " + ex.Message);
            }
            return result;
        }

        internal static void Initialize() { var catalogs = External.Value; }
        internal static bool HasExternal(string locale, string key) =>
            External.Value.TryGetValue(locale, out var catalog) && catalog.ContainsKey(key);

        // ONI can have no explicit locale object in default English. During
        // boot that is indistinguishable from a locale not loaded yet; defer
        // this inference until the existing per-save component has spawned.
        // A nonempty but unsupported locale is never treated as native English.
        internal static string NativeLocale(string gameLocale, bool saveActive)
        {
            if (string.IsNullOrWhiteSpace(gameLocale))
                return saveActive ? English : Auto;
            return NormalizePreference(gameLocale);
        }

        // A manual preference that disagrees with the game must use RDS catalogs.
        internal static bool NativeLanguageMatches
        {
            get
            {
                string raw = GameLocale;
                string native = NativeLocale(raw, GlobalBatteryPolicy.Current != null);
                return native != Auto && native == Resolve(GlobalOptions.Current.Language, raw);
            }
        }

        // Exact native equivalents verified against localization contexts.
        // Read the live LocString field, never a copied game translation.
        private static readonly Dictionary<string, string> NativeLabels =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "fleet.rename.cancel", "STRINGS.UI.FRONTEND.SAVESCREEN.CANCELNAME" },
                { "fleet.rename.confirm", "STRINGS.UI.FRONTEND.SAVESCREEN.CONFIRMNAME" },
                { "fleet.batch.back", "STRINGS.UI.TOOLS.GENERIC.BACK" },
                { "fleet.batch.clear", "STRINGS.INPUT_BINDINGS.ROOT.CLEAR" },
                { "fleet.cartridge.remove", "STRINGS.UI.UISIDESCREENS.BASICRECEPTACLE.REMOVE" },
                { "fleet.profile.select", "STRINGS.UI.UISIDESCREENS.BASICRECEPTACLE.DEPOSIT" },
                { "fleet.profile.repair", "STRINGS.DUPLICANTS.CHORES.REPAIR.NAME" },
                { "fleet.telemetry.none", "STRINGS.UI.UISIDESCREENS.EQUIPPABLE_SIDE_SCREEN.NONE_EQUIPPED" },
                { "skill.attribute.slot", "STRINGS.DUPLICANTS.ATTRIBUTES.BIONICBOOSTERSLOTS.NAME" },
                { "skill.attribute.carry", "STRINGS.DUPLICANTS.ATTRIBUTES.CARRYAMOUNT.NAME" }
            };
        // Diagnostic only, once per context/outcome; never spam UI refreshes.
        private static readonly HashSet<string> NativeReports = new HashSet<string>(StringComparer.Ordinal);
        private static string NativeResult(string context, string value)
        {
            if (GlobalOptions.Current.VerboseDiagnostics)
            {
                string report = "native=" + (value == null ? "fallback" : "resolved") + " context=" + context;
                lock (NativeReports)
                    if (NativeReports.Add(report))
                        Debug.Log("[RobotDockingStation] RDSLocalization " + report);
            }
            return value;
        }
        private static string NativePlainText(string context)
        {
            try
            {
                // Reflect only a known native string field, not game state. Missing
                // fields in older builds are harmless and leave the catalog fallback.
                var parts = context.Split('.');
                var type = typeof(STRINGS.UI).Assembly.GetType(parts[0] + "." + parts[1]);
                for (int i = 2; i < parts.Length - 1 && type != null; i++)
                    type = type.GetNestedType(parts[i], BindingFlags.Public | BindingFlags.NonPublic);
                var field = type?.GetField(parts[parts.Length - 1],
                    BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                string value = field?.GetValue(null)?.ToString();
                if (string.IsNullOrWhiteSpace(value) || value == context) return NativeResult(context, null);
                value = STRINGS.UI.StripLinkFormatting(value).Trim();
                // Native labels are plain names, not markup or format templates.
                return NativeResult(context, string.IsNullOrWhiteSpace(value) || value.IndexOfAny(new[] { '{', '}', '<', '>', '\r', '\n' }) >= 0
                    ? null : value);
            }
            catch (Exception) { return NativeResult(context, null); }
        }

        // A complete localized phrase remains available if any native name is
        // unavailable. An existing community override of that phrase wins.
        internal static string WithNativeNames(string key, string fallbackEnglish,
            string template, params string[] contexts)
        {
            string fallback = Get(key, fallbackEnglish);
            if (HasExternal(EffectiveLanguage, key) || !NativeLanguageMatches) return fallback;
            var names = contexts.Select(NativePlainText).ToArray();
            if (names.Any(string.IsNullOrEmpty)) return fallback;
            try { return string.Format(template, names.Cast<object>().ToArray()); }
            catch (FormatException) { return fallback; }
        }

        // Display culture only: never modify game culture, input parsing or logs.
        internal static CultureInfo NumberCulture()
        {
            string locale = EffectiveLanguage;
            try { return CultureInfo.GetCultureInfo(locale == English ? "en-US" : locale); }
            catch (CultureNotFoundException) { return CultureInfo.GetCultureInfo("en-US"); }
        }

        // Native UI templates are supplied by known live LocStrings. Keep the
        // game's own markup when it matches the RDS locale; only the argument
        // signature must match the independently authored catalog fallback.
        internal static string NativeFormat(string key, string fallbackEnglish,
            string context, string nativeText, params object[] args)
        {
            string fallback = Get(key, fallbackEnglish);
            var culture = NumberCulture();
            if (!HasExternal(EffectiveLanguage, key) && NativeLanguageMatches)
            {
                if (!string.IsNullOrWhiteSpace(nativeText) && nativeText != context &&
                    SameFields(fallbackEnglish, nativeText))
                {
                    try { return NativeResult(context, string.Format(culture, nativeText, args)); }
                    catch (FormatException) { }
                }
                NativeResult(context, null);
            }
            return string.Format(culture, fallback, args);
        }

        internal static string Get(string key, string fallbackEnglish)
        {
            string locale = EffectiveLanguage;
            if (External.Value.TryGetValue(locale, out var custom) && custom.TryGetValue(key, out var translated))
                return translated;
            if (NativeLabels.TryGetValue(key, out var context) && NativeLanguageMatches)
            {
                string native = NativePlainText(context);
                if (!string.IsNullOrEmpty(native)) return native;
            }
            if (locale != English && BuiltIn.TryGetValue(locale, out var builtIn) &&
                builtIn.Value.TryGetValue(key, out var builtInText) && !string.IsNullOrEmpty(builtInText))
                return builtInText;
            if (locale != English && External.Value.TryGetValue(English, out var englishCustom) &&
                englishCustom.TryGetValue(key, out var customEnglish))
                return customEnglish;
            return En.Value.TryGetValue(key, out var english) && !string.IsNullOrEmpty(english) ? english : fallbackEnglish;
        }

        private static string lastReport;
        internal static void Report()
        {
            string raw = GameLocale;
            bool saveActive = GlobalBatteryPolicy.Current != null;
            string native = NativeLocale(raw, saveActive);
            string effective = Resolve(GlobalOptions.Current.Language, raw);
            string report = "game=" + (string.IsNullOrWhiteSpace(raw) ? "(no locale)" : raw) +
                " preference=" + GlobalOptions.Current.Language + " effective=" + effective +
                " phase=" + (saveActive ? "save-active" : "startup") +
                " nativeLocale=" + (native == Auto ? "(unavailable)" : native) +
                " nativeMatch=" + (native != Auto && native == effective ? "yes" : "no");
            if (report == lastReport) return;
            lastReport = report;
            Debug.Log("[RobotDockingStation] RDSLocalization " + report);
        }
    }
}
