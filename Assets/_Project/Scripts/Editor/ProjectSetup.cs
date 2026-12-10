using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using RegressionProtocol.Core;
using RegressionProtocol.DebugTools;

namespace RegressionProtocol.EditorTools
{
    /// <summary>
    /// One-click setup for Milestone 1.
    /// Menu: Regression Protocol > Setup > ...
    /// </summary>
    public static class ProjectSetup
    {
        private const string Root = "Assets/_Project";
        private const string TestScenePath = Root + "/Scenes/TestScene.unity";

        private static readonly string[] Folders =
        {
            "Scripts/Core",
            "Scripts/Combat",
            "Scripts/Skills",
            "Scripts/Characters",
            "Scripts/World",
            "Scripts/Items",
            "Scripts/Codex",
            "Scripts/UI",
            "Scripts/Debug",
            "Scripts/Editor",
            "Data/Skills",
            "Data/Items",
            "Data/Characters",
            "Data/Traits",
            "Data/Gates",
            "Data/FusionRules",
            "Prefabs",
            "Scenes",
            "Art/Materials",
            "Art/Models",
            "Art/Textures",
            "Art/VFX",
            "Audio/Music",
            "Audio/SFX",
            "Dialogue",
        };

        [MenuItem("Regression Protocol/Setup/1. Create Folder Layout")]
        public static void CreateFolders()
        {
            foreach (var folder in Folders)
            {
                var full = Path.Combine(Root, folder).Replace('\\', '/');
                if (!Directory.Exists(full))
                {
                    Directory.CreateDirectory(full);
                    // Git does not track empty folders. A .gitkeep keeps the layout in the repo.
                    File.WriteAllText(Path.Combine(full, ".gitkeep"), string.Empty);
                }
            }

            AssetDatabase.Refresh();
            Debug.Log("[Setup] Folder layout created under " + Root);
        }

        [MenuItem("Regression Protocol/Setup/2. Create Test Scene")]
        public static void CreateTestScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (File.Exists(TestScenePath) &&
                !EditorUtility.DisplayDialog("Test Scene exists",
                    "TestScene.unity already exists. Replace it?", "Replace", "Cancel"))
            {
                return;
            }

            CreateFolders();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            // Ground
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(10f, 1f, 10f);

            // Placeholder player
            var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player (Placeholder)";
            player.tag = "Player";
            player.transform.position = new Vector3(0f, 1f, 0f);

            // A few target dummies for later combat testing
            for (var i = 0; i < 3; i++)
            {
                var dummy = GameObject.CreatePrimitive(PrimitiveType.Cube);
                dummy.name = $"Dummy {i + 1}";
                dummy.transform.position = new Vector3(-4f + i * 4f, 1f, 6f);
                dummy.transform.localScale = new Vector3(1f, 2f, 1f);
            }

            // Camera framing
            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 4f, -7f);
                cam.transform.rotation = Quaternion.Euler(20f, 0f, 0f);
            }

            // Systems
            var systems = new GameObject("_GameManager");
            systems.AddComponent<GameManager>();
            systems.AddComponent<DebugConsole>();

            EditorSceneManager.SaveScene(scene, TestScenePath);
            AddSceneToBuildSettings(TestScenePath);

            Debug.Log("[Setup] Test scene created at " + TestScenePath + ". Press Play, then ` to open the console.");
        }

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            if (scenes.Exists(s => s.path == path)) return;
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
