using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MaviKirmizi.EditorTools
{
    /// <summary>First version of the tournaments. Like themes: an existing asset is never overwritten, only empty picture fields are filled.</summary>
    internal static class CupAssets
    {
        private const string Folder = "Assets/Settings/Cups/";

        // The first name is shown and written in the chat, names after "/" are accepted too.
        private const string CityNames =
            "Adana,Adıyaman,Afyonkarahisar/Afyon,Ağrı,Amasya,Ankara,Antalya,Artvin,Aydın,Balıkesir,Bilecik,Bingöl,Bitlis,Bolu,Burdur,Bursa,Çanakkale,Çankırı,Çorum,Denizli," +
            "Diyarbakır,Edirne,Elazığ,Erzincan,Erzurum,Eskişehir,Gaziantep/Antep,Giresun,Gümüşhane,Hakkari,Hatay/Antakya,Isparta,Mersin/İçel,İstanbul,İzmir,Kars,Kastamonu,Kayseri,Kırklareli,Kırşehir," +
            "Kocaeli/İzmit,Konya,Kütahya,Malatya,Manisa,Kahramanmaraş/Maraş,Mardin,Muğla,Muş,Nevşehir,Niğde,Ordu,Rize,Sakarya/Adapazarı,Samsun,Siirt,Sinop,Sivas,Tekirdağ,Tokat," +
            "Trabzon,Tunceli,Şanlıurfa/Urfa,Uşak,Van,Yozgat,Zonguldak,Aksaray,Bayburt,Karaman,Kırıkkale,Batman,Şırnak,Bartın,Ardahan,Iğdır,Yalova,Karabük,Kilis,Osmaniye,Düzce";

        // Colours are the same as in Tools/ArtRender/cups.py.
        private static readonly (string file, int rgb)[] CityLooks =
        {
            ("Red", 0xe03131), ("Orange", 0xf0801a), ("Yellow", 0xf2c21a), ("Green", 0x3aa845), ("Teal", 0x14b3b0), ("Blue", 0x2f6fe8), ("Purple", 0x7d3fd6), ("Pink", 0xe0489f)
        };

        private static readonly (string file, int rgb, string name, string units)[] States =
        {
            ("Ottoman", 0xd62828, "Osmanlı", "Yeniçeri,Tüfekçi,Sipahi,Şahi Topu"),
            ("Seljuk", 0x12b9c4, "Selçuklu", "Gulam,Okçu,Atlı,Çift Başlı Kartal"),
            ("Gokturk", 0x2f5fe0, "Göktürk", "Alp,Okçu,Atlı,Bozkurt"),
            ("Hun", 0xf07a1a, "Hun", "Savaşçı,Okçu,Atlı,Koçbaşı"),
            ("Timurid", 0x2fa84f, "Timur/Timurlu", "Bahadır,Okçu,Atlı,Savaş Fili"),
            ("Mamluk", 0xc23a8a, "Memlük", "Piyade,Okçu,Süvari,Mancınık"),
            ("Mughal", 0x7a3fd0, "Babür/Babürlü", "Piyade,Tüfekçi,Süvari,Zırhlı Fil"),
            ("GoldenHorde", 0xf2b81e, "Altın Orda/Altınorda/Altın Ordu", "Nöker,Okçu,Atlı,Savaş Otağı")
        };

        public static void AddMissing(GameConfig config)
        {
            Directory.CreateDirectory(Folder);
            var cups = new List<Cup>(config.cups.Where(c => c != null));
            Add(cups, "States", "Türk Devletleri Turnuvası", false, States.Select((s, i) => Contestant(s.name, i)), States.Select(s => (s.file, s.rgb, s.units)));
            Add(cups, "Cities", "81 İl Turnuvası", true, CityNames.Split(',').Select((n, i) => Contestant(n, i % CityLooks.Length)),
                CityLooks.Select(l => (l.file, l.rgb, "Asker,Okçu,Şövalye,Dev")));
            config.cups = cups.ToArray();
            EditorUtility.SetDirty(config);
        }

        private static Cup.Contestant Contestant(string names, int look)
        {
            string[] all = names.Split('/');
            return new Cup.Contestant { name = all[0], words = all.Select(n => n.ToLower(new System.Globalization.CultureInfo("tr-TR"))).ToArray(), look = look };
        }

        private static void Add(List<Cup> cups, string file, string title, bool shared, IEnumerable<Cup.Contestant> contestants, IEnumerable<(string file, int rgb, string units)> looks)
        {
            string path = Folder + file + ".asset", art = ArtImport.Folder + file + "/";
            var cup = AssetDatabase.LoadAssetAtPath<Cup>(path);
            if (cup == null)
            {
                cup = ScriptableObject.CreateInstance<Cup>();
                cup.title = title;
                cup.sharedLooks = shared;
                cup.contestants = contestants.ToArray();
                cup.looks = looks.Select(l => new Cup.Look { bottom = ThemeAssets.Side("", l.rgb, "", l.units.Split(',')), top = ThemeAssets.Side("", l.rgb, "", l.units.Split(',')) }).ToArray();
                AssetDatabase.CreateAsset(cup, path);
            }
            string[] files = looks.Select(l => l.file).ToArray();
            for (int i = 0; i < files.Length && i < cup.looks.Length; i++)
            {
                ThemeAssets.AddPictures(cup.looks[i].bottom, art + files[i] + "/Bottom");
                ThemeAssets.AddPictures(cup.looks[i].top, art + files[i] + "/Top");
            }
            ThemeAssets.Find(ref cup.background, art + "Background");
            EditorUtility.SetDirty(cup);
            if (!cups.Contains(cup)) cups.Add(cup);
        }
    }
}
