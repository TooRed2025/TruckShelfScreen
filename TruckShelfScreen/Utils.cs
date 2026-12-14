using TMPro;
using UnityEngine;

namespace TruckShelfScreen
{
    internal static class Utils
    {
        //模组字体
        public static TMP_FontAsset gameFont;

        internal static void InitGameFont()
        {
            if (gameFont != null) return;

            string want = Main.FontName.Value.Trim();
            TMP_FontAsset picked = null;

            if (want.Length > 0)
            {
                foreach (var f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
                {
                    if (f == null) continue;

                    if (f.name == want) { picked = f; break; }
                    if (picked == null && f.name.StartsWith(want)) picked = f;
                }
            }

            if (picked == null)
            {
                var fallbacks = TMP_Settings.fallbackFontAssets;
                if (fallbacks != null)
                    foreach (var f in fallbacks)
                        if (f != null) { picked = f; break; }

                if (want.Length > 0)
                    Main.Log.LogWarning($"[Font] \"{want}\" not found, falling back to: {(picked != null ? picked.name : "null")}");
            }

            if (picked == null) picked = TMP_Settings.defaultFontAsset;

            gameFont = picked;
            Main.Log.LogInfo($"[Font] Selected {picked.name} | Atlas={(picked.atlasTextures != null ? picked.atlasTextures.Length : 0)} | Chars={picked.characterTable.Count}");
        }

        //配置改了字体名：清掉缓存，下次重新查找
        internal static void ResetFont()
        {
            gameFont = null;
        }
    }
}