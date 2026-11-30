using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TMPro;
using UnityEngine;

[BepInPlugin(PluginGuid, PluginName, PluginVersion)]
public class RussianLocalization : BaseUnityPlugin
{
    public const string PluginGuid = "ru.localization.rounds";
    public const string PluginName = "ROUNDS Russian";
    public const string PluginVersion = "0.2.3";

    internal static readonly Dictionary<string, string> Dict = new Dictionary<string, string>();
    internal static readonly HashSet<string> Missing = new HashSet<string>();
    internal static ManualLogSource Log;

    // Папка с DLL, ru.txt и bundle (у каждого пользователя своя, зависит от менеджера модов).
    internal static string Dir;
    // Папка BepInEx\config\RussianLocalization: сюда пишутся missing.txt и читается ru_user.txt.
    internal static string UserDir;

    // Настройки подгонки карточек (раздел [Cards] в ru.localization.rounds.cfg).
    internal static float StatFontScale = 0.75f;
    internal static int DescMaxLines = 3;
    internal static bool DebugCards;

    private static bool collectMissing;
    private static bool dirty;
    private static string missingPath;
    private float nextScan;

    // "Название: значение", например "Move SPD: 1,12".
    private static readonly Regex StatRx =
        new Regex(@"^([^:\r\n<>]{1,32}):\s*(.+)$", RegexOptions.Compiled | RegexOptions.Singleline);

    private void Awake()
    {
        Log = Logger;

        Dir = Path.GetDirectoryName(Info.Location);
        UserDir = Path.Combine(Paths.ConfigPath, "RussianLocalization");
        Directory.CreateDirectory(UserDir);
        missingPath = Path.Combine(UserDir, "missing.txt");

        collectMissing = Config.Bind(
            "General", "CollectMissing", false,
            "true = записывать непереведённые строки в BepInEx\\config\\RussianLocalization\\missing.txt (для переводчиков).").Value;

        StatFontScale = Config.Bind(
            "Cards", "StatFontScale", 0.75f,
            "Во сколько раз уменьшить строки характеристик на карточках (1 = не менять). Если строки всё ещё налезают, поставьте меньше, например 0.65.").Value;
        DescMaxLines = Config.Bind(
            "Cards", "DescMaxLines", 3,
            "Максимум строк в описании карты. Если описание длиннее, шрифт уменьшается, пока оно не влезет.").Value;
        DebugCards = Config.Bind(
            "Cards", "DebugCards", false,
            "true = писать в лог размеры надписей на карточках (для поиска причин налезания).").Value;

        LoadDictionary(Path.Combine(Dir, "ru.txt"), true);
        LoadDictionary(Path.Combine(UserDir, "ru_user.txt"), false); // свои правки поверх основного перевода

        if (collectMissing) LoadPreviousMissing();

        new Harmony(PluginGuid).PatchAll();
        Log.LogInfo($"{PluginName} {PluginVersion}: загружено переводов: {Dict.Count}");
    }

    // Ищет первый знак '=', который стоит не внутри тега <...>.
    // Иначе ключи вида "<COLOR=#FF0000>RED</COLOR>" режутся в неверном месте.
    private static int FindSeparator(string line)
    {
        bool inTag = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (inTag)
            {
                if (c == '>') inTag = false;
                continue;
            }
            if (c == '\\' && i + 1 < line.Length && line[i + 1] == '=')
            {
                i++; // \= внутри ключа - обычный знак равенства
                continue;
            }
            if (c == '<' && i + 1 < line.Length && (char.IsLetter(line[i + 1]) || line[i + 1] == '/'))
            {
                inTag = true;
                continue;
            }
            if (c == '=') return i;
        }
        return -1;
    }

    private static void LoadDictionary(string path, bool required)
    {
        if (!File.Exists(path))
        {
            if (required) Log.LogError("Файл переводов не найден: " + path);
            return;
        }

        foreach (string raw in File.ReadAllLines(path))
        {
            string line = raw.TrimEnd('\r');
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (line.TrimStart().StartsWith("#")) continue;

            int eq = FindSeparator(line);
            if (eq <= 0) continue;

            // \n в файле означает перенос строки.
            string key = line.Substring(0, eq).Replace("\\n", "\n").Replace("\\=", "=");
            string val = line.Substring(eq + 1).Replace("\\n", "\n").Replace("\\=", "=");
            Dict[key] = val;
        }
    }

    private static string Normalize(string s)
    {
        return s.IndexOf('\r') >= 0 ? s.Replace("\r\n", "\n").Replace("\r", "\n") : s;
    }

    private static bool TryTranslateLine(string line, out string ru)
    {
        if (Dict.TryGetValue(line, out ru)) return true;

        string trimmed = line.TrimEnd();
        if (trimmed.Length != line.Length && Dict.TryGetValue(trimmed, out ru)) return true;

        // "Move SPD: 1,12" -> "Скор. движ.: 1,12" (в словаре ключ "Move SPD:").
        Match m = StatRx.Match(line);
        if (m.Success && Dict.TryGetValue(m.Groups[1].Value + ":", out string label))
        {
            ru = label + " " + m.Groups[2].Value;
            return true;
        }

        ru = null;
        return false;
    }

    internal static bool TryTranslate(string s, out string ru)
    {
        if (Dict.TryGetValue(s, out ru)) return true;

        string norm = Normalize(s);
        if (norm != s && Dict.TryGetValue(norm, out ru)) return true;

        if (norm.IndexOf('\n') >= 0)
        {
            // Многострочный текст: переводим каждую строку отдельно.
            string[] parts = norm.Split('\n');
            bool any = false;
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length == 0) continue;
                if (TryTranslateLine(parts[i], out string t))
                {
                    parts[i] = t;
                    any = true;
                }
                else
                {
                    AddMissing(parts[i]);
                }
            }

            if (any)
            {
                ru = string.Join("\n", parts);
                return true;
            }

            ru = null;
            return false;
        }

        if (TryTranslateLine(norm, out ru)) return true;

        AddMissing(norm);
        ru = null;
        return false;
    }

    internal static void AddMissing(string s)
    {
        if (!collectMissing) return;
        if (string.IsNullOrWhiteSpace(s) || s.Length >= 300) return;
        if (FontFix.HasCyrillic(s)) return;

        bool hasLetter = false;
        foreach (char c in s)
        {
            if (char.IsLetter(c)) { hasLetter = true; break; }
        }
        if (!hasLetter) return;

        // Пинг игроков и названия карт (Phys_Hang_M) переводить не нужно.
        if (s.IndexOf("ms</color>", StringComparison.Ordinal) >= 0) return;
        if (s.IndexOf(' ') < 0 && s.IndexOf('_') >= 0) return;

        if (Missing.Add(s)) dirty = true;
    }

    private static void LoadPreviousMissing()
    {
        if (!File.Exists(missingPath)) return;

        foreach (string raw in File.ReadAllLines(missingPath))
        {
            string key = raw.TrimEnd('\r').Replace("\\n", "\n");
            if (key.Length == 0 || Dict.ContainsKey(key)) continue;
            Missing.Add(key);
        }
    }

    private static void SaveMissing()
    {
        // Переносы пишем как \n, чтобы строку можно было сразу вставить в ru.txt.
        var lines = new List<string>();
        foreach (string s in Missing)
        {
            if (Dict.ContainsKey(s)) continue;
            lines.Add(Normalize(s).Replace("\n", "\\n"));
        }
        File.WriteAllLines(missingPath, lines.ToArray());
    }

    private void Update()
    {
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 0.5f;

        CardFix.BeginPass();

        // Надписи, которые заданы в сцене заранее, сеттер text не вызывают, поэтому проверяем их тут.
        foreach (TMP_Text t in FindObjectsOfType<TMP_Text>())
        {
            string s = t.text;
            if (string.IsNullOrEmpty(s)) continue;

            // Уже русский текст: следим, чтобы у его шрифта были кириллические символы.
            if (FontFix.HasCyrillic(s))
            {
                FontFix.EnsureFallback(t);
                CardFix.Process(t);
                continue;
            }

            if (TryTranslate(s, out string ru))
            {
                t.text = ru;
                if (FontFix.HasCyrillic(ru)) FontFix.Apply(t);
            }
        }

        if (dirty)
        {
            dirty = false;
            try { SaveMissing(); }
            catch (Exception e) { Log.LogWarning("Не удалось записать missing.txt: " + e.Message); }
        }
    }
}
