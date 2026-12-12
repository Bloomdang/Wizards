using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Wizards.EditorTools
{
    /// <summary>
    /// Dựng vật liệu, prefab và scene từ code. Chạy lại sẽ GHI ĐÈ prefab, vật liệu, scene Game và MainMenu,
    /// nhưng giữ nguyên số cân bằng đã chỉnh trong Assets/Wizards/Data.
    /// </summary>
    public static class WizardsProjectBuilder
    {
        const string Root = "Assets/Wizards";
        const string GameScenePath = Root + "/Scenes/" + GameManager.GameScene + ".unity";
        const string MenuScenePath = Root + "/Scenes/" + GameManager.MenuScene + ".unity";
        const float GroundSize = 160f;

        [MenuItem("Wizards/Dựng lại prefab và scene (ghi đè)")]
        static void BuildFromMenu()
        {
            if (EditorUtility.DisplayDialog("Dựng lại dự án",
                    "Prefab, vật liệu, scene Game và MainMenu trong Assets/Wizards sẽ bị ghi đè. Số cân bằng trong thư mục Data được giữ nguyên.",
                    "Dựng lại", "Hủy"))
                BuildAll();
        }

        public static string BuildAll()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                var path = SceneManager.GetSceneAt(i).path;
                if (path == GameScenePath || path == MenuScenePath)
                    throw new InvalidOperationException($"Hãy đóng scene {path} trước khi dựng lại.");
            }

            foreach (var folder in new[] { "Meshes", "Materials", "Prefabs", "Data/Enemies", "Data/Skills", "Data/Upgrades", "Scenes", "Textures" })
                Directory.CreateDirectory($"{Root}/{folder}");
            AssetDatabase.Refresh();
            AssetFactory.SetMaterialFolder($"{Root}/Materials");

            PrefabFactory.Result prefabs = null;
            InNewScene(null, () =>
            {
                MeshFactory.BuildAll($"{Root}/Meshes");
                prefabs = PrefabFactory.BuildAll($"{Root}/Prefabs");
            });

            var config = AssetFactory.BuildData($"{Root}/Data", prefabs);
            var panel = AssetFactory.BuildPanelSettings($"{Root}/UI");
            var look = AssetFactory.BuildLookProfile($"{Root}/Data/LookProfile.asset");
            var blur = AssetFactory.BuildBlurProfile($"{Root}/Data/LevelUpBlurProfile.asset");
            AssetDatabase.SaveAssets();

            InNewScene(GameScenePath, () => BuildGameScene(config, prefabs, panel, look, blur));
            InNewScene(MenuScenePath, () => BuildMenuScene(prefabs, panel, look));
            RegisterScenes();
            AssetDatabase.SaveAssets();
            return $"Đã dựng {GameScenePath} và {MenuScenePath}";
        }

        /// <summary>Làm việc trong scene phụ để không đụng tới scene người dùng đang mở.</summary>
        static void InNewScene(string path, Action build)
        {
            var previous = SceneManager.GetActiveScene();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                build();
                if (path != null) EditorSceneManager.SaveScene(scene, path);
            }
            finally
            {
                SceneManager.SetActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void RegisterScenes()
        {
            var scenes = new List<EditorBuildSettingsScene> { new(MenuScenePath, true), new(GameScenePath, true) };
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene.path != MenuScenePath && scene.path != GameScenePath) scenes.Add(scene);
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---------------------------------------------------------------- Thành phần chung

        static T Create<T>(string name, Transform parent = null) where T : Component
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            return item.AddComponent<T>();
        }

        static Camera CreateCamera(Color background, float fieldOfView)
        {
            var camera = Create<Camera>("Main Camera");
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = background;
            camera.fieldOfView = fieldOfView;
            camera.nearClipPlane = 0.5f;
            camera.farClipPlane = 160f;
            camera.gameObject.AddComponent<AudioListener>();
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            return camera;
        }

        static void CreateSun(Vector3 toSun, Color color, float intensity)
        {
            var light = Create<Light>("Sun");
            light.type = LightType.Directional;
            light.color = color;
            light.intensity = intensity;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.LookRotation(-toSun);
        }

        static Volume CreateVolume(string name, VolumeProfile profile, float priority, float weight)
        {
            var volume = Create<Volume>(name);
            volume.isGlobal = true;
            volume.sharedProfile = profile;
            volume.priority = priority;
            volume.weight = weight;
            return volume;
        }

        static void SetAtmosphere(Color sky, Color equator, Color ground, Color fog, float fogStart, float fogEnd)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = fog;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;
        }

        static GameObject CreateInterface(string layout, PanelSettings panel)
        {
            var document = Create<UIDocument>("UI");
            document.panelSettings = panel;
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>($"{Root}/UI/{layout}.uxml");
            return document.gameObject;
        }

        static void CreateAudio()
        {
            var source = Create<AudioSource>("Audio");
            source.playOnAwake = false;
            AssetFactory.Set(source.gameObject.AddComponent<GameAudio>(), "source", source);
        }

        static GameObject Place(GameObject prefab, Transform parent, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            var item = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            item.transform.localPosition = position;
            item.transform.localRotation = rotation;
            item.transform.localScale = scale;
            return item;
        }

        // ---------------------------------------------------------------- Scene Game

        static void BuildGameScene(GameConfig config, PrefabFactory.Result prefabs, PanelSettings panel, VolumeProfile look, VolumeProfile blur)
        {
            var fog = new Color(0.07f, 0.14f, 0.13f);
            SetAtmosphere(new Color(0.5f, 0.6f, 0.66f), new Color(0.36f, 0.45f, 0.42f), new Color(0.2f, 0.25f, 0.2f), fog, 34f, 64f);
            CreateSun(new Vector3(0.55f, 1f, -0.3f), new Color(1f, 0.93f, 0.76f), 1.5f);
            CreateVolume("Post Processing", look, 0f, 1f);
            var blurVolume = CreateVolume("Level Up Blur", blur, 10f, 0f);

            var rocks = BuildMap(config, prefabs);
            var map = Create<MapGrid>("Map Grid");
            AssetFactory.Set(map, "config", config);
            AssetFactory.Set(map, "rocksRoot", rocks);

            var player = Place(prefabs.Player, null, Vector3.zero, Quaternion.identity, Vector3.one);
            var camera = CreateCamera(fog, 43f);
            AssetFactory.Set(camera.gameObject.AddComponent<CameraFollow>(), "target", player.transform);
            camera.transform.position = new Vector3(0f, 19.5f, -13.8f);
            camera.transform.LookAt(new Vector3(0f, 0f, 0.9f));

            Create<Pool>("Pool");
            CreateAudio();

            var effects = Create<Effects>("Effects");
            var burst = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.Burst.gameObject, effects.transform);
            AssetFactory.Set(effects, "burstParticles", burst.GetComponent<ParticleSystem>());
            AssetFactory.Set(effects, "slashPrefab", prefabs.Slash);
            AssetFactory.Set(effects, "levelUpPrefab", prefabs.LevelUp);
            AssetFactory.Set(effects, "lightningPrefab", prefabs.Lightning);
            AssetFactory.Set(effects, "circleWarningPrefab", prefabs.Circle);
            AssetFactory.Set(effects, "lineWarningPrefab", prefabs.Line);

            var enemies = Create<EnemyManager>("Enemies");
            AssetFactory.Set(enemies, "summonSkill", player.GetComponent<SummonSkill>());
            var gems = Create<GemManager>("Gems");
            AssetFactory.Set(gems, "gemPrefab", prefabs.Gem);

            var game = Create<GameManager>("Game Manager");
            AssetFactory.Set(game, "config", config);
            AssetFactory.Set(game, "map", map);
            AssetFactory.Set(game, "player", player.GetComponent<PlayerController>());
            AssetFactory.Set(game, "progression", player.GetComponent<PlayerProgression>());
            AssetFactory.Set(game, "enemies", enemies);
            AssetFactory.Set(game, "gems", gems);
            AssetFactory.Set(game, "effects", effects);

            var ui = CreateInterface("Game", panel);
            ui.AddComponent<HudView>();
            AssetFactory.Set(ui.AddComponent<LevelUpView>(), "blurVolume", blurVolume);
            ui.AddComponent<PauseView>();
        }

        /// <summary>Cùng hạt giống với prototype HTML nên vị trí đá giống bản đã chơi thử.</summary>
        static Transform BuildMap(GameConfig config, PrefabFactory.Result prefabs)
        {
            float half = config.mapHalfSize;
            var environment = new GameObject("Environment").transform;
            var texture = MeshFactory.BuildGroundTexture($"{Root}/Textures/Ground.jpg", 4096, GroundSize, half);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Quad);
            ground.name = "Ground";
            UnityEngine.Object.DestroyImmediate(ground.GetComponent<Collider>());
            ground.transform.SetParent(environment, false);
            ground.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            ground.transform.localScale = new Vector3(GroundSize, GroundSize, 1f);
            var groundMaterial = AssetFactory.Lit("Ground", "#ffffff", 0f, false, texture);
            groundMaterial.SetFloat("_Smoothness", 0f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMaterial;

            var rocksRoot = new GameObject("Rocks").transform;
            rocksRoot.SetParent(environment, false);
            var random = new SeededRandom(20261);
            var groups = new List<Vector3>();
            var rocks = new List<Vector3>();
            for (int attempt = 0; attempt < 3000 && groups.Count < 24; attempt++)
            {
                float x = (random.Next() - 0.5f) * 2f * (half - 7f), y = (random.Next() - 0.5f) * 2f * (half - 7f);
                int count = 1 + (int)(random.Next() * 4f);
                float angle = random.Next() * Mathf.PI * 2f, size = 1.5f + random.Next() * 0.8f, reach = (count - 1) * size * 0.6f + size;
                if (new Vector2(x, y).magnitude < 8f + reach) continue;
                if (groups.Exists(g => new Vector2(g.x - x, g.y - y).magnitude < g.z + reach + 4.4f)) continue;
                groups.Add(new Vector3(x, y, reach));
                for (int i = 0; i < count; i++)
                {
                    float along = (i - (count - 1) / 2f) * size * 1.2f, radius = size * (0.85f + random.Next() * 0.3f);
                    var centre = new Vector3(x + Mathf.Cos(angle) * along, 0f, -(y + Mathf.Sin(angle) * along));
                    float height = radius * (0.75f + random.Next() * 0.8f), yaw = random.Next() * 360f;
                    rocks.Add(new Vector3(centre.x, centre.z, radius));

                    var rock = Create<Rock>($"Rock {rocks.Count}", rocksRoot);
                    rock.radius = radius;
                    rock.transform.localPosition = centre;
                    rock.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    Place(prefabs.Rock, rock.transform, new Vector3(0f, height * 0.35f, 0f), Quaternion.identity, new Vector3(radius * 1.12f, height, radius * 1.12f));
                    Place(prefabs.Rock, rock.transform, new Vector3(radius * 0.8f, 0.1f, radius * 0.55f), Quaternion.Euler(0f, 70f, 0f), Vector3.one * (radius * 0.32f));
                }
            }
            BuildPlants(environment, rocks, random, half);
            BuildForest(environment, prefabs, random, half);
            return rocksRoot;
        }

        /// <summary>Cỏ và hoa gộp thành vài mesh lớn để tiết kiệm draw call.</summary>
        static void BuildPlants(Transform environment, List<Vector3> rocks, SeededRandom random, float half)
        {
            var grass = new List<Matrix4x4>();
            var flowers = new[] { new List<Matrix4x4>(), new List<Matrix4x4>(), new List<Matrix4x4>() };
            for (int i = 0; i < 620; i++)
            {
                float x = (random.Next() - 0.5f) * 2f * half, z = (random.Next() - 0.5f) * 2f * half;
                bool isGrass = random.Next() < 0.72f;
                float size = 0.7f + random.Next() * 0.7f, yaw = random.Next() * 360f;
                int colour = Mathf.Min(2, (int)(random.Next() * 3f));
                if (rocks.Exists(r => new Vector2(r.x - x, r.y - z).magnitude < r.z + 0.3f)) continue;
                var place = Matrix4x4.TRS(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f), Vector3.one * size);
                for (int j = 0; j < 3; j++)
                {
                    if (isGrass)
                    {
                        grass.Add(place * Matrix4x4.TRS(new Vector3((j - 1) * 0.12f, 0f, j % 2 * 0.1f), Quaternion.Euler(0f, 0f, (1 - j) * 20f), new Vector3(0.05f, 0.42f + j * 0.06f, 0.05f)));
                        continue;
                    }
                    var offset = Quaternion.Euler(0f, j * 120f, 0f) * Vector3.forward * 0.3f;
                    grass.Add(place * Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(0.02f, 0.24f, 0.02f)));
                    flowers[colour].Add(place * Matrix4x4.TRS(offset + Vector3.up * 0.22f, Quaternion.identity, new Vector3(0.11f, 0.07f, 0.11f)));
                }
            }
            AddCombined("Grass", MeshFactory.GrassBlade, grass, AssetFactory.Lit("Grass", "#638d36"));
            AddCombined("FlowersRed", MeshFactory.FlowerHead, flowers[0], AssetFactory.Lit("FlowerRed", "#db332b", 0.15f));
            AddCombined("FlowersYellow", MeshFactory.FlowerHead, flowers[1], AssetFactory.Lit("FlowerYellow", "#f2b833", 0.15f));
            AddCombined("FlowersWhite", MeshFactory.FlowerHead, flowers[2], AssetFactory.Lit("FlowerWhite", "#e6debf", 0.15f));

            void AddCombined(string name, Mesh source, List<Matrix4x4> placements, Material material)
            {
                var mesh = AssetFactory.Save(MeshFactory.Combine(source, placements), $"{Root}/Meshes/{name}.asset");
                PrefabFactory.Part(environment, mesh, material, Vector3.zero, Vector3.one).name = name;
            }
        }

        static void BuildForest(Transform environment, PrefabFactory.Result prefabs, SeededRandom random, float half)
        {
            var forest = new GameObject("Forest").transform;
            forest.SetParent(environment, false);
            for (int i = 0; i < 230; i++)
            {
                float along = (random.Next() - 0.5f) * 2f * (half + 12f), outside = half + 2.2f + random.Next() * 11f;
                var position = (i % 4) switch
                {
                    0 => new Vector3(along, 0f, outside),
                    1 => new Vector3(along, 0f, -outside),
                    2 => new Vector3(outside, 0f, along),
                    _ => new Vector3(-outside, 0f, along)
                };
                var tree = Place(prefabs.Tree, forest, position, Quaternion.Euler(0f, random.Next() * 360f, 0f), Vector3.one * (1f + random.Next() * 0.9f));
                GameObjectUtility.SetStaticEditorFlags(tree, StaticEditorFlags.BatchingStatic);
            }
        }

        // ---------------------------------------------------------------- Scene MainMenu

        static void BuildMenuScene(PrefabFactory.Result prefabs, PanelSettings panel, VolumeProfile look)
        {
            var background = new Color(0.05f, 0.045f, 0.08f);
            SetAtmosphere(new Color(0.42f, 0.4f, 0.6f), new Color(0.3f, 0.28f, 0.4f), new Color(0.15f, 0.14f, 0.2f), background, 14f, 34f);
            CreateSun(new Vector3(0.55f, 1f, -0.8f), new Color(1f, 0.8f, 0.6f), 1.1f);
            CreateVolume("Post Processing", look, 0f, 1f);
            var camera = CreateCamera(background, 35.5f);
            camera.transform.position = new Vector3(-1.35f, 2.6f, -8.2f);
            camera.transform.LookAt(new Vector3(-1.8f, 1.65f, 0f));
            CreateAudio();

            var hall = new GameObject("Hall").transform;
            Material floor = AssetFactory.Lit("HallFloor", "#3d3a46"), stone = AssetFactory.Lit("HallStone", "#4a4656"),
                stoneDark = AssetFactory.Lit("HallStoneDark", "#35323f"), frame = AssetFactory.Lit("WindowFrame", "#23212b"), cloth = AssetFactory.Lit("Banner", "#8e2420");
            var glass = new[] { "#2c7fd6", "#39c0d8", "#7a4fd0", "#e0a63a", "#2f5fc0" };

            PrefabFactory.Box(hall, floor, new Vector3(0f, -0.5f, 0f), new Vector3(40f, 1f, 30f));
            for (int i = -6; i < 7; i++)
            for (int j = 0; j < 6; j++)
                PrefabFactory.Box(hall, (i * 7 + j * 3) % 3 != 0 ? stone : stoneDark, new Vector3(i * 2.2f + j % 2 * 1.1f, j * 1.15f + 0.5f, 5f), new Vector3(2.1f, 1.06f, 0.5f));
            foreach (float x in new[] { -3.1f, 3.7f })
            {
                PrefabFactory.Box(hall, frame, new Vector3(x, 2.9f, 4.72f), new Vector3(1.9f, 3.9f, 0.15f));
                for (int i = 0; i < 3; i++)
                for (int j = 0; j < 6; j++)
                {
                    int index = (i * 2 + j * 3) % glass.Length;
                    PrefabFactory.Box(hall, AssetFactory.Lit($"Glass{index}", glass[index], 1f), new Vector3(x - 0.52f + i * 0.52f, 1.35f + j * 0.6f, 4.6f), new Vector3(0.46f, 0.54f, 0.06f));
                }
            }
            foreach (float x in new[] { -6.2f, 0.3f, 6.6f })
            {
                PrefabFactory.Part(hall, MeshFactory.Cylinder, stone, new Vector3(x, 0f, 4.3f), new Vector3(0.45f, 7f, 0.45f));
                PrefabFactory.Part(hall, MeshFactory.Cylinder, stoneDark, new Vector3(x, 0f, 4.3f), new Vector3(0.65f, 0.5f, 0.65f));
            }
            PrefabFactory.Box(hall, cloth, new Vector3(0.3f, 3.4f, 3.8f), new Vector3(1.3f, 1.9f, 0.06f));
            PrefabFactory.Part(hall, MeshFactory.Ring, PrefabFactory.GoldGlow, new Vector3(0.3f, 3.5f, 3.74f), new Vector3(0.42f, 1f, 0.42f), new Vector3(90f, 0f, 0f));

            PrefabFactory.Part(hall, MeshFactory.Cylinder, stoneDark, Vector3.zero, new Vector3(1.75f, 0.2f, 1.75f));
            PrefabFactory.Part(hall, MeshFactory.Cylinder, stone, new Vector3(0f, 0.2f, 0f), new Vector3(1.5f, 0.18f, 1.5f));
            PrefabFactory.Part(hall, MeshFactory.Ring, PrefabFactory.GoldGlow, new Vector3(0f, 0.4f, 0f), new Vector3(1.42f, 1f, 1.42f));
            PrefabFactory.Part(hall, MeshFactory.Disc, AssetFactory.Transparent("PedestalGlow", "#ff3326", 0.35f, true), new Vector3(0f, 0.41f, 0f), new Vector3(1.25f, 1f, 1.25f));

            foreach (var (x, z, height) in new[] { (-2.5f, -1.3f, 0.5f), (-2.85f, -1f, 0.8f), (-2.3f, -0.75f, 0.34f), (2.7f, -1.5f, 0.45f), (3f, -1.15f, 0.7f) })
            {
                PrefabFactory.Part(hall, MeshFactory.Cylinder, PrefabFactory.Bone, new Vector3(x, 0f, z), new Vector3(0.12f, height, 0.12f));
                PrefabFactory.Part(hall, MeshFactory.Cone, PrefabFactory.YellowGlow, new Vector3(x, height, z), new Vector3(0.06f, 0.22f, 0.06f));
                var candle = Create<Light>("Candle Light", hall);
                candle.type = LightType.Point;
                candle.color = new Color(1f, 0.6f, 0.25f);
                candle.range = 3.5f;
                candle.intensity = 2f;
                candle.transform.localPosition = new Vector3(x, height + 0.3f, z);
            }
            Place(prefabs.WizardModel, null, new Vector3(0f, 0.38f, 0f), Quaternion.Euler(0f, 187f, 0f), Vector3.one * 1.25f);
            CreateInterface("MainMenu", panel).AddComponent<MainMenuView>();
        }
    }
}
