using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEngine;

internal static class FontFix
{
    private static AssetBundle bundle;
    private static TMP_FontAsset ruFont;
    private static bool failed;

    // Загружает шрифт с кириллицей из файла russianlocalization рядом с DLL.
    internal static TMP_FontAsset Get()
    {
        if (ruFont != null || failed) return ruFont;

        try
        {
            string path = Path.Combine(RussianLocalization.Dir, "russianlocalization");
            if (!File.Exists(path))
            {
                failed = true;
                RussianLocalization.Log.LogError("Не найден файл шрифта: " + path);
                return null;
            }

            bundle = AssetBundle.LoadFromFile(path);
            if (bundle == null)
            {
                failed = true;
                RussianLocalization.Log.LogError("Файл шрифта не загрузился (не та версия Unity/TextMeshPro?)");
                return null;
            }

            TMP_FontAsset[] fonts = bundle.LoadAllAssets<TMP_FontAsset>();
            if (fonts.Length == 0)
            {
                failed = true;
                RussianLocalization.Log.LogError("В файле шрифта нет TMP_FontAsset");
                return null;
            }

            ruFont = fonts[0];
            ruFont.hideFlags = HideFlags.DontUnloadUnusedAsset;
            RussianLocalization.Log.LogInfo("Русский шрифт загружен: " + ruFont.name);
        }
        catch (Exception e)
        {
            failed = true;
            RussianLocalization.Log.LogError("Ошибка шрифта: " + e);
        }

        return ruFont;
    }

    internal static bool HasCyrillic(string s)
    {
        foreach (char c in s)
        {
            if (c >= '\u0400' && c <= '\u04FF') return true;
        }
        return false;
    }

    internal static void Apply(TMP_Text text)
    {
        TMP_FontAsset f = Get();
        if (f == null || text == null || text.font == f) return;

        text.font = f;
        text.fontSharedMaterial = f.material;
    }

    // Добавляет русский шрифт как запасной к шрифту текста: так кириллица рисуется
    // даже там, где игра или другой мод сменили шрифт и вместо букв были квадраты.
    internal static void EnsureFallback(TMP_Text text)
    {
        if (text == null) return;
        TMP_FontAsset ru = Get();
        TMP_FontAsset f = text.font;
        if (ru == null || f == null || f == ru) return;

        if (f.fallbackFontAssetTable == null)
            f.fallbackFontAssetTable = new List<TMP_FontAsset>();

        if (!f.fallbackFontAssetTable.Contains(ru))
        {
            f.fallbackFontAssetTable.Add(ru);
            text.ForceMeshUpdate();
        }
    }
}
