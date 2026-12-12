using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

namespace Wizards.EditorTools
{
    /// <summary>Vật liệu và các asset dữ liệu cân bằng.</summary>
    public static class AssetFactory
    {
        // ---------------------------------------------------------------- Tiện ích

        /// <summary>Lưu asset. Nếu đã có thì ghi đè nội dung nhưng giữ GUID để không hỏng tham chiếu.</summary>
        public static T Save<T>(T asset, string path) where T : Object
        {
            asset.name = Path.GetFileNameWithoutExtension(path);
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!existing)
            {
                AssetDatabase.CreateAsset(asset, path);
                return asset;
            }
            EditorUtility.CopySerialized(asset, existing);
            EditorUtility.SetDirty(existing);
            Object.DestroyImmediate(asset);
            return existing;
        }

        /// <summary>Gán field [SerializeField] private từ code Editor.</summary>
        public static void Set(Object target, string field, object value)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var info = type.GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (info == null) continue;
                info.SetValue(target, value);
                EditorUtility.SetDirty(target);
                return;
            }
            throw new MissingFieldException(target.GetType().Name, field);
        }

        class MissingFieldException : System.Exception
        {
            public MissingFieldException(string type, string field) : base($"{type} không có field '{field}'") { }
        }

        public static Color Hex(string value)
        {
            ColorUtility.TryParseHtmlString(value, out var color);
            return color;
        }

        // ---------------------------------------------------------------- Vật liệu

        static string materialFolder;

        public static void SetMaterialFolder(string folder) => materialFolder = folder;

        public static Material Lit(string name, string color, float emission = 0f, bool doubleSided = false, Texture texture = null)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var tint = Hex(color);
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Smoothness", 0.12f);
            if (texture) material.SetTexture("_BaseMap", texture);
            if (doubleSided)
            {
                material.SetFloat("_Cull", (float)CullMode.Off);
                material.doubleSidedGI = true;
            }
            if (emission > 0f)
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", tint * emission);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return Save(material, $"{materialFolder}/{name}.mat");
        }

        public static Material Transparent(string name, string color, float alpha, bool additive)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            var tint = Hex(color);
            tint.a = alpha;
            material.SetColor("_BaseColor", tint);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", additive ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetShaderPassEnabled("DepthOnly", false);
            material.SetShaderPassEnabled("ShadowCaster", false);
            material.renderQueue = (int)RenderQueue.Transparent;
            return Save(material, $"{materialFolder}/{name}.mat");
        }

        public static Material Particle(string name) =>
            Save(new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")), $"{materialFolder}/{name}.mat");

        // ---------------------------------------------------------------- Dữ liệu: chỉ tạo khi chưa có, không ghi đè số đã chỉnh

        static T LoadOrCreate<T>(string path, System.Action<T> fill) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            fill(asset);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static EnemyDefinition EnemyData(string folder, string file, string title, string color, Enemy prefab,
            float health, float speed, float damage, float radius, float experience, float knockback, float after, float weight)
        {
            var definition = LoadOrCreate<EnemyDefinition>($"{folder}/Enemies/{file}.asset", e =>
            {
                e.displayName = title;
                e.color = Hex(color);
                e.health = health;
                e.speed = speed;
                e.damage = damage;
                e.radius = radius;
                e.experience = experience;
                e.knockbackTaken = knockback;
                e.appearsAfter = after;
                e.spawnWeight = weight;
            });
            definition.prefab = prefab;
            EditorUtility.SetDirty(definition);
            return definition;
        }

        static SkillDefinition SkillData(string folder, SkillId id, string title, string color, string description) =>
            LoadOrCreate<SkillDefinition>($"{folder}/Skills/{id}.asset", s =>
            {
                s.id = id;
                s.displayName = title;
                s.color = Hex(color);
                s.description = description;
            });

        static UpgradeDefinition UpgradeData(string folder, SkillId group, StatId stat, string title, string description,
            UpgradeOperation operation, float amount, int max, int decimals) =>
            LoadOrCreate<UpgradeDefinition>($"{folder}/Upgrades/{stat}.asset", u =>
            {
                u.group = group;
                u.stat = stat;
                u.displayName = title;
                u.description = description;
                u.operation = operation;
                u.amount = amount;
                u.maxLevel = max;
                u.decimals = decimals;
            });

        public static GameConfig BuildData(string folder, PrefabFactory.Result prefabs)
        {
            const UpgradeOperation add = UpgradeOperation.Add, multiply = UpgradeOperation.Multiply;

            var enemies = new[]
            {
                EnemyData(folder, "Slime", "Slime", "#58c76a", prefabs.Slime, 24, 3.1f, 8, 0.6f, 1, 1f, 0, 10),
                EnemyData(folder, "Runner", "Chuột", "#c98d6b", prefabs.Runner, 15, 5.3f, 6, 0.45f, 1, 1f, 35, 6),
                EnemyData(folder, "Golem", "Golem", "#7d6f9a", prefabs.Golem, 110, 2.1f, 17, 0.95f, 5, 0.45f, 80, 2.5f)
            };
            var boss = EnemyData(folder, "Boss", "Boss", "#8e1a1a", prefabs.Boss, 900, 2.9f, 24, 1.6f, 40, 0.08f, 0, 0);

            var skills = new[]
            {
                SkillData(folder, SkillId.Melee, "Cận chiến", "#ffd84a", ""),
                SkillData(folder, SkillId.FireTrail, "Đường lửa", "#ff7a2e", "Di chuyển để lại vệt lửa sau chân, quái đi qua sẽ bị cháy."),
                SkillData(folder, SkillId.Orbs, "Cầu xoay", "#7fd0ff", "2 quả cầu xoay quanh người, đẩy lùi nhẹ quái chạm phải."),
                SkillData(folder, SkillId.Summon, "Triệu hồi lính", "#9dff9a", "Gọi lính săn con quái gần bạn nhất trong vài giây."),
                SkillData(folder, SkillId.ChainLightning, "Điện chuỗi", "#c79bff", "Tia sét nảy sang quái lân cận, yếu dần sau mỗi lần nảy."),
                SkillData(folder, SkillId.Trait, "Chỉ số", "#e8e2d0", "")
            };

            var upgrades = new[]
            {
                UpgradeData(folder, SkillId.Melee, StatId.MeleeDamage, "Lưỡi chém sắc", "Sát thương cận chiến", multiply, 1.3f, 7, 0),
                UpgradeData(folder, SkillId.Melee, StatId.MeleeCooldown, "Ra đòn nhanh", "Hồi chiêu cận chiến (giây)", multiply, 0.87f, 5, 2),
                UpgradeData(folder, SkillId.Melee, StatId.MeleeRange, "Vươn xa", "Tầm đánh cận chiến", add, 0.45f, 5, 1),
                UpgradeData(folder, SkillId.FireTrail, StatId.FireDuration, "Lửa dai dẳng", "Thời gian đường lửa tồn tại (giây)", add, 0.8f, 5, 1),
                UpgradeData(folder, SkillId.FireTrail, StatId.FireDamage, "Lửa dữ", "Sát thương đốt mỗi giây", multiply, 1.35f, 7, 0),
                UpgradeData(folder, SkillId.Orbs, StatId.OrbCount, "Thêm cầu", "Số lượng cầu xoay", add, 1f, 5, 0),
                UpgradeData(folder, SkillId.Orbs, StatId.OrbDamage, "Cầu nặng", "Sát thương mỗi cầu", multiply, 1.3f, 7, 0),
                UpgradeData(folder, SkillId.Orbs, StatId.OrbRadius, "Quỹ đạo rộng", "Bán kính vòng xoay", add, 0.5f, 4, 1),
                UpgradeData(folder, SkillId.Summon, StatId.SummonCount, "Thêm lính", "Số lính mỗi lần triệu hồi", add, 1f, 4, 0),
                UpgradeData(folder, SkillId.Summon, StatId.SummonDamage, "Vũ khí lính", "Sát thương của lính", multiply, 1.35f, 7, 0),
                UpgradeData(folder, SkillId.Summon, StatId.SummonHealth, "Giáp lính", "Máu của lính", multiply, 1.4f, 5, 0),
                UpgradeData(folder, SkillId.ChainLightning, StatId.ChainDamage, "Điện áp cao", "Sát thương tia sét", multiply, 1.3f, 7, 0),
                UpgradeData(folder, SkillId.ChainLightning, StatId.ChainBounces, "Nảy thêm", "Số quái có thể nảy sang", add, 1f, 6, 0),
                UpgradeData(folder, SkillId.Trait, StatId.Regen, "Hồi phục", "Hồi máu mỗi giây", add, 0.6f, 6, 1),
                UpgradeData(folder, SkillId.Trait, StatId.MoveSpeed, "Nhanh chân", "Tốc độ di chuyển", add, 0.5f, 5, 1),
                UpgradeData(folder, SkillId.Trait, StatId.Defense, "Giáp phép", "Phòng thủ", add, 10f, 6, 0),
                UpgradeData(folder, SkillId.Trait, StatId.PickupRadius, "Nam châm", "Bán kính hút exp", add, 1.2f, 5, 1),
                UpgradeData(folder, SkillId.Trait, StatId.MaxHealth, "Thể lực", "Máu tối đa", add, 25f, 8, 0)
            };

            return LoadOrCreate<GameConfig>($"{folder}/GameConfig.asset", config =>
            {
                config.enemies = enemies;
                config.boss = boss;
                config.skills = skills;
                config.upgrades = upgrades;
                config.baseStats = new[]
                {
                    Stat(StatId.MeleeDamage, 20f), Stat(StatId.MeleeCooldown, 0.38f), Stat(StatId.MeleeRange, 3.4f),
                    Stat(StatId.FireDuration, 2.5f), Stat(StatId.FireDamage, 12f),
                    Stat(StatId.OrbCount, 2f), Stat(StatId.OrbDamage, 13f), Stat(StatId.OrbRadius, 3f),
                    Stat(StatId.SummonCount, 2f), Stat(StatId.SummonDamage, 12f), Stat(StatId.SummonHealth, 45f),
                    Stat(StatId.ChainDamage, 22f), Stat(StatId.ChainBounces, 3f),
                    Stat(StatId.Regen, 0.5f), Stat(StatId.MoveSpeed, 6.6f), Stat(StatId.Defense, 0f),
                    Stat(StatId.PickupRadius, 2.6f), Stat(StatId.MaxHealth, 100f)
                };
            });
        }

        static StatValue Stat(StatId stat, float value) => new() { stat = stat, value = value };

        // ---------------------------------------------------------------- UI và hậu kỳ

        public static PanelSettings BuildPanelSettings(string folder) =>
            LoadOrCreate<PanelSettings>($"{folder}/PanelSettings.asset", settings =>
            {
                settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>($"{folder}/WizardsTheme.tss");
                settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                settings.referenceResolution = new Vector2Int(1280, 720);
                settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                settings.match = 0.5f;
            });

        public static VolumeProfile BuildLookProfile(string path) => BuildProfile(path, profile =>
        {
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.7f);
            bloom.scatter.Override(0.6f);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var vignette = profile.Add<Vignette>();
            vignette.intensity.Override(0.24f);
            vignette.smoothness.Override(0.5f);
            var color = profile.Add<ColorAdjustments>();
            color.contrast.Override(8f);
            color.saturation.Override(8f);
        });

        public static VolumeProfile BuildBlurProfile(string path) => BuildProfile(path, profile =>
        {
            var blur = profile.Add<DepthOfField>();
            blur.mode.Override(DepthOfFieldMode.Gaussian);
            blur.gaussianStart.Override(0f);
            blur.gaussianEnd.Override(0.1f);
            blur.gaussianMaxRadius.Override(1.5f);
        });

        static VolumeProfile BuildProfile(string path, System.Action<VolumeProfile> fill)
        {
            var existing = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (existing) return existing;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            fill(profile);
            foreach (var component in new List<VolumeComponent>(profile.components))
            {
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }
            EditorUtility.SetDirty(profile);
            return profile;
        }
    }
}
