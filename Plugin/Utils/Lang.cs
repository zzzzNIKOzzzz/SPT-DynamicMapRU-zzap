using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using Comfort.Common;
using EFT.Settings;

namespace DynamicMaps.Utils
{
    public enum ELanguage
    {
        Auto,
        Korean,
        Russian,
        English
    }

    // zzap: Korean / Russian / English switch. Auto follows the game's language setting
    // (Windows display language until the game settings are loaded).
    // Map texts (map names, layer names, labels, marker names) come from Lang/ko.json and
    // Lang/ru.json, keyed by the English text, so map packs stay English and translations
    // live in one place per language.
    public static class Lang
    {
        public static event Action OnChanged;

        public static bool IsKorean { get; private set; }
        public static bool IsRussian { get; private set; }

        private static ELanguage _language = ELanguage.Auto;
        private static Dictionary<string, string> _mapTextKo = new Dictionary<string, string>();
        private static Dictionary<string, string> _mapTextRu = new Dictionary<string, string>();

        public static void Init(ELanguage language)
        {
            Set(language);
            LoadMapTexts();
            var current = IsKorean ? "Korean" : IsRussian ? "Russian" : "English";
            Plugin.Log.LogInfo($"Language {language} -> {current}, {_mapTextKo.Count} ko / {_mapTextRu.Count} ru map texts");
        }

        public static void Set(ELanguage language)
        {
            _language = language;
            Refresh();
        }

        // Re-reads the game language for Auto. Returns true when the active language changed.
        public static bool Refresh()
        {
            ELanguage current;
            if (_language == ELanguage.Auto)
            {
                current = DetectGameLanguage();
            }
            else
            {
                current = _language;
            }

            var newIsKorean = current == ELanguage.Korean;
            var newIsRussian = current == ELanguage.Russian;

            if (newIsKorean == IsKorean && newIsRussian == IsRussian)
            {
                return false;
            }

            IsKorean = newIsKorean;
            IsRussian = newIsRussian;
            var name = IsKorean ? "Korean" : IsRussian ? "Russian" : "English";
            Plugin.Log.LogInfo($"Language now {name}");
            OnChanged?.Invoke();
            return true;
        }

        // English, Korean, Russian — returns the right one for the active language.
        public static string T(string english, string korean, string russian)
        {
            if (IsKorean) return korean;
            if (IsRussian) return russian;
            return english;
        }

        // Backwards-compatible overload for callers that don't provide a Russian string yet;
        // in Russian mode falls back to English.
        public static string T(string english, string korean)
        {
            return T(english, korean, english);
        }

        // Translates a text that came from a map pack, falls back to the English text.
        public static string Map(string english)
        {
            if (string.IsNullOrEmpty(english))
            {
                return english;
            }

            if (IsKorean)
            {
                return _mapTextKo.TryGetValue(english, out var korean) ? korean : english;
            }

            if (IsRussian)
            {
                return _mapTextRu.TryGetValue(english, out var russian) ? russian : english;
            }

            return english;
        }

        // Primary language IDs (LANGID & 0x3FF)
        private const int LangKorean = 0x12;
        private const int LangRussian = 0x19;

        [DllImport("kernel32.dll")]
        private static extern ushort GetUserDefaultUILanguage();

        [DllImport("kernel32.dll")]
        private static extern ushort GetUserDefaultLangID();

        // Singleton<SettingsManager>.Instance.Game.Settings.Language.Value is "kr" / "kr-en" for Korean,
        // "ru" for Russian, "en" for English; null before the game has loaded its settings.
        private static ELanguage DetectGameLanguage()
        {
            try
            {
                var code = Singleton<SettingsManager>.Instance?.Game?.Settings?.Language?.Value;
                if (!string.IsNullOrEmpty(code))
                {
                    if (code.StartsWith("kr", StringComparison.OrdinalIgnoreCase))
                    {
                        return ELanguage.Korean;
                    }
                    if (code.StartsWith("ru", StringComparison.OrdinalIgnoreCase))
                    {
                        return ELanguage.Russian;
                    }
                    if (code.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                    {
                        return ELanguage.English;
                    }
                    // Unknown game language -> English fallback.
                    return ELanguage.English;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Reading the game language failed: {e.Message}");
            }

            return DetectWindowsLanguage();
        }

        private static ELanguage DetectWindowsLanguage()
        {
            // The .NET culture can be overridden or invariant, so ask Windows directly.
            try
            {
                var ui = GetUserDefaultUILanguage() & 0x3FF;
                var lang = GetUserDefaultLangID() & 0x3FF;
                if (ui == LangKorean || lang == LangKorean)
                {
                    return ELanguage.Korean;
                }
                if (ui == LangRussian || lang == LangRussian)
                {
                    return ELanguage.Russian;
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Reading the Windows language failed: {e.Message}");
            }

            try
            {
                var ui = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                var cur = CultureInfo.CurrentCulture.TwoLetterISOLanguageName;
                if (ui == "ko" || cur == "ko")
                {
                    return ELanguage.Korean;
                }
                if (ui == "ru" || cur == "ru")
                {
                    return ELanguage.Russian;
                }
            }
            catch
            {
                // ignore
            }

            return ELanguage.English;
        }

        private static void LoadMapTexts()
        {
            _mapTextKo = LoadMapTextFile("Lang/ko.json");
            _mapTextRu = LoadMapTextFile("Lang/ru.json");
        }

        private static Dictionary<string, string> LoadMapTextFile(string relativePath)
        {
            var path = Path.Combine(Plugin.Path, relativePath);
            if (!File.Exists(path))
            {
                return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            }

            try
            {
                var table = Json.Read<Dictionary<string, string>>(File.ReadAllText(path));
                if (table != null)
                {
                    return new Dictionary<string, string>(table, StringComparer.OrdinalIgnoreCase);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Loading map translations failed from {path}: {e.Message}");
            }

            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }
    }
}