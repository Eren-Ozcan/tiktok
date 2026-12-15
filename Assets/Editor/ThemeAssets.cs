using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MaviKirmizi.EditorTools
{
    /// <summary>First version of each theme. An existing theme asset is never overwritten: edit it in the Inspector.
    /// Only its empty picture fields are filled, from Assets/Art/(theme)/(Bottom or Top)(kind).png.</summary>
    internal static class ThemeAssets
    {
        private const string Folder = "Assets/Settings/Themes/";

        public static void AddMissing(GameConfig config)
        {
            Directory.CreateDirectory(Folder);
            var themes = new List<Theme>(config.themes.Where(t => t != null));
            // The first one is the default.
            Add(themes, "BlueRed", "Mavi - Kırmızı",
                Side("Mavi", 0x2f7df6, "mavi blue", "Asker", "Okçu", "Şövalye", "Dev"),
                Side("Kırmızı", 0xea4040, "kırmızı red", "Asker", "Okçu", "Şövalye", "Dev"));
            Add(themes, "OttomanSeljuk", "Osmanlı - Selçuklu",
                Side("Selçuklu", 0x12b9c4, "selçuklu", "Gulam", "Okçu", "Atlı", "Çift Başlı Kartal"),
                Side("Osmanlı", 0xd62828, "osmanlı", "Yeniçeri", "Tüfekçi", "Sipahi", "Şahi Topu"));
            // Colours are the same as in Tools/ArtRender/more_themes.py.
            Add(themes, "Teams", "Sarı-Lacivert - Sarı-Kırmızı",
                Side("Sarı-Lacivert", 0x223a9e, "lacivert", "Taraftar", "Megafoncu", "Davulcu", "Dev Bayrakçı"),
                Side("Sarı-Kırmızı", 0xe5282d, "kırmızı", "Taraftar", "Megafoncu", "Davulcu", "Dev Bayrakçı"));
            Add(themes, "Island", "Ünlüler - Gönüllüler",
                Side("Ünlüler", 0xff7414, "ünlüler", "Meşaleli", "Mızrakçı", "Sal", "Goril"),
                Side("Gönüllüler", 0x6a2fc4, "gönüllüler", "Meşaleli", "Mızrakçı", "Sal", "Goril"));
            Add(themes, "Phone", "iPhone'cular - Androidciler",
                Side("iPhone'cular", 0x5a35e0, "ayfon iphone", "Şarj Kablosu", "Kulaklık", "Powerbank", "Tuşlu Telefon"),
                Side("Androidciler", 0x4fc92f, "android", "Şarj Kablosu", "Kulaklık", "Powerbank", "Tuşlu Telefon"));
            Add(themes, "GoldDollar", "Altın - Dolar",
                Side("Altın", 0xffb914, "altın", "Gram", "Çeyrek", "Yarım", "Külçe"),
                Side("Dolar", 0x14803f, "dolar", "Banknot", "Deste", "Para Çantası", "Kasa"),
                "Yatırım tavsiyesi değildir");
            config.themes = themes.ToArray();
            EditorUtility.SetDirty(config);
        }

        private static void Add(List<Theme> themes, string file, string title, Theme.SideLook bottom, Theme.SideLook top, string notice = "")
        {
            string path = Folder + file + ".asset";
            var theme = AssetDatabase.LoadAssetAtPath<Theme>(path);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<Theme>();
                theme.title = title;
                theme.bottom = bottom;
                theme.top = top;
                theme.notice = notice;
                AssetDatabase.CreateAsset(theme, path);
            }
            AddPictures(theme.bottom, ArtImport.Folder + file + "/Bottom");
            AddPictures(theme.top, ArtImport.Folder + file + "/Top");
            Find(ref theme.background, ArtImport.Folder + file + "/Background");
            EditorUtility.SetDirty(theme);
            if (!themes.Contains(theme)) themes.Add(theme);
        }

        private static void AddPictures(Theme.SideLook side, string start)
        {
            Find(ref side.soldier.picture, start + "Soldier");
            Find(ref side.archer.picture, start + "Archer");
            Find(ref side.knight.picture, start + "Knight");
            Find(ref side.giant.picture, start + "Giant");
            Find(ref side.guard, start + "Guard");
            Find(ref side.castle, start + "Castle");
        }

        private static void Find(ref Sprite field, string path)
        {
            if (field == null) field = AssetDatabase.LoadAssetAtPath<Sprite>(path + ".png");
        }

        private static Theme.SideLook Side(string name, int rgb, string words, string soldier, string archer, string knight, string giant) => new Theme.SideLook
        {
            name = name,
            color = Palette.Hex(rgb),
            words = words.Split(' '),
            soldier = new Theme.UnitLook { name = soldier },
            archer = new Theme.UnitLook { name = archer },
            knight = new Theme.UnitLook { name = knight },
            giant = new Theme.UnitLook { name = giant }
        };
    }
}
