using HarmonyLib;
using TMPro;

[HarmonyPatch(typeof(TMP_Text), "text", MethodType.Setter)]
internal static class TextPatch
{
    private static void Prefix(TMP_Text __instance, ref string value)
    {
        if (string.IsNullOrEmpty(value) || FontFix.HasCyrillic(value)) return;

        if (RussianLocalization.TryTranslate(value, out string ru))
        {
            value = ru;
            if (FontFix.HasCyrillic(ru)) FontFix.Apply(__instance);
        }
    }
}
