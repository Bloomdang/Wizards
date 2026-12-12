using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wizards.EditorTools
{
    /// <summary>Ghép model tạm từ khối cơ bản và lưu thành prefab.</summary>
    public static class PrefabFactory
    {
        public class Result
        {
            public GameObject Player, Rock, Tree, WizardModel;
            public Enemy Slime, Runner, Golem, Boss;
            public Soldier Soldier;
            public Transform Gem;
            public FadeEffect Slash, LevelUp;
            public LightningBolt Lightning;
            public Telegraph Circle, Line;
            public ParticleSystem Burst;
        }

        class Wizard
        {
            public Transform Root, Body, LeftLeg, RightLeg, SwingPivot;
            public GameObject IdleStaff;
        }

        // Vật liệu dùng chung
        static Material robe, robeDark, gold, goldGlow, dark, leather, purple, white, black, flash, steel, steelDark, soul, orbCore,
            slime, slimeCore, mouse, mouseLight, mouseDark, nose, golem, golemDark, golemLight, golemEye, golemCore,
            bossRed, bossShoulder, bossDark, bone, rock, moss, bark, leaf, gem, yellowGlow,
            fire, fireCore, fireGround, slashGlow, slashCore, blueGlow, soulRing, goldRing, warnArea, warnFill, warnEdge, boltGlow, boltCore, particle;

        static string folder;

        public static Material Gold => gold;
        public static Material GoldGlow => goldGlow;
        public static Material YellowGlow => yellowGlow;
        public static Material Bone => bone;
        public static Material Fire => fire;

        public static Result BuildAll(string prefabFolder)
        {
            folder = prefabFolder;
            CreateMaterials();
            var result = new Result
            {
                Slime = BuildSlime(),
                Runner = BuildRunner(),
                Golem = BuildGolem(),
                Boss = BuildBoss(),
                Soldier = BuildSoldier(),
                Gem = BuildGem(),
                Slash = BuildSlash(),
                LevelUp = BuildLevelUp(),
                Lightning = BuildLightning(),
                Circle = BuildCircleWarning(),
                Line = BuildLineWarning(),
                Burst = BuildBurst(),
                Rock = BuildStatic("Rock", MeshFactory.Rock, rock, moss),
                Tree = BuildStatic("Tree", MeshFactory.Tree, bark, leaf),
                WizardModel = BuildMenuWizard()
            };
            result.Player = BuildPlayer(BuildFirePatch(), BuildOrb(), result.Soldier);
            return result;
        }

        static void CreateMaterials()
        {
            robe = AssetFactory.Lit("Robe", "#b3271e");
            robeDark = AssetFactory.Lit("RobeDark", "#7a1714");
            gold = AssetFactory.Lit("Gold", "#e8a93a");
            goldGlow = AssetFactory.Lit("GoldGlow", "#e8a93a", 0.8f, true);
            dark = AssetFactory.Lit("Dark", "#140d10");
            leather = AssetFactory.Lit("Leather", "#5a3a22");
            purple = AssetFactory.Lit("Purple", "#5a2f8f");
            white = AssetFactory.Lit("White", "#ffffff", 0.3f);
            black = AssetFactory.Lit("Black", "#0d0d12");
            flash = AssetFactory.Lit("HitFlash", "#ffffff", 1.2f);
            steel = AssetFactory.Lit("Steel", "#b9c6cf");
            steelDark = AssetFactory.Lit("SteelDark", "#40505a");
            soul = AssetFactory.Lit("SoulGlow", "#8dffa0", 1.6f);
            orbCore = AssetFactory.Lit("OrbCore", "#cfeeff", 1.4f);
            slime = AssetFactory.Lit("Slime", "#58c76a");
            slimeCore = AssetFactory.Lit("SlimeCore", "#2f8a4a");
            mouse = AssetFactory.Lit("Mouse", "#c98d6b");
            mouseLight = AssetFactory.Lit("MouseLight", "#e8b59a");
            mouseDark = AssetFactory.Lit("MouseDark", "#8d5c43");
            nose = AssetFactory.Lit("MouseNose", "#e0506a");
            golem = AssetFactory.Lit("Golem", "#7d6f9a");
            golemDark = AssetFactory.Lit("GolemDark", "#5c5275");
            golemLight = AssetFactory.Lit("GolemLight", "#8f82ad");
            golemEye = AssetFactory.Lit("GolemEye", "#ffcf4a", 2f);
            golemCore = AssetFactory.Lit("GolemCore", "#b07cff", 2f);
            bossRed = AssetFactory.Lit("BossSkin", "#8e1a1a");
            bossShoulder = AssetFactory.Lit("BossSkinLight", "#b52a22");
            bossDark = AssetFactory.Lit("BossDark", "#3a1414");
            bone = AssetFactory.Lit("Bone", "#e9dcb8");
            rock = AssetFactory.Lit("Rock", "#7f8c8c");
            moss = AssetFactory.Lit("Moss", "#5c8237");
            bark = AssetFactory.Lit("Bark", "#4a3626");
            leaf = AssetFactory.Lit("Leaf", "#24512f");
            gem = AssetFactory.Lit("ExperienceGem", "#6cc7ff", 1.8f);
            yellowGlow = AssetFactory.Lit("YellowGlow", "#ffd75a", 2.2f);

            fire = AssetFactory.Transparent("FireOuter", "#ff8a1e", 0.6f, true);
            fireCore = AssetFactory.Transparent("FireInner", "#ffd75a", 0.8f, true);
            fireGround = AssetFactory.Transparent("FireGround", "#e6470d", 0.35f, true);
            slashGlow = AssetFactory.Transparent("SlashGlow", "#ffd75a", 0.95f, true);
            slashCore = AssetFactory.Transparent("SlashCore", "#ffffff", 0.6f, true);
            blueGlow = AssetFactory.Transparent("BlueGlow", "#6cc7ff", 0.35f, true);
            soulRing = AssetFactory.Transparent("SoulRing", "#8dffa0", 0.8f, false);
            goldRing = AssetFactory.Transparent("GoldRing", "#e8a93a", 0.7f, false);
            warnArea = AssetFactory.Transparent("WarningArea", "#e61f14", 0.28f, false);
            warnFill = AssetFactory.Transparent("WarningFill", "#ff401a", 0.4f, false);
            warnEdge = AssetFactory.Transparent("WarningEdge", "#ff664d", 0.95f, false);
            boltGlow = AssetFactory.Transparent("LightningGlow", "#965aff", 0.45f, true);
            boltCore = AssetFactory.Transparent("LightningCore", "#ebdcff", 1f, true);
            particle = AssetFactory.Particle("BurstParticle");
        }

        // ---------------------------------------------------------------- Dựng khối

        public static GameObject Part(Transform parent, Mesh mesh, Material material, Vector3 position, Vector3 scale, Vector3 euler = default)
        {
            var item = new GameObject(material.name);
            item.transform.SetParent(parent, false);
            item.transform.localPosition = position;
            item.transform.localRotation = Quaternion.Euler(euler);
            item.transform.localScale = scale;
            item.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = item.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            if (material.renderQueue >= (int)RenderQueue.Transparent)
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            return item;
        }

        static Vector3 V(float x, float y, float z) => new(x, y, z);

        public static GameObject Box(Transform parent, Material material, Vector3 position, Vector3 scale, Vector3 euler = default) =>
            Part(parent, MeshFactory.Cube, material, position, scale, euler);

        /// <summary>radius là bán kính theo từng trục.</summary>
        public static GameObject Ball(Transform parent, Material material, Vector3 position, Vector3 radius) =>
            Part(parent, MeshFactory.Sphere, material, position, radius * 2f);

        static Transform Node(Transform parent, string name, Vector3 position = default)
        {
            var node = new GameObject(name).transform;
            node.SetParent(parent, false);
            node.localPosition = position;
            return node;
        }

        static T SavePrefab<T>(GameObject root, string name) where T : Component => SavePrefab(root, name).GetComponent<T>();

        static GameObject SavePrefab(GameObject root, string name)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{folder}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        static HitFlash AddFlash(GameObject root, Transform model)
        {
            var hitFlash = root.AddComponent<HitFlash>();
            AssetFactory.Set(hitFlash, "flashMaterial", flash);
            AssetFactory.Set(hitFlash, "renderers", model.GetComponentsInChildren<Renderer>(true));
            return hitFlash;
        }

        // ---------------------------------------------------------------- Pháp sư

        static Wizard BuildWizard(Transform parent)
        {
            var root = Node(parent, "Model");
            var body = Node(root, "Body");
            var wizard = new Wizard { Root = root, Body = body, LeftLeg = Node(root, "LeftLeg", V(-0.2f, 0.35f, 0f)), RightLeg = Node(root, "RightLeg", V(0.2f, 0.35f, 0f)) };
            foreach (var leg in new[] { wizard.LeftLeg, wizard.RightLeg }) Box(leg, leather, V(0f, -0.19f, 0f), V(0.2f, 0.32f, 0.3f));

            Part(body, MeshFactory.Robe, robe, V(0f, 0.25f, 0f), V(0.56f, 0.85f, 0.5f));
            Part(body, MeshFactory.Robe, gold, V(0f, 0.22f, 0f), V(0.6f, 0.12f, 0.54f));
            Part(body, MeshFactory.Cylinder, gold, V(0f, 0.72f, 0f), V(0.4f, 0.09f, 0.36f));
            Box(body, robeDark, V(0f, 0.62f, 0.36f), V(0.16f, 0.62f, 0.1f), V(-12.6f, 0f, 0f));
            Ball(body, robe, V(0f, 1.36f, -0.03f), V(0.43f, 0.45f, 0.42f));
            Part(body, MeshFactory.Cone, robe, V(0f, 1.6f, -0.16f), V(0.26f, 0.42f, 0.26f), V(-34f, 0f, 0f));
            Ball(body, dark, V(0f, 1.33f, 0.13f), V(0.31f, 0.33f, 0.3f));
            Part(body, MeshFactory.Robe, gold, V(0f, 1.02f, 0f), V(0.56f, 0.16f, 0.46f));
            foreach (float side in new[] { -1f, 1f }) Ball(body, yellowGlow, V(side * 0.11f, 1.36f, 0.41f), V(0.05f, 0.065f, 0.04f));
            Box(body, robeDark, V(-0.46f, 0.88f, 0.16f), V(0.19f, 0.46f, 0.21f), V(-46f, 0f, 0f));
            Box(body, purple, V(-0.34f, 0.8f, 0.46f), V(0.42f, 0.46f, 0.13f), V(-17f, 0f, 0f));
            Box(body, gold, V(-0.34f, 0.8f, 0.53f), V(0.16f, 0.18f, 0.03f), V(-17f, 0f, 0f));

            var idle = Node(body, "IdleStaff");
            wizard.IdleStaff = idle.gameObject;
            Box(idle, robeDark, V(0.46f, 0.9f, 0.12f), V(0.19f, 0.2f, 0.46f), V(0f, 11.5f, 0f));
            Part(idle, MeshFactory.Cylinder, leather, V(0.52f, 0.1f, 0.2f), V(0.05f, 1.7f, 0.05f));
            Ball(idle, yellowGlow, V(0.52f, 1.9f, 0.2f), V(0.16f, 0.16f, 0.16f));
            Part(idle, MeshFactory.Ring, goldGlow, V(0.52f, 1.9f, 0.2f), V(0.27f, 1f, 0.27f), V(74.5f, 0f, 0f));

            var swing = Node(body, "SwingStaff", V(0f, 0.9f, 0f));
            wizard.SwingPivot = swing;
            Box(swing, robeDark, V(0f, 0f, 0.42f), V(0.19f, 0.2f, 0.46f));
            Box(swing, leather, V(0f, 0.02f, 1.12f), V(0.09f, 0.09f, 1.3f));
            Ball(swing, yellowGlow, V(0f, 0.02f, 1.78f), V(0.17f, 0.17f, 0.17f));
            return wizard;
        }

        static PlayerView AddPlayerView(GameObject root, Wizard wizard)
        {
            var view = root.AddComponent<PlayerView>();
            AssetFactory.Set(view, "body", wizard.Body);
            AssetFactory.Set(view, "leftLeg", wizard.LeftLeg);
            AssetFactory.Set(view, "rightLeg", wizard.RightLeg);
            AssetFactory.Set(view, "idleStaff", wizard.IdleStaff);
            AssetFactory.Set(view, "swingPivot", wizard.SwingPivot);
            AssetFactory.Set(view, "flash", AddFlash(root, wizard.Root));
            wizard.SwingPivot.gameObject.SetActive(false);
            return view;
        }

        static GameObject BuildMenuWizard()
        {
            var root = new GameObject("MenuWizard");
            AddPlayerView(root, BuildWizard(root.transform));
            return SavePrefab(root, "MenuWizard");
        }

        static GameObject BuildPlayer(FirePatch patch, GameObject orb, Soldier soldier)
        {
            var root = new GameObject("Player") { tag = "Player" };
            var view = AddPlayerView(root, BuildWizard(root.transform));
            Part(root.transform, MeshFactory.Ring, goldRing, V(0f, 0.05f, 0f), V(0.85f, 1f, 0.85f)).name = "GroundRing";
            var orbPath = Part(root.transform, MeshFactory.Ring, blueGlow, V(0f, 0.08f, 0f), V(3f, 1f, 3f));
            orbPath.name = "OrbPath";

            AssetFactory.Set(root.AddComponent<PlayerController>(), "view", view);
            var melee = root.AddComponent<MeleeSkill>();
            var fireTrail = root.AddComponent<FireTrailSkill>();
            AssetFactory.Set(fireTrail, "patchPrefab", patch);
            var orbs = root.AddComponent<OrbitOrbsSkill>();
            AssetFactory.Set(orbs, "orbPrefab", orb);
            AssetFactory.Set(orbs, "pathRing", orbPath.transform);
            var summon = root.AddComponent<SummonSkill>();
            AssetFactory.Set(summon, "soldierPrefab", soldier);
            var chain = root.AddComponent<ChainLightningSkill>();
            AssetFactory.Set(root.AddComponent<PlayerProgression>(), "skills", new Skill[] { melee, fireTrail, orbs, summon, chain });
            return SavePrefab(root, "Player");
        }

        // ---------------------------------------------------------------- Quái

        static (Transform model, Transform body, CreatureView view) StartCreature(GameObject root)
        {
            var model = Node(root.transform, "Model");
            var body = Node(model, "Body");
            var view = model.gameObject.AddComponent<CreatureView>();
            AssetFactory.Set(view, "body", body);
            AssetFactory.Set(view, "limbs", new Transform[0]);
            return (model, body, view);
        }

        static T FinishEnemy<T>(GameObject root, Transform model, CreatureView view, float radius, string name) where T : Enemy
        {
            var burn = Node(root.transform, "BurnEffect");
            for (int i = 0; i < 3; i++)
            {
                float angle = i * 2.1f;
                Part(burn, MeshFactory.Cone, i % 2 == 0 ? fireCore : fire,
                    V(Mathf.Sin(angle) * radius * 0.6f, radius * 0.7f, Mathf.Cos(angle) * radius * 0.6f), V(0.17f, 0.55f, 0.17f) * Mathf.Max(1f, radius));
            }
            burn.gameObject.SetActive(false);
            var enemy = root.AddComponent<T>();
            AssetFactory.Set(enemy, "view", view);
            AssetFactory.Set(enemy, "flash", AddFlash(root, model));
            AssetFactory.Set(enemy, "burnEffect", burn.gameObject);
            return enemy;
        }

        static Enemy BuildSlime()
        {
            var root = new GameObject("Slime");
            var (model, body, view) = StartCreature(root);
            Ball(body, slime, V(0f, 0.5f, 0f), V(0.64f, 0.54f, 0.64f));
            Ball(body, slimeCore, V(0f, 0.2f, 0f), V(0.5f, 0.22f, 0.5f));
            foreach (float side in new[] { -1f, 1f })
            {
                Ball(body, white, V(side * 0.22f, 0.64f, 0.48f), V(0.12f, 0.15f, 0.09f));
                Ball(body, black, V(side * 0.21f, 0.63f, 0.56f), V(0.055f, 0.08f, 0.04f));
            }
            AssetFactory.Set(view, "squash", 0.12f);
            AssetFactory.Set(view, "bobHeight", 0f);
            FinishEnemy<Enemy>(root, model, view, 0.6f, "Slime");
            return SavePrefab<Enemy>(root, "Slime");
        }

        static Enemy BuildRunner()
        {
            var root = new GameObject("Runner");
            var (model, body, view) = StartCreature(root);
            Ball(body, mouse, V(0f, 0.38f, 0f), V(0.32f, 0.3f, 0.5f));
            Part(body, MeshFactory.Cone, mouse, V(0f, 0.4f, 0.4f), V(0.2f, 0.36f, 0.2f), V(86f, 0f, 0f));
            Ball(body, nose, V(0f, 0.4f, 0.76f), V(0.06f, 0.06f, 0.06f));
            Box(body, mouseLight, V(0f, 0.4f, -0.7f), V(0.06f, 0.06f, 0.6f));
            var limbs = new List<Transform>();
            foreach (float side in new[] { -1f, 1f })
            {
                Ball(body, mouseLight, V(side * 0.2f, 0.68f, 0.22f), V(0.15f, 0.17f, 0.05f));
                Ball(body, black, V(side * 0.13f, 0.5f, 0.5f), V(0.045f, 0.05f, 0.04f));
                var leg = Node(model, side < 0f ? "LeftLeg" : "RightLeg", V(side * 0.18f, 0.22f, 0f));
                Box(leg, mouseDark, V(0f, -0.12f, 0f), V(0.1f, 0.2f, 0.16f));
                limbs.Add(leg);
            }
            AssetFactory.Set(view, "limbs", limbs.ToArray());
            AssetFactory.Set(view, "limbAngle", 45f);
            AssetFactory.Set(view, "bobHeight", 0.1f);
            FinishEnemy<Enemy>(root, model, view, 0.45f, "Runner");
            return SavePrefab<Enemy>(root, "Runner");
        }

        static Enemy BuildGolem()
        {
            var root = new GameObject("Golem");
            var (model, body, view) = StartCreature(root);
            Part(body, MeshFactory.Rock, golem, V(0f, 1.12f, 0f), V(0.85f, 0.72f, 0.65f)).GetComponent<MeshRenderer>().sharedMaterials = new[] { golem, golemLight };
            Box(body, golemLight, V(0f, 1.72f, 0.1f), V(0.62f, 0.48f, 0.56f));
            Ball(body, golemCore, V(0f, 1.15f, 0.6f), V(0.16f, 0.16f, 0.08f));
            var legs = new List<Transform>();
            var arms = new List<Transform>();
            foreach (float side in new[] { -1f, 1f })
            {
                Ball(body, golemEye, V(side * 0.2f, 1.72f, 0.4f), V(0.08f, 0.07f, 0.05f));
                var leg = Node(model, side < 0f ? "LeftLeg" : "RightLeg", V(side * 0.36f, 0.6f, 0f));
                Box(leg, golemDark, V(0f, -0.3f, 0f), V(0.42f, 0.6f, 0.46f));
                legs.Add(leg);
                var arm = Node(model, side < 0f ? "LeftArm" : "RightArm", V(side * 0.86f, 1.45f, 0f));
                Box(arm, golem, V(0f, -0.5f, 0f), V(0.4f, 1.05f, 0.44f), V(0f, 0f, side * 8f));
                arms.Add(arm);
            }
            AssetFactory.Set(view, "limbs", new[] { legs[0], legs[1], arms[1], arms[0] });
            FinishEnemy<Enemy>(root, model, view, 0.95f, "Golem");
            return SavePrefab<Enemy>(root, "Golem");
        }

        static Enemy BuildBoss()
        {
            var root = new GameObject("Boss");
            var (model, body, view) = StartCreature(root);
            Part(body, MeshFactory.Rock, bossShoulder, V(0f, 2f, 0f), V(1.35f, 1.2f, 1f)).GetComponent<MeshRenderer>().sharedMaterials = new[] { bossShoulder, bossRed };
            Part(body, MeshFactory.Cylinder, gold, V(0f, 1.1f, 0f), V(1.02f, 0.3f, 0.85f));
            Ball(body, bossRed, V(0f, 3.1f, 0.2f), V(0.7f, 0.62f, 0.64f));
            var arms = Node(body, "Arms", V(0f, 2.5f, 0f));
            var limbs = new List<Transform>();
            foreach (float side in new[] { -1f, 1f })
            {
                Part(body, MeshFactory.Cone, bone, V(side * 0.5f, 3.5f, 0.1f), V(0.2f, 0.95f, 0.2f), V(0f, 0f, -side * 31f));
                Ball(body, yellowGlow, V(side * 0.26f, 3.2f, 0.78f), V(0.12f, 0.09f, 0.08f));
                Part(body, MeshFactory.Cone, bone, V(side * 0.26f, 2.72f, 0.7f), V(0.08f, 0.3f, 0.08f));
                Ball(arms, bossShoulder, V(side * 1.45f, 0f, 0f), V(0.62f, 0.55f, 0.6f));
                Box(arms, bossRed, V(side * 1.65f, -0.65f, 0.5f), V(0.6f, 1.6f, 0.62f), V(-35f, 0f, 0f));
                Ball(arms, bossDark, V(side * 1.65f, -1.3f, 1f), V(0.46f, 0.46f, 0.46f));
                var leg = Node(model, side < 0f ? "LeftLeg" : "RightLeg", V(side * 0.6f, 1.1f, 0f));
                Box(leg, bossDark, V(0f, -0.55f, 0f), V(0.72f, 1.1f, 0.8f));
                limbs.Add(leg);
            }
            AssetFactory.Set(view, "limbs", limbs.ToArray());
            AssetFactory.Set(view, "strideRate", 2f);
            AssetFactory.Set(view, "appearTime", 1f);
            AssetFactory.Set(FinishEnemy<BossEnemy>(root, model, view, 1.6f, "Boss"), "armsPivot", arms);
            return SavePrefab<Enemy>(root, "Boss");
        }

        static Soldier BuildSoldier()
        {
            var root = new GameObject("Soldier");
            var (model, body, view) = StartCreature(root);
            Box(body, steel, V(0f, 0.58f, 0f), V(0.46f, 0.5f, 0.3f));
            Ball(body, steel, V(0f, 1.02f, 0f), V(0.24f, 0.25f, 0.24f));
            Box(body, soul, V(0f, 1.02f, 0.2f), V(0.3f, 0.07f, 0.1f));
            Part(body, MeshFactory.Cone, soul, V(0f, 1.2f, 0f), V(0.07f, 0.3f, 0.07f));
            Box(body, slimeCore, V(-0.32f, 0.6f, 0.2f), V(0.08f, 0.5f, 0.4f));
            var weapon = Node(body, "Weapon", V(0.32f, 0.72f, 0.1f));
            Box(weapon, soul, V(0f, 0f, 0.4f), V(0.07f, 0.07f, 0.8f));
            var limbs = new List<Transform>();
            foreach (float side in new[] { -1f, 1f })
            {
                var leg = Node(model, side < 0f ? "LeftLeg" : "RightLeg", V(side * 0.14f, 0.34f, 0f));
                Box(leg, steelDark, V(0f, -0.17f, 0f), V(0.14f, 0.32f, 0.16f));
                limbs.Add(leg);
            }
            AssetFactory.Set(view, "limbs", limbs.ToArray());
            AssetFactory.Set(view, "limbAngle", 35f);
            var hitFlash = AddFlash(root, model);
            Part(root.transform, MeshFactory.Ring, soulRing, V(0f, 0.05f, 0f), V(0.55f, 1f, 0.55f));
            var soldier = root.AddComponent<Soldier>();
            AssetFactory.Set(soldier, "view", view);
            AssetFactory.Set(soldier, "weapon", weapon);
            AssetFactory.Set(soldier, "flash", hitFlash);
            return SavePrefab<Soldier>(root, "Soldier");
        }

        // ---------------------------------------------------------------- Vật phẩm và hiệu ứng

        static Transform BuildGem()
        {
            var root = new GameObject("ExperienceGem");
            Box(root.transform, gem, Vector3.zero, Vector3.one * 0.22f);
            Ball(root.transform, blueGlow, Vector3.zero, Vector3.one * 0.3f);
            return SavePrefab(root, "ExperienceGem").transform;
        }

        static FirePatch BuildFirePatch()
        {
            var root = new GameObject("FirePatch");
            Part(root.transform, MeshFactory.Disc, fireGround, V(0f, 0.04f, 0f), V(0.95f, 1f, 0.95f));
            var flames = new List<Transform>();
            for (int i = 0; i < 3; i++)
            {
                float angle = i * 2.1f;
                flames.Add(Part(root.transform, MeshFactory.Cone, fire, V(Mathf.Sin(angle) * 0.4f, 0f, Mathf.Cos(angle) * 0.4f), V(0.27f, 0.65f + i * 0.18f, 0.27f)).transform);
            }
            flames.Add(Part(root.transform, MeshFactory.Cone, fireCore, Vector3.zero, V(0.2f, 0.9f, 0.2f)).transform);
            AssetFactory.Set(root.AddComponent<FirePatch>(), "flames", flames.ToArray());
            return SavePrefab<FirePatch>(root, "FirePatch");
        }

        static GameObject BuildOrb()
        {
            var root = new GameObject("Orb");
            Ball(root.transform, orbCore, Vector3.zero, Vector3.one * 0.4f);
            Ball(root.transform, blueGlow, Vector3.zero, Vector3.one * 0.55f);
            var trail = root.AddComponent<TrailRenderer>();
            trail.time = 0.3f;
            trail.startWidth = 0.6f;
            trail.endWidth = 0f;
            trail.sharedMaterial = blueGlow;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            return SavePrefab(root, "Orb");
        }

        static FadeEffect BuildSlash()
        {
            var root = new GameObject("Slash");
            var outer = Part(root.transform, MeshFactory.Slash, slashGlow, Vector3.zero, Vector3.one);
            var inner = Part(root.transform, MeshFactory.Slash, slashCore, V(0f, 0.05f, 0f), V(0.82f, 1f, 0.82f));
            var effect = root.AddComponent<FadeEffect>();
            AssetFactory.Set(effect, "renderers", new[] { outer.GetComponent<Renderer>(), inner.GetComponent<Renderer>() });
            AssetFactory.Set(effect, "startScale", V(0.82f, 1f, 0.82f));
            AssetFactory.Set(effect, "spin", 50f);
            return SavePrefab<FadeEffect>(root, "Slash");
        }

        static FadeEffect BuildLevelUp()
        {
            var root = new GameObject("LevelUpEffect");
            var ring = Part(root.transform, MeshFactory.Ring, slashGlow, Vector3.zero, Vector3.one);
            var pillar = Part(root.transform, MeshFactory.Cylinder, fireCore, Vector3.zero, V(0.35f, 6f, 0.35f));
            var effect = root.AddComponent<FadeEffect>();
            AssetFactory.Set(effect, "renderers", new[] { ring.GetComponent<Renderer>(), pillar.GetComponent<Renderer>() });
            AssetFactory.Set(effect, "duration", 0.9f);
            AssetFactory.Set(effect, "endScale", V(6f, 1f, 6f));
            AssetFactory.Set(effect, "unscaledTime", true);
            return SavePrefab<FadeEffect>(root, "LevelUpEffect");
        }

        static LightningBolt BuildLightning()
        {
            var root = new GameObject("Lightning");
            var lines = new[] { Line(boltGlow, 0.4f), Line(boltCore, 0.13f) };
            AssetFactory.Set(root.AddComponent<LightningBolt>(), "lines", lines);
            return SavePrefab<LightningBolt>(root, "Lightning");

            LineRenderer Line(Material material, float width)
            {
                var line = Node(root.transform, material.name).gameObject.AddComponent<LineRenderer>();
                line.sharedMaterial = material;
                line.widthMultiplier = width;
                line.useWorldSpace = true;
                line.numCornerVertices = 2;
                line.shadowCastingMode = ShadowCastingMode.Off;
                return line;
            }
        }

        static Telegraph BuildCircleWarning()
        {
            var root = new GameObject("CircleWarning");
            var area = Node(root.transform, "Area");
            Part(area, MeshFactory.Disc, warnArea, Vector3.zero, Vector3.one);
            Part(area, MeshFactory.Ring, warnEdge, V(0f, 0.03f, 0f), Vector3.one);
            var fill = Node(area, "Fill", V(0f, 0.02f, 0f));
            Part(fill, MeshFactory.Disc, warnFill, Vector3.zero, Vector3.one);
            return FinishWarning(root, area, fill, false, "CircleWarning");
        }

        static Telegraph BuildLineWarning()
        {
            var root = new GameObject("LineWarning");
            var area = Node(root.transform, "Area");
            Box(area, warnArea, V(0f, 0f, 0.5f), V(1f, 0.01f, 1f));
            var fill = Node(area, "Fill", V(0f, 0.02f, 0f));
            Box(fill, warnFill, V(0f, 0f, 0.5f), V(1f, 0.01f, 1f));
            return FinishWarning(root, area, fill, true, "LineWarning");
        }

        static Telegraph FinishWarning(GameObject root, Transform area, Transform fill, bool lengthOnly, string name)
        {
            var telegraph = root.AddComponent<Telegraph>();
            AssetFactory.Set(telegraph, "area", area);
            AssetFactory.Set(telegraph, "fill", fill);
            AssetFactory.Set(telegraph, "fillLengthOnly", lengthOnly);
            return SavePrefab<Telegraph>(root, name);
        }

        static ParticleSystem BuildBurst()
        {
            var root = new GameObject("BurstParticles");
            var system = root.AddComponent<ParticleSystem>();
            var main = system.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 1.8f;
            main.maxParticles = 400;
            main.startRotation3D = false;
            main.useUnscaledTime = false;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = MeshFactory.Cube;
            renderer.sharedMaterial = particle;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return SavePrefab<ParticleSystem>(root, "BurstParticles");
        }

        static GameObject BuildStatic(string name, Mesh mesh, params Material[] materials)
        {
            var root = new GameObject(name);
            root.AddComponent<MeshFilter>().sharedMesh = mesh;
            root.AddComponent<MeshRenderer>().sharedMaterials = materials;
            return SavePrefab(root, name);
        }
    }
}
