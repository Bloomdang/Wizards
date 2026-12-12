using System;
using UnityEngine;

namespace Wizards
{
    /// <summary>Chỉ số hiện tại của người chơi trong ván, khởi đầu từ GameConfig.</summary>
    public class PlayerStats
    {
        readonly float[] values = new float[Enum.GetValues(typeof(StatId)).Length];

        public PlayerStats(GameConfig config)
        {
            foreach (var entry in config.baseStats) values[(int)entry.stat] = entry.value;
        }

        public float this[StatId stat]
        {
            get => values[(int)stat];
            set => values[(int)stat] = value;
        }

        public int Count(StatId stat) => Mathf.RoundToInt(values[(int)stat]);
    }
}
