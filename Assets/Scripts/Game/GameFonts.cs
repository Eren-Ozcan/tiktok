using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MaviKirmizi
{
    /// <summary>
    /// Nicknames can hold any script, so text uses the fonts of the streamer's Windows
    /// and rasterises glyphs on demand. Nothing is stored in the project.
    /// </summary>
    public static class GameFonts
    {
        private static readonly string[] FallbackFamilies = { "Segoe UI Symbol", "Segoe UI Emoji", "Malgun Gothic", "Microsoft YaHei", "Yu Gothic", "Leelawadee UI", "Nirmala UI" };

        private static TMP_FontAsset _font;
        private static Material _outlined;

        public static TMP_FontAsset Font { get { Ensure(); return _font; } }
        public static Material Outlined { get { Ensure(); return _outlined; } }

        private static void Ensure()
        {
            if (_font != null && _outlined != null) return;
            _font = TMP_FontAsset.CreateFontAsset("Segoe UI", "Bold", 72);
            if (_font == null)
            {
                Debug.LogWarning("Segoe UI Bold not found; using the TextMesh Pro default font.");
                _font = Object.Instantiate(TMP_Settings.defaultFontAsset);
            }
            _font.fallbackFontAssetTable = new List<TMP_FontAsset>();
            foreach (string family in FallbackFamilies)
            {
                TMP_FontAsset f = TMP_FontAsset.CreateFontAsset(family, "Regular", 72);
                if (f != null) _font.fallbackFontAssetTable.Add(f);
            }

            _outlined = new Material(_font.material) { name = "Outlined text" };
            _outlined.EnableKeyword("OUTLINE_ON");
            _outlined.SetFloat("_OutlineWidth", 0.25f);
            _outlined.SetFloat("_FaceDilate", 0.2f);
            _outlined.SetColor("_OutlineColor", new Color(0f, 0f, 0f, 0.85f));
        }
    }
}
