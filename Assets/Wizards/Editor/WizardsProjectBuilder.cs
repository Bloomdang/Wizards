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

            foreach (var folder in new[] { "Materials", "Prefabs", "Data/Enemies", "Data/Skills", "Data/Upgrades", "Scenes" })
                Directory.CreateDirectory($"{Root}/{folder}");
            AssetDatabase.Refresh();
            Blocks.RegisterLayers();
            AssetFactory.SetMaterialFolder($"{Root}/Materials");

            PrefabFactory.Result prefabs = null;
            InNewScene(null, () => prefabs = PrefabFactory.BuildAll($"{Root}/Prefabs", $"{Root}/Materials"));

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

            BuildMap(config);
            var map = Create<MapGrid>("Map Grid");
            AssetFactory.Set(map, "config", config);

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

        // ---------------------------------------------------------------- Bản đồ: khối mặc định đặt thẳng trong scene

        static void BuildMap(GameConfig config)
        {
            float half = config.mapHalfSize;
            var environment = new GameObject("Environment").transform;
            // Plane mặc định rộng 10m.
            Blocks.Create(PrimitiveType.Plane, environment, AssetFactory.Lit("Ground", "#4d6b2e"), Vector3.zero,
                new Vector3(GroundSize / 10f, 1f, GroundSize / 10f), default, true).name = "Ground";
            BuildWalls(environment, half);

            var random = new SeededRandom(20261);
            var rocks = BuildRocks(environment, random, half);
            BuildDecoration(environment, rocks, random, half);
            BuildForest(environment, random, half);
        }

        static void BuildWalls(Transform environment, float half)
        {
            var parent = Blocks.Node(environment, "Walls");
            var material = AssetFactory.Lit("Wall", "#5b5a52");
            const float thickness = 2f, height = 1.2f;
            float offset = half + thickness * 0.5f, length = half * 2f + thickness * 2f;
            foreach (var (name, position, size) in new[]
                     {
                         ("Wall North", new Vector3(0f, height * 0.5f, offset), new Vector3(length, height, thickness)),
                         ("Wall South", new Vector3(0f, height * 0.5f, -offset), new Vector3(length, height, thickness)),
                         ("Wall East", new Vector3(offset, height * 0.5f, 0f), new Vector3(thickness, height, length)),
                         ("Wall West", new Vector3(-offset, height * 0.5f, 0f), new Vector3(thickness, height, length))
                     })
                MakeStatic(Blocks.Create(PrimitiveType.Cube, parent, material, position, size, default, true)).name = name;
        }

        /// <summary>
        /// Đá là Cube, Sphere hoặc Capsule với Collider mặc định, nằm ở layer Obstacle để quái biết đường vòng.
        /// Cùng hạt giống với prototype nên bố cục giống bản đã chơi thử. Trả về (x, z, bán kính).
        /// </summary>
        static List<Vector3> BuildRocks(Transform environment, SeededRandom random, float half)
        {
            var parent = Blocks.Node(environment, "Obstacles");
            Material grey = AssetFactory.Lit("Rock", "#7f8c8c"), dark = AssetFactory.Lit("RockDark", "#66706f");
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
                    PlaceRock(parent, rocks.Count, rocks.Count % 2 == 0 ? grey : dark, centre, radius, Mathf.Max(1.3f, height), yaw);
                }
            }
            return rocks;
        }

        static void PlaceRock(Transform parent, int number, Material material, Vector3 centre, float radius, float height, float yaw)
        {
            var (type, lift, scale) = (number % 3) switch
            {
                0 => (PrimitiveType.Sphere, 0.4f, Vector3.one * (radius * 2f)),
                // Chôn nửa cầu dưới của Capsule xuống đất để phần thân thẳng nằm ngang tầm nhân vật.
                1 => (PrimitiveType.Capsule, height * 0.5f, new Vector3(radius * 1.8f, radius * 0.9f + height * 0.5f, radius * 1.8f)),
                _ => (PrimitiveType.Cube, height * 0.5f, new Vector3(radius * 1.7f, height, radius * 1.7f))
            };
            var rock = Blocks.Create(type, parent, material, centre + Vector3.up * lift, scale, new Vector3(0f, yaw, 0f), true);
            rock.name = $"{type} {number}";
            rock.layer = Blocks.Layer(Layers.Obstacle);
            MakeStatic(rock);
        }

        /// <summary>Mảng cỏ và bụi nhỏ để thấy mình đang di chuyển. Chỉ để nhìn, không có Collider.</summary>
        static void BuildDecoration(Transform environment, List<Vector3> rocks, SeededRandom random, float half)
        {
            var parent = Blocks.Node(environment, "Decoration");
            var patches = new[] { AssetFactory.Lit("GrassDark", "#42602a"), AssetFactory.Lit("GrassLight", "#5a7a35"), AssetFactory.Lit("Dirt", "#6b5a3a") };
            var bush = AssetFactory.Lit("Bush", "#6f9a3d");
            for (int i = 0; i < 90; i++)
            {
                var foot = new Vector3((random.Next() - 0.5f) * 2f * (half - 3f), 0f, (random.Next() - 0.5f) * 2f * (half - 3f));
                MakeStatic(Blocks.Cylinder(parent, patches[i % 3], foot, 0.8f + random.Next() * 2f, 0.01f + i * 0.0002f));
            }
            for (int i = 0; i < 160; i++)
            {
                var foot = new Vector3((random.Next() - 0.5f) * 2f * half, -0.05f, (random.Next() - 0.5f) * 2f * half);
                float height = 0.25f + random.Next() * 0.25f, tilt = (random.Next() - 0.5f) * 40f;
                if (rocks.Exists(r => new Vector2(r.x - foot.x, r.y - foot.z).magnitude < r.z + 0.4f)) continue;
                MakeStatic(Blocks.Capsule(parent, bush, foot, 0.06f, height, new Vector3(tilt, 0f, tilt)));
            }
        }

        /// <summary>Cây nằm ngoài tường, người chơi không tới được nên không cần Collider.</summary>
        static void BuildForest(Transform environment, SeededRandom random, float half)
        {
            var parent = Blocks.Node(environment, "Forest");
            Material trunk = AssetFactory.Lit("Bark", "#4a3626"), leaf = AssetFactory.Lit("Leaf", "#24512f");
            for (int i = 0; i < 130; i++)
            {
                float along = (random.Next() - 0.5f) * 2f * (half + 12f), outside = half + 4f + random.Next() * 10f, size = 1f + random.Next() * 0.8f;
                var position = (i % 4) switch
                {
                    0 => new Vector3(along, 0f, outside),
                    1 => new Vector3(along, 0f, -outside),
                    2 => new Vector3(outside, 0f, along),
                    _ => new Vector3(-outside, 0f, along)
                };
                var tree = Blocks.Node(parent, $"Tree {i + 1}", position);
                MakeStatic(Blocks.Cylinder(tree, trunk, Vector3.zero, 0.3f * size, 1.6f * size));
                MakeStatic(Blocks.Sphere(tree, leaf, new Vector3(0f, 2.4f * size, 0f), 1.4f * size));
                MakeStatic(Blocks.Sphere(tree, leaf, new Vector3(0f, 3.6f * size, 0f), 0.95f * size));
            }
        }

        static GameObject MakeStatic(GameObject item)
        {
            GameObjectUtility.SetStaticEditorFlags(item, StaticEditorFlags.BatchingStatic);
            return item;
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
                stoneDark = AssetFactory.Lit("HallStoneDark", "#35323f"), cloth = AssetFactory.Lit("Banner", "#8e2420"), window = AssetFactory.Lit("Window", "#2c7fd6", 1f);

            Blocks.Create(PrimitiveType.Plane, hall, floor, Vector3.zero, new Vector3(4f, 1f, 3f));
            Blocks.Cube(hall, stone, new Vector3(0f, 3.5f, 5f), new Vector3(32f, 7f, 0.5f));
            foreach (float x in new[] { -3.1f, 3.7f })
            {
                Blocks.Cube(hall, stoneDark, new Vector3(x, 2.9f, 4.72f), new Vector3(1.9f, 3.9f, 0.15f));
                for (int i = 0; i < 6; i++)
                    Blocks.Cube(hall, window, new Vector3(x - 0.4f + i % 2 * 0.8f, 1.8f + i / 2 * 1.1f, 4.6f), new Vector3(0.7f, 1f, 0.06f));
            }
            foreach (float x in new[] { -6.2f, 0.3f, 6.6f })
            {
                Blocks.Cylinder(hall, stone, new Vector3(x, 0f, 4.3f), 0.45f, 7f);
                Blocks.Cylinder(hall, stoneDark, new Vector3(x, 0f, 4.3f), 0.65f, 0.5f);
            }
            Blocks.Cube(hall, cloth, new Vector3(0.3f, 3.4f, 3.8f), new Vector3(1.3f, 1.9f, 0.06f));

            Blocks.Cylinder(hall, stoneDark, Vector3.zero, 1.75f, 0.2f);
            Blocks.Cylinder(hall, PrefabFactory.Gold, new Vector3(0f, 0.2f, 0f), 1.5f, 0.08f);
            Blocks.Cylinder(hall, stone, new Vector3(0f, 0.28f, 0f), 1.42f, 0.1f);

            foreach (var (x, z, height) in new[] { (-2.5f, -1.3f, 0.5f), (-2.85f, -1f, 0.8f), (-2.3f, -0.75f, 0.34f), (2.7f, -1.5f, 0.45f), (3f, -1.15f, 0.7f) })
            {
                Blocks.Cylinder(hall, PrefabFactory.Bone, new Vector3(x, 0f, z), 0.12f, height);
                Blocks.Capsule(hall, PrefabFactory.Glow, new Vector3(x, height, z), 0.05f, 0.22f);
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

    /// <summary>Số ngẫu nhiên có hạt giống cố định, để map dựng lại lần nào cũng giống nhau.</summary>
    public class SeededRandom
    {
        long state;
        public SeededRandom(int seed) => state = seed;

        public float Next()
        {
            state = state * 16807 % 2147483647;
            return (state - 1) / 2147483646f;
        }
    }
}
