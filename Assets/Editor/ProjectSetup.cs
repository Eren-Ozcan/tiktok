using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MaviKirmizi.EditorTools
{
    /// <summary>Creates the config, the sprite material and the scene when they are missing. Existing assets are left alone.</summary>
    public static class ProjectSetup
    {
        private const string ConfigPath = "Assets/Settings/GameConfig.asset";
        private const string MaterialPath = "Assets/Settings/SpriteUnlit.mat";
        public const string ScenePath = "Assets/Scenes/Battle.unity";

        [MenuItem("Mavi Kirmizi/Set Up Project")]
        public static void Run()
        {
            Directory.CreateDirectory("Assets/Scenes");
            var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null) throw new System.InvalidOperationException("URP unlit sprite shader not found.");
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<GameConfig>();
                config.spriteMaterial = material;
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            ThemeAssets.AddMissing(config);
            CupAssets.AddMissing(config);
            SoundAssets.AddMissing(config);
            UnitAtlases.AddMissing();
            AssetDatabase.SaveAssets();

            if (!File.Exists(ScenePath)) CreateScene();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("ProjectSetup finished.");
        }

        private static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Opening a scene unloads unused assets, so a reference taken earlier would be saved as null.
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = Stage.Height / 2f / Stage.PixelsPerUnit;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Hex(0x14161c);
            cameraObject.AddComponent<AudioListener>();

            var runner = new GameObject("Battle").AddComponent<BattleRunner>();
            runner.gameObject.AddComponent<TestPanel>();
            var so = new SerializedObject(runner);
            so.FindProperty("config").objectReferenceValue = config;
            so.FindProperty("stageCamera").objectReferenceValue = camera;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
