using System.Collections.Generic;
using UnityEngine;

namespace Wizards
{
    /// <summary>Kết quả ván vừa chơi, chuyển từ scene Game sang scene MainMenu.</summary>
    public static class RunResult
    {
        const string BestTimeKey = "wizards.bestTime";

        public static bool HasResult { get; private set; }
        public static float Time { get; private set; }
        public static int Kills { get; private set; }
        public static int Bosses { get; private set; }
        public static int Level { get; private set; }
        public static readonly List<(SkillDefinition skill, int level)> Skills = new();

        public static float BestTime => PlayerPrefs.GetFloat(BestTimeKey, 0f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Clear();

        public static void Clear()
        {
            HasResult = false;
            Skills.Clear();
        }

        public static void Record(GameManager game)
        {
            HasResult = true;
            Time = game.Elapsed;
            Kills = game.Kills;
            Bosses = game.BossesKilled;
            Level = game.Progression.Level;
            Skills.Clear();
            foreach (var skill in game.Progression.OwnedSkills)
                Skills.Add((skill, game.Progression.SkillLevel(skill.id)));
            if (Time > BestTime)
            {
                PlayerPrefs.SetFloat(BestTimeKey, Time);
                PlayerPrefs.Save();
            }
        }

        public static string FormatTime(float seconds) => $"{(int)seconds / 60:00}:{(int)seconds % 60:00}";
    }
}
