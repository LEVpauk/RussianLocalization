using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using TMPro;
using UnityEngine;

// Карточки: русский текст длиннее английского, а шрифт выше, поэтому
//  1) строки характеристик налезают друг на друга;
//  2) длинное описание карты заходит на характеристики.
// Исправление:
//  1) все надписи строки характеристик (компонент CardInfoStat: название и число)
//     уменьшаются в StatFontScale раз и не переносятся на вторую строку;
//  2) описание, занявшее больше DescMaxLines строк, уменьшается, пока не влезет.
// Настройки лежат в ru.localization.rounds.cfg, раздел [Cards].
internal static class CardFix
{
    private enum Kind { None, Stat, CardText }

    private class State
    {
        public Kind Kind;
        public float OrigSize;
        public bool OrigAuto;
        public bool StatDone;
        public string Text;
        public int Seen;
    }

    private static readonly Dictionary<int, State> states = new Dictionary<int, State>();
    private static Type statType;
    private static bool typeSearched;
    private static bool errorLogged;
    private static int debugLogged;
    private static int pass;

    // Вызывается из Update перед обходом всех надписей: чистит записи про уничтоженные надписи.
    internal static void BeginPass()
    {
        pass++;
        if (states.Count < 4000) return;

        var dead = new List<int>();
        foreach (KeyValuePair<int, State> kv in states)
        {
            if (kv.Value.Seen < pass - 1) dead.Add(kv.Key);
        }
        foreach (int id in dead) states.Remove(id);
    }

    internal static void Process(TMP_Text t)
    {
        try
        {
            ProcessInner(t);
        }
        catch (Exception e)
        {
            if (errorLogged) return;
            errorLogged = true;
            RussianLocalization.Log.LogWarning("CardFix: " + e);
        }
    }

    private static void FindStatType()
    {
        typeSearched = true;
        var candidates = new List<string>();

        foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
        {
            Type[] types;
            try { types = asm.GetTypes(); }
            catch (ReflectionTypeLoadException e) { types = e.Types; }
            catch (Exception) { continue; }

            if (types == null) continue;
            foreach (Type ty in types)
            {
                if (ty == null) continue;
                if (ty.Name == "CardInfoStat")
                {
                    if (statType == null) statType = ty;
                }
                else if (ty.Name.IndexOf("CardInfo", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    candidates.Add(ty.Name);
                }
            }
        }

        if (statType != null)
        {
            RussianLocalization.Log.LogInfo("CardFix: найден компонент " + statType.FullName);
        }
        else
        {
            RussianLocalization.Log.LogWarning("CardFix: компонент CardInfoStat не найден, подгонка карточек отключена. "
                + "Похожие типы: " + string.Join(", ", candidates.ToArray()));
        }
    }

    private static Kind Classify(TMP_Text t)
    {
        // Надпись внутри строки характеристики (название или число).
        if (t.GetComponentInParent(statType) != null) return Kind.Stat;

        // Надпись рядом со строками характеристик (описание, название карты).
        Transform p = t.transform.parent;
        for (int i = 0; i < 3 && p != null; i++, p = p.parent)
        {
            if (p.GetComponentInChildren(statType, true) != null) return Kind.CardText;
        }

        return Kind.None;
    }

    private static State GetState(TMP_Text t)
    {
        int id = t.GetInstanceID();
        State s;
        if (states.TryGetValue(id, out s)) return s;

        s = new State();
        s.Kind = Classify(t);
        s.OrigSize = t.fontSize;
        s.OrigAuto = t.enableAutoSizing;
        s.Seen = pass;
        states[id] = s;
        return s;
    }

    private static void ProcessInner(TMP_Text t)
    {
        if (t == null || !t.isActiveAndEnabled) return;

        if (!typeSearched) FindStatType();
        if (statType == null) return;

        State st = GetState(t);
        st.Seen = pass;
        if (st.Kind == Kind.None) return;

        if (st.Kind == Kind.Stat)
        {
            if (st.StatDone) return;

            Component row = t.GetComponentInParent(statType);
            if (row == null)
            {
                st.StatDone = true;
                return;
            }

            // Уменьшаем сразу всю строку: и название, и число, чтобы они остались одного размера.
            foreach (TMP_Text x in row.GetComponentsInChildren<TMP_Text>(true))
            {
                ShrinkStat(x);
            }
            ShrinkStat(t);
            return;
        }

        FitDescription(t, st);
    }

    private static void ShrinkStat(TMP_Text x)
    {
        State s = GetState(x);
        s.Seen = pass;
        s.Kind = Kind.Stat;
        if (s.StatDone) return;
        s.StatDone = true;

        if (RussianLocalization.DebugCards) Diag("stat", x);

        float scale = Mathf.Clamp(RussianLocalization.StatFontScale, 0.3f, 1.5f);
        x.enableAutoSizing = false;
        x.enableWordWrapping = false;
        x.fontSize = s.OrigSize * scale;
    }

    private static int LineCount(TMP_Text t)
    {
        return t.textInfo != null ? t.textInfo.lineCount : 1;
    }

    private static void FitDescription(TMP_Text t, State st)
    {
        string text = t.text;
        if (text == st.Text) return;

        if (string.IsNullOrEmpty(text) || text.Length < 25)
        {
            st.Text = text;
            return;
        }

        // Размер поля ещё не посчитан: попробуем в следующий проход.
        if (t.rectTransform.rect.width < 1f) return;

        st.Text = text;
        int maxLines = Mathf.Max(1, RussianLocalization.DescMaxLines);

        // Карточки переиспользуют, текст мог смениться: сначала возвращаем исходные настройки.
        t.enableAutoSizing = st.OrigAuto;
        if (!st.OrigAuto) t.fontSize = st.OrigSize;
        t.ForceMeshUpdate();

        int lines = LineCount(t);
        if (RussianLocalization.DebugCards) Diag("desc lines=" + lines, t);
        if (lines <= maxLines) return;

        float size = t.fontSize;
        float floor = st.OrigSize * 0.55f;
        t.enableAutoSizing = false;

        for (int i = 0; i < 8 && lines > maxLines && size > floor; i++)
        {
            size *= 0.93f;
            t.fontSize = size;
            t.ForceMeshUpdate();
            lines = LineCount(t);
        }
    }

    // Для отладки (DebugCards = true): пишет в лог, где лежит надпись и какого она размера.
    private static void Diag(string what, TMP_Text t)
    {
        if (debugLogged >= 8) return;
        debugLogged++;

        var sb = new StringBuilder();
        Transform p = t.transform;
        while (p != null)
        {
            sb.Insert(0, p.name + "/");
            p = p.parent;
        }

        sb.Append(" [").Append(what).Append("] size=").Append(t.fontSize)
          .Append(" auto=").Append(t.enableAutoSizing)
          .Append(" wrap=").Append(t.enableWordWrapping)
          .Append(" rect=").Append(t.rectTransform.rect.size)
          .Append(" text=").Append(t.text);
        RussianLocalization.Log.LogInfo("CardFix debug: " + sb);
    }
}
