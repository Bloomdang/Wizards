using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Wizards.EditorTools
{
    /// <summary>Ghép nhân vật và hiệu ứng từ khối 3D mặc định, gắn Collider rồi lưu thành prefab.</summary>
    public static class PrefabFactory
    {
        public class Result
        {
            public GameObject Player, WizardModel;
            public Enemy Slime, Runner, Golem, Boss;
            public Soldier Soldier;
            public ExperienceGem Gem;
            public FadeEffect Slash, LevelUp;
            public LightningBolt Lightning;
            public Telegraph Circle, Line;
            public ParticleSystem Burst;
        }

        static Material red, redDark, gold, wood, purple, white, black, flash, steel, steelDark, soul, orbCore,
            green, greenDark, brown, brownLight, violet, violetDark, eyeGlow, bossRed, bossDark, bone, gem,
            fire, fireCore, slash, blueGlow, warnArea, warnFill, boltGlow, boltCore, particle;

        static PhysicsMaterial slippery;
        static string folder;

        public static Material Bone => bone;
        public static Material Gold => gold;
        public static Material Glow => eyeGlow;

        static readonly float[] Sides = { -1f, 1f };

        public static Result BuildAll(string prefabFolder, string materialFolder)
        {
            folder = prefabFolder;
            CreateMaterials(materialFolder);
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
                WizardModel = BuildMenuWizard()
            };
            result.Player = BuildPlayer(BuildFirePatch(), BuildOrb(), result.Soldier);
            return result;
        }

        static void CreateMaterials(string materialFolder)
        {
            red = AssetFactory.Lit("Red", "#b3271e");
            redDark = AssetFactory.Lit("RedDark", "#7a1714");
            gold = AssetFactory.Lit("Gold", "#e8a93a");
            wood = AssetFactory.Lit("Wood", "#5a3a22");
            purple = AssetFactory.Lit("Purple", "#5a2f8f");
            white = AssetFactory.Lit("White", "#ffffff");
            black = AssetFactory.Lit("Black", "#0d0d12");
            flash = AssetFactory.Lit("HitFlash", "#ffffff", 1.2f);
            steel = AssetFactory.Lit("Steel", "#b9c6cf");
            steelDark = AssetFactory.Lit("SteelDark", "#40505a");
            soul = AssetFactory.Lit("SoulGlow", "#8dffa0", 1.6f);
            orbCore = AssetFactory.Lit("OrbGlow", "#cfeeff", 1.4f);
            green = AssetFactory.Lit("SlimeGreen", "#58c76a");
            greenDark = AssetFactory.Lit("SlimeGreenDark", "#2f8a4a");
            brown = AssetFactory.Lit("MouseBrown", "#c98d6b");
            brownLight = AssetFactory.Lit("MouseBrownLight", "#e8b59a");
            violet = AssetFactory.Lit("GolemViolet", "#7d6f9a");
            violetDark = AssetFactory.Lit("GolemVioletDark", "#5c5275");
            eyeGlow = AssetFactory.Lit("YellowGlow", "#ffd75a", 2.2f);
            bossRed = AssetFactory.Lit("BossRed", "#a3221d");
            bossDark = AssetFactory.Lit("BossDark", "#3a1414");
            bone = AssetFactory.Lit("Bone", "#e9dcb8");
            gem = AssetFactory.Lit("ExperienceGem", "#6cc7ff", 1.8f);

            fire = AssetFactory.Transparent("FireOuter", "#ff8a1e", 0.6f, true);
            fireCore = AssetFactory.Transparent("FireInner", "#ffd75a", 0.8f, true);
            slash = AssetFactory.Transparent("Slash", "#ffd75a", 0.95f, true);
            blueGlow = AssetFactory.Transparent("BlueGlow", "#6cc7ff", 0.35f, true);
            warnArea = AssetFactory.Transparent("WarningArea", "#e61f14", 0.28f, false);
            warnFill = AssetFactory.Transparent("WarningFill", "#ff401a", 0.4f, false);
            boltGlow = AssetFactory.Transparent("LightningGlow", "#965aff", 0.45f, true);
            boltCore = AssetFactory.Transparent("LightningCore", "#ebdcff", 1f, true);
            particle = AssetFactory.Particle("BurstParticle");

            slippery = AssetFactory.Save(new PhysicsMaterial
            {
                dynamicFriction = 0f,
                staticFriction = 0f,
                bounciness = 0f,
                frictionCombine = PhysicsMaterialCombine.Minimum,
                bounceCombine = PhysicsMaterialCombine.Minimum
            }, $"{materialFolder}/Slippery.physicMaterial");
        }

        // ---------------------------------------------------------------- Tiện ích

        static Vector3 V(float x, float y, float z) => new(x, y, z);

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

        static void SetBody(Component target, (Rigidbody body, CapsuleCollider capsule) physics)
        {
            AssetFactory.Set(target, "body", physics.body);
            AssetFactory.Set(target, "capsule", physics.capsule);
        }

        // ---------------------------------------------------------------- Pháp sư: Capsule đỏ, mũ, sách và gậy

        static PlayerView BuildWizard(GameObject root)
        {
            var model = Blocks.Node(root.transform, "Model");
            var body = Blocks.Node(model, "Body");
            Blocks.Capsule(body, red, V(0f, 0.2f, 0f), 0.46f, 1.45f);
            Blocks.Cylinder(body, gold, V(0f, 0.68f, 0f), 0.49f, 0.1f);
            Blocks.Sphere(body, black, V(0f, 1.26f, 0.2f), 0.3f);
            foreach (float side in Sides) Blocks.Sphere(body, eyeGlow, V(side * 0.11f, 1.3f, 0.47f), 0.055f);
            Blocks.Cylinder(body, redDark, V(0f, 1.52f, 0f), 0.55f, 0.07f);
            Blocks.Capsule(body, redDark, V(0f, 1.45f, 0f), 0.27f, 0.75f, V(-12f, 0f, 0f));
            Blocks.Cube(body, purple, V(-0.34f, 0.85f, 0.5f), V(0.42f, 0.46f, 0.13f), V(-17f, 0f, 0f));

            var idle = Blocks.Node(body, "IdleStaff");
            Blocks.Cylinder(idle, wood, V(0.58f, 0.1f, 0.2f), 0.05f, 1.7f);
            Blocks.Sphere(idle, eyeGlow, V(0.58f, 1.9f, 0.2f), 0.17f);

            var swing = Blocks.Node(body, "SwingStaff", V(0f, 0.9f, 0f));
            Blocks.Cube(swing, redDark, V(0f, 0f, 0.45f), V(0.19f, 0.2f, 0.46f));
            Blocks.Cube(swing, wood, V(0f, 0.02f, 1.12f), V(0.09f, 0.09f, 1.3f));
            Blocks.Sphere(swing, eyeGlow, V(0f, 0.02f, 1.78f), 0.17f);

            var legs = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                legs[i] = Blocks.Node(model, i == 0 ? "LeftLeg" : "RightLeg", V(Sides[i] * 0.2f, 0.4f, 0f));
                Blocks.Cube(legs[i], wood, V(0f, -0.2f, 0f), V(0.2f, 0.4f, 0.28f));
            }

            var view = root.AddComponent<PlayerView>();
            AssetFactory.Set(view, "model", model);
            AssetFactory.Set(view, "body", body);
            AssetFactory.Set(view, "leftLeg", legs[0]);
            AssetFactory.Set(view, "rightLeg", legs[1]);
            AssetFactory.Set(view, "idleStaff", idle.gameObject);
            AssetFactory.Set(view, "swingPivot", swing);
            AssetFactory.Set(view, "flash", AddFlash(root, model));
            swing.gameObject.SetActive(false);
            return view;
        }

        static GameObject BuildMenuWizard()
        {
            var root = new GameObject("MenuWizard");
            BuildWizard(root);
            return SavePrefab(root, "MenuWizard");
        }

        static GameObject BuildPlayer(FirePatch patch, Orb orb, Soldier soldier)
        {
            var root = new GameObject("Player") { tag = "Player" };
            // Đi xuyên qua quái và lính để không bị kẹt giữa đám đông; vẫn bị đá và tường chặn.
            var physics = Blocks.AddCharacterBody(root, Layers.Player, slippery, 0.5f, 2f, 5f, Layers.Enemy, Layers.Ally);
            var view = BuildWizard(root);
            var orbPath = Blocks.Ring(root.transform, "OrbPath", blueGlow, V(0f, 0.08f, 0f), 30, 0.03f);

            var controller = root.AddComponent<PlayerController>();
            SetBody(controller, physics);
            AssetFactory.Set(controller, "view", view);
            var melee = root.AddComponent<MeleeSkill>();
            var fireTrail = root.AddComponent<FireTrailSkill>();
            AssetFactory.Set(fireTrail, "patchPrefab", patch);
            var orbs = root.AddComponent<OrbitOrbsSkill>();
            AssetFactory.Set(orbs, "orbPrefab", orb);
            AssetFactory.Set(orbs, "pathRing", orbPath);
            var summon = root.AddComponent<SummonSkill>();
            AssetFactory.Set(summon, "soldierPrefab", soldier);
            var chain = root.AddComponent<ChainLightningSkill>();
            AssetFactory.Set(root.AddComponent<PlayerProgression>(), "skills", new Skill[] { melee, fireTrail, orbs, summon, chain });
            return SavePrefab(root, "Player");
        }

        // ---------------------------------------------------------------- Quái

        static (Transform model, Transform body, CreatureView view) StartCreature(GameObject root)
        {
            var model = Blocks.Node(root.transform, "Model");
            var body = Blocks.Node(model, "Body");
            var view = model.gameObject.AddComponent<CreatureView>();
            AssetFactory.Set(view, "body", body);
            AssetFactory.Set(view, "limbs", new Transform[0]);
            return (model, body, view);
        }

        static T FinishEnemy<T>(GameObject root, Transform model, CreatureView view, float radius, float height, float mass) where T : Enemy
        {
            var burn = Blocks.Node(root.transform, "BurnEffect");
            float size = Mathf.Max(1f, radius);
            for (int i = 0; i < 3; i++)
                Blocks.Capsule(burn, i % 2 == 0 ? fireCore : fire, Quaternion.Euler(0f, i * 120f, 0f) * V(0f, radius * 0.7f, radius * 0.6f), 0.15f * size, 0.6f * size);
            burn.gameObject.SetActive(false);

            var physics = Blocks.AddCharacterBody(root, Layers.Enemy, slippery, radius, height, mass, Layers.Player, Layers.Ally);
            var enemy = root.AddComponent<T>();
            SetBody(enemy, physics);
            AssetFactory.Set(enemy, "view", view);
            AssetFactory.Set(enemy, "flash", AddFlash(root, model));
            AssetFactory.Set(enemy, "burnEffect", burn.gameObject);
            return enemy;
        }

        static Enemy BuildSlime()
        {
            var root = new GameObject("Slime");
            var (model, body, view) = StartCreature(root);
            Blocks.Sphere(body, green, V(0f, 0.5f, 0f), V(0.62f, 0.52f, 0.62f));
            Blocks.Sphere(body, greenDark, V(0f, 0.2f, 0f), V(0.5f, 0.22f, 0.5f));
            foreach (float side in Sides)
            {
                Blocks.Sphere(body, white, V(side * 0.22f, 0.64f, 0.48f), 0.12f);
                Blocks.Sphere(body, black, V(side * 0.21f, 0.64f, 0.57f), 0.06f);
            }
            AssetFactory.Set(view, "squash", 0.12f);
            AssetFactory.Set(view, "bobHeight", 0f);
            FinishEnemy<Enemy>(root, model, view, 0.6f, 2f, 1f);
            return SavePrefab<Enemy>(root, "Slime");
        }

        static Enemy BuildRunner()
        {
            var root = new GameObject("Runner");
            var (model, body, view) = StartCreature(root);
            Blocks.Capsule(body, brown, V(0f, 0.4f, -0.6f), 0.3f, 1.2f, V(90f, 0f, 0f));
            Blocks.Sphere(body, red, V(0f, 0.4f, 0.62f), 0.07f);
            Blocks.Cube(body, brownLight, V(0f, 0.4f, -0.85f), V(0.06f, 0.06f, 0.6f));
            var limbs = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                Blocks.Sphere(body, brownLight, V(Sides[i] * 0.2f, 0.7f, 0.22f), V(0.15f, 0.17f, 0.05f));
                Blocks.Sphere(body, black, V(Sides[i] * 0.13f, 0.52f, 0.5f), 0.05f);
                limbs[i] = Blocks.Node(model, i == 0 ? "LeftLeg" : "RightLeg", V(Sides[i] * 0.18f, 0.22f, 0f));
                Blocks.Cube(limbs[i], brownLight, V(0f, -0.11f, 0f), V(0.1f, 0.22f, 0.16f));
            }
            AssetFactory.Set(view, "limbs", limbs);
            AssetFactory.Set(view, "limbAngle", 45f);
            AssetFactory.Set(view, "bobHeight", 0.1f);
            FinishEnemy<Enemy>(root, model, view, 0.45f, 2f, 0.7f);
            return SavePrefab<Enemy>(root, "Runner");
        }

        static Enemy BuildGolem()
        {
            var root = new GameObject("Golem");
            var (model, body, view) = StartCreature(root);
            Blocks.Cube(body, violet, V(0f, 1.12f, 0f), V(1.35f, 1f, 0.95f));
            Blocks.Cube(body, violetDark, V(0f, 1.85f, 0.1f), V(0.62f, 0.5f, 0.56f));
            Blocks.Sphere(body, eyeGlow, V(0f, 1.15f, 0.48f), 0.15f);
            var legs = new Transform[2];
            var arms = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                Blocks.Sphere(body, eyeGlow, V(Sides[i] * 0.17f, 1.88f, 0.38f), 0.07f);
                legs[i] = Blocks.Node(model, i == 0 ? "LeftLeg" : "RightLeg", V(Sides[i] * 0.36f, 0.62f, 0f));
                Blocks.Cube(legs[i], violetDark, V(0f, -0.31f, 0f), V(0.42f, 0.62f, 0.46f));
                arms[i] = Blocks.Node(model, i == 0 ? "LeftArm" : "RightArm", V(Sides[i] * 0.9f, 1.5f, 0f));
                Blocks.Capsule(arms[i], violetDark, V(0f, -1.1f, 0f), 0.22f, 1.25f);
            }
            AssetFactory.Set(view, "limbs", new[] { legs[0], legs[1], arms[1], arms[0] });
            FinishEnemy<Enemy>(root, model, view, 0.95f, 2.4f, 6f);
            return SavePrefab<Enemy>(root, "Golem");
        }

        static Enemy BuildBoss()
        {
            var root = new GameObject("Boss");
            var (model, body, view) = StartCreature(root);
            Blocks.Cube(body, bossRed, V(0f, 2f, 0f), V(2.3f, 1.8f, 1.6f));
            Blocks.Cylinder(body, gold, V(0f, 1.05f, 0f), 1.15f, 0.25f);
            Blocks.Sphere(body, bossRed, V(0f, 3.2f, 0.2f), 0.68f);
            var arms = Blocks.Node(body, "Arms", V(0f, 2.5f, 0f));
            var limbs = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                float side = Sides[i];
                Blocks.Capsule(body, bone, V(side * 0.45f, 3.5f, 0.1f), 0.16f, 1f, V(0f, 0f, -side * 31f));
                Blocks.Sphere(body, eyeGlow, V(side * 0.26f, 3.3f, 0.8f), 0.11f);
                Blocks.Sphere(arms, bossDark, V(side * 1.45f, 0f, 0f), 0.58f);
                Blocks.Capsule(arms, bossRed, V(side * 1.6f, -1.3f, 0.95f), 0.32f, 1.7f, V(-35f, 0f, 0f));
                Blocks.Sphere(arms, bossDark, V(side * 1.6f, -1.3f, 1f), 0.46f);
                limbs[i] = Blocks.Node(model, i == 0 ? "LeftLeg" : "RightLeg", V(side * 0.6f, 1.1f, 0f));
                Blocks.Cube(limbs[i], bossDark, V(0f, -0.55f, 0f), V(0.72f, 1.1f, 0.8f));
            }
            AssetFactory.Set(view, "limbs", limbs);
            AssetFactory.Set(view, "strideRate", 2f);
            AssetFactory.Set(view, "appearTime", 1f);
            AssetFactory.Set(FinishEnemy<BossEnemy>(root, model, view, 1.6f, 4f, 500f), "armsPivot", arms);
            return SavePrefab<Enemy>(root, "Boss");
        }

        static Soldier BuildSoldier()
        {
            var root = new GameObject("Soldier");
            var (model, body, view) = StartCreature(root);
            Blocks.Capsule(body, steel, V(0f, 0.25f, 0f), 0.25f, 0.9f);
            Blocks.Sphere(body, steel, V(0f, 1.15f, 0f), 0.22f);
            Blocks.Cube(body, soul, V(0f, 1.15f, 0.19f), V(0.3f, 0.07f, 0.1f));
            Blocks.Cube(body, greenDark, V(-0.34f, 0.65f, 0.2f), V(0.08f, 0.5f, 0.4f));
            var weapon = Blocks.Node(body, "Weapon", V(0.34f, 0.75f, 0.1f));
            Blocks.Cube(weapon, soul, V(0f, 0f, 0.4f), V(0.07f, 0.07f, 0.8f));
            var limbs = new Transform[2];
            for (int i = 0; i < 2; i++)
            {
                limbs[i] = Blocks.Node(model, i == 0 ? "LeftLeg" : "RightLeg", V(Sides[i] * 0.13f, 0.34f, 0f));
                Blocks.Cube(limbs[i], steelDark, V(0f, -0.17f, 0f), V(0.14f, 0.34f, 0.16f));
            }
            AssetFactory.Set(view, "limbs", limbs);
            AssetFactory.Set(view, "limbAngle", 35f);

            var physics = Blocks.AddCharacterBody(root, Layers.Ally, slippery, 0.4f, 1.6f, 1f, Layers.Player, Layers.Enemy);
            var soldier = root.AddComponent<Soldier>();
            SetBody(soldier, physics);
            AssetFactory.Set(soldier, "view", view);
            AssetFactory.Set(soldier, "weapon", weapon);
            AssetFactory.Set(soldier, "flash", AddFlash(root, model));
            return SavePrefab<Soldier>(root, "Soldier");
        }

        // ---------------------------------------------------------------- Vật phẩm và hiệu ứng

        static ExperienceGem BuildGem()
        {
            var root = new GameObject("ExperienceGem") { layer = Blocks.Layer(Layers.Pickup) };
            Blocks.Cube(root.transform, gem, Vector3.zero, Vector3.one * 0.25f);
            Blocks.AddTrigger(root, 0.2f);
            root.AddComponent<ExperienceGem>();
            return SavePrefab<ExperienceGem>(root, "ExperienceGem");
        }

        static FirePatch BuildFirePatch()
        {
            var root = new GameObject("FirePatch");
            Blocks.Cylinder(root.transform, fire, V(0f, 0.03f, 0f), 0.95f, 0.02f);
            var flames = new List<Transform>();
            for (int i = 0; i < 3; i++)
                flames.Add(Blocks.Capsule(root.transform, fire, Quaternion.Euler(0f, i * 120f, 0f) * V(0f, 0f, 0.4f), 0.2f, 0.65f + i * 0.18f).transform);
            flames.Add(Blocks.Capsule(root.transform, fireCore, Vector3.zero, 0.16f, 0.9f).transform);

            var area = root.AddComponent<SphereCollider>();
            area.isTrigger = true;
            area.radius = 0.95f;
            area.center = Vector3.up * 0.8f;
            var patch = root.AddComponent<FirePatch>();
            AssetFactory.Set(patch, "area", area);
            AssetFactory.Set(patch, "flames", flames.ToArray());
            return SavePrefab<FirePatch>(root, "FirePatch");
        }

        static Orb BuildOrb()
        {
            var root = new GameObject("Orb");
            Blocks.Sphere(root.transform, orbCore, Vector3.zero, 0.4f);
            Blocks.Sphere(root.transform, blueGlow, Vector3.zero, 0.55f);
            Blocks.AddTrigger(root, 0.5f);
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            var trail = root.AddComponent<TrailRenderer>();
            trail.time = 0.3f;
            trail.startWidth = 0.6f;
            trail.endWidth = 0f;
            trail.sharedMaterial = blueGlow;
            trail.shadowCastingMode = ShadowCastingMode.Off;
            root.AddComponent<Orb>();
            return SavePrefab<Orb>(root, "Orb");
        }

        static FadeEffect BuildSlash()
        {
            var root = new GameObject("Slash");
            const int count = 11;
            for (int i = 0; i < count; i++)
            {
                float t = i / (count - 1f);
                float angle = Mathf.Lerp(-63f, 63f, t), length = 0.08f + Mathf.Sin(t * Mathf.PI) * 0.4f;
                Blocks.Cube(root.transform, slash, Quaternion.Euler(0f, angle, 0f) * V(0f, 0f, 1f - length * 0.5f), V(0.2f, 0.03f, length), V(0f, angle, 0f));
            }
            var effect = root.AddComponent<FadeEffect>();
            AssetFactory.Set(effect, "renderers", root.GetComponentsInChildren<Renderer>());
            AssetFactory.Set(effect, "startScale", V(0.82f, 1f, 0.82f));
            AssetFactory.Set(effect, "spin", 50f);
            return SavePrefab<FadeEffect>(root, "Slash");
        }

        static FadeEffect BuildLevelUp()
        {
            var root = new GameObject("LevelUpEffect");
            Blocks.Ring(root.transform, "Ring", slash, Vector3.zero, 24, 0.06f);
            Blocks.Cylinder(root.transform, fireCore, Vector3.zero, 0.3f, 6f);
            var effect = root.AddComponent<FadeEffect>();
            AssetFactory.Set(effect, "renderers", root.GetComponentsInChildren<Renderer>());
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
                var line = Blocks.Node(root.transform, material.name).gameObject.AddComponent<LineRenderer>();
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
            var area = Blocks.Node(root.transform, "Area");
            Blocks.Cylinder(area, warnArea, Vector3.zero, 1f, 0.01f);
            var fill = Blocks.Node(area, "Fill", V(0f, 0.03f, 0f));
            Blocks.Cylinder(fill, warnFill, Vector3.zero, 1f, 0.01f);
            return FinishWarning(root, area, fill, false, "CircleWarning");
        }

        static Telegraph BuildLineWarning()
        {
            var root = new GameObject("LineWarning");
            var area = Blocks.Node(root.transform, "Area");
            Blocks.Cube(area, warnArea, V(0f, 0f, 0.5f), V(1f, 0.01f, 1f));
            var fill = Blocks.Node(area, "Fill", V(0f, 0.03f, 0f));
            Blocks.Cube(fill, warnFill, V(0f, 0f, 0.5f), V(1f, 0.01f, 1f));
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
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
            var renderer = root.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            renderer.sharedMaterial = particle;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return SavePrefab<ParticleSystem>(root, "BurstParticles");
        }
    }
}
