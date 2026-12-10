using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using RegressionProtocol.CameraRig;
using RegressionProtocol.Combat;
using RegressionProtocol.DebugTools;
using RegressionProtocol.Enemies;
using RegressionProtocol.Player;
using RegressionProtocol.Skills;
using RegressionProtocol.UI;
using RegressionProtocol.World;

namespace RegressionProtocol.EditorTools
{
    /// <summary>
    /// Milestone 2 setup. Menu: Regression Protocol > Setup > 3. Build Combat Test Scene.
    /// Creates materials, 3 starter skills, an enemy prefab, and wires the player, camera
    /// and NavMesh into TestScene. Safe to run again: it rebuilds the scene setup each time.
    /// </summary>
    public static class CombatSetup
    {
        private const string Root = "Assets/_Project";
        private const string TestScenePath = Root + "/Scenes/TestScene.unity";
        private const string MaterialsPath = Root + "/Art/Materials";
        private const string SkillsPath = Root + "/Data/Skills";
        private const string PrefabsPath = Root + "/Prefabs";

        [MenuItem("Regression Protocol/Setup/3. Build Combat Test Scene")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (!File.Exists(TestScenePath)) ProjectSetup.CreateTestScene();
            ProjectSetup.CreateFolders();

            var scene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);

            // Materials
            var playerMat = GetOrCreateMaterial("M_Player", new Color(0.2f, 0.55f, 0.95f));
            var enemyMat = GetOrCreateMaterial("M_Enemy", new Color(0.75f, 0.45f, 0.2f));
            var groundMat = GetOrCreateMaterial("M_Ground", new Color(0.32f, 0.34f, 0.36f));
            var pillarMat = GetOrCreateMaterial("M_Pillar", new Color(0.5f, 0.5f, 0.55f));

            // Skills
            var fireBolt = GetOrCreateSkill("Skill_FireBolt", s =>
            {
                s.id = "fire_bolt";
                s.displayName = "Fire Bolt";
                s.description = "A homing bolt of fire.";
                s.element = Element.Fire;
                s.form = SkillForm.Projectile;
                s.rank = Rank.E;
                s.manaCost = 15f;
                s.cooldown = 1.5f;
                s.castTime = 0.15f;
                s.damage = 20f;
                s.staggerDamage = 10f;
                s.radius = 0.3f;
                s.range = 22f;
                s.color = new Color(1f, 0.45f, 0.1f);
            });

            var frostNova = GetOrCreateSkill("Skill_FrostNova", s =>
            {
                s.id = "frost_nova";
                s.displayName = "Frost Nova";
                s.description = "Frozen burst around you. Heavy stagger, slows enemies.";
                s.element = Element.Frost;
                s.form = SkillForm.Area;
                s.rank = Rank.D;
                s.manaCost = 30f;
                s.cooldown = 6f;
                s.castTime = 0.25f;
                s.damage = 15f;
                s.staggerDamage = 45f;
                s.radius = 4f;
                s.slowMultiplier = 0.4f;
                s.slowDuration = 3f;
                s.color = new Color(0.5f, 0.85f, 1f);
            });

            var phantomStep = GetOrCreateSkill("Skill_PhantomStep", s =>
            {
                s.id = "phantom_step";
                s.displayName = "Phantom Step";
                s.description = "Dash through enemies, untouchable, cutting everything in the path.";
                s.element = Element.Shadow;
                s.form = SkillForm.Dash;
                s.rank = Rank.D;
                s.manaCost = 20f;
                s.cooldown = 4f;
                s.castTime = 0.05f;
                s.damage = 12f;
                s.staggerDamage = 12f;
                s.radius = 1.2f;
                s.range = 7f;
                s.color = new Color(0.55f, 0.3f, 0.9f);
            });

            // Clear old test objects
            foreach (var name in new[] { "Dummy 1", "Dummy 2", "Dummy 3", "Level", "Enemies" })
            {
                var old = GameObject.Find(name);
                if (old != null) Object.DestroyImmediate(old);
            }

            // Level with NavMesh
            var level = new GameObject("Level");
            var ground = GameObject.Find("Ground");
            if (ground == null)
            {
                ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "Ground";
                ground.transform.localScale = new Vector3(10f, 1f, 10f);
            }
            ground.transform.SetParent(level.transform, true);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var pillarPositions = new[]
            {
                new Vector3(-8f, 1.5f, 8f), new Vector3(8f, 1.5f, 8f),
                new Vector3(-8f, 1.5f, -8f), new Vector3(8f, 1.5f, -8f),
                new Vector3(0f, 1.5f, 16f)
            };
            for (var i = 0; i < pillarPositions.Length; i++)
            {
                var pillar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pillar.name = $"Pillar {i + 1}";
                pillar.transform.SetParent(level.transform, false);
                pillar.transform.position = pillarPositions[i];
                pillar.transform.localScale = new Vector3(2f, 3f, 2f);
                pillar.GetComponent<Renderer>().sharedMaterial = pillarMat;
                pillar.isStatic = true;
            }

            var surface = level.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            level.AddComponent<RuntimeNavMeshBaker>();

            // Enemy prefab
            var enemyPrefab = CreateEnemyPrefab(enemyMat);

            // Player
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player == null)
            {
                player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                player.name = "Player";
                player.tag = "Player";
            }
            player.name = "Player";
            player.transform.position = new Vector3(0f, 1.1f, -4f);
            player.transform.rotation = Quaternion.identity;
            player.GetComponent<Renderer>().sharedMaterial = playerMat;

            var capsule = player.GetComponent<CapsuleCollider>();
            if (capsule != null) Object.DestroyImmediate(capsule);

            var cc = GetOrAdd<CharacterController>(player);
            cc.center = Vector3.zero;
            cc.height = 2f;
            cc.radius = 0.4f;
            cc.stepOffset = 0.3f;

            var health = GetOrAdd<Health>(player);
            health.team = Team.Player;
            var input = GetOrAdd<PlayerInputReader>(player);
            var lockOn = GetOrAdd<LockOnSystem>(player);
            var controller = GetOrAdd<PlayerController>(player);
            var caster = GetOrAdd<SkillCaster>(player);
            caster.SetSlot(0, fireBolt);
            caster.SetSlot(1, frostNova);
            caster.SetSlot(2, phantomStep);
            var hud = GetOrAdd<CombatHUD>(player);
            hud.Setup(controller, caster);
            var combatDebug = GetOrAdd<CombatDebug>(player);
            combatDebug.enemyPrefab = enemyPrefab;

            // Facing marker so you can tell which way the capsule points
            var oldNose = player.transform.Find("Facing");
            if (oldNose != null) Object.DestroyImmediate(oldNose.gameObject);
            var nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
            nose.name = "Facing";
            Object.DestroyImmediate(nose.GetComponent<Collider>());
            nose.transform.SetParent(player.transform, false);
            nose.transform.localPosition = new Vector3(0f, 0.5f, 0.45f);
            nose.transform.localScale = new Vector3(0.25f, 0.15f, 0.25f);
            nose.GetComponent<Renderer>().sharedMaterial = pillarMat;

            // Camera
            var cam = Object.FindFirstObjectByType<Camera>();
            if (cam != null)
            {
                var rig = GetOrAdd<ThirdPersonCamera>(cam.gameObject);
                rig.Setup(player.transform, input, lockOn);
                cam.transform.position = player.transform.position + new Vector3(0f, 2f, -5f);
                cam.transform.rotation = Quaternion.Euler(15f, 0f, 0f);
                EditorUtility.SetDirty(rig);
            }

            // Enemies
            var enemies = new GameObject("Enemies");
            var spawnPoints = new[] { new Vector3(-4f, 1f, 6f), new Vector3(0f, 1f, 8f), new Vector3(4f, 1f, 6f) };
            for (var i = 0; i < spawnPoints.Length; i++)
            {
                var e = (GameObject)PrefabUtility.InstantiatePrefab(enemyPrefab, scene);
                e.name = $"Grunt {i + 1}";
                e.transform.SetParent(enemies.transform, true);
                e.transform.position = spawnPoints[i];
                e.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }

            foreach (var c in new Component[] { health, input, lockOn, controller, caster, hud, combatDebug })
                EditorUtility.SetDirty(c);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log("[Setup] Combat test scene ready. Press Play. Controls are listed in the README.");
        }

        private static GameObject CreateEnemyPrefab(Material mat)
        {
            var path = PrefabsPath + "/Enemy_Grunt.prefab";

            var go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            go.name = "Enemy_Grunt";
            go.GetComponent<Renderer>().sharedMaterial = mat;

            var agent = go.AddComponent<NavMeshAgent>();
            agent.baseOffset = 1f;
            agent.height = 2f;
            agent.radius = 0.5f;
            agent.speed = 3.5f;
            agent.angularSpeed = 360f;
            agent.acceleration = 12f;
            agent.stoppingDistance = 1.5f;

            var health = go.AddComponent<Health>();
            health.team = Team.Enemy;
            var targetable = go.AddComponent<Targetable>();
            targetable.SetDisplayName("Gate Grunt");
            go.AddComponent<EnemyAI>();

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return prefab;
        }

        private static Material GetOrCreateMaterial(string name, Color color)
        {
            var path = $"{MaterialsPath}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static SkillData GetOrCreateSkill(string name, System.Action<SkillData> configure)
        {
            var path = $"{SkillsPath}/{name}.asset";
            var skill = AssetDatabase.LoadAssetAtPath<SkillData>(path);
            if (skill == null)
            {
                skill = ScriptableObject.CreateInstance<SkillData>();
                configure(skill);
                AssetDatabase.CreateAsset(skill, path);
            }
            // Existing assets are left as they are, so your tuning in the Inspector is kept.
            return skill;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component
        {
            var c = go.GetComponent<T>();
            return c != null ? c : go.AddComponent<T>();
        }
    }
}
