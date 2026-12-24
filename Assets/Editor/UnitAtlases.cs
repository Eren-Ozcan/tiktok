using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace MaviKirmizi.EditorTools
{
    /// <summary>
    /// One atlas per theme or tournament for the unit pictures. Units are sorted by depth, so without it almost every
    /// one of the 240 changes the texture and costs a draw call of its own.
    /// </summary>
    internal static class UnitAtlases
    {
        private const string Folder = "Assets/Art/Atlases/";
        private static readonly string[] Kinds = { "Soldier", "Archer", "Knight", "Giant", "Guard" };

        public static void AddMissing()
        {
            foreach (string folder in AssetDatabase.GetSubFolders(ArtImport.Folder.TrimEnd('/')))
            {
                string path = Folder + Path.GetFileName(folder) + ".spriteatlasv2";
                if (folder + "/" == Folder || File.Exists(path)) continue;
                List<Object> pictures = AssetDatabase.FindAssets("t:Sprite", new[] { folder }).Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => Kinds.Any(k => p.EndsWith(k + ".png"))).Distinct().OrderBy(p => p)
                    .Select(p => (Object)AssetDatabase.LoadAssetAtPath<Sprite>(p)).ToList();
                if (pictures.Count == 0) continue;

                Directory.CreateDirectory(Folder);
                var atlas = new SpriteAtlasAsset();
                atlas.Add(pictures.ToArray());
                SpriteAtlasAsset.Save(atlas, path);
                AssetDatabase.ImportAsset(path);

                var importer = (SpriteAtlasImporter)AssetImporter.GetAtPath(path);
                importer.includeInBuild = true;
                SpriteAtlasPackingSettings packing = importer.packingSettings;
                packing.enableRotation = false;
                packing.enableTightPacking = false;
                packing.padding = 8; // the smaller mipmaps would bleed into each other
                importer.packingSettings = packing;
                // The same as the single pictures, see ArtImport.
                SpriteAtlasTextureSettings texture = importer.textureSettings;
                texture.generateMipMaps = true;
                texture.filterMode = FilterMode.Trilinear;
                texture.sRGB = true;
                importer.textureSettings = texture;
                TextureImporterPlatformSettings platform = importer.GetPlatformSettings("DefaultTexturePlatform");
                platform.maxTextureSize = 4096;
                platform.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SetPlatformSettings(platform);
                importer.SaveAndReimport();
            }
        }
    }
}
