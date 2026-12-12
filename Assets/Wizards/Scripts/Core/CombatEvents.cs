using System;
using UnityEngine;

namespace Wizards
{
    /// <summary>Cầu nối gameplay sang UI: gameplay phát sự kiện, UI tự vẽ.</summary>
    public static class CombatEvents
    {
        public static event Action<Vector3, string, Color, float> NumberShown;
        public static event Action<string> BannerShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            NumberShown = null;
            BannerShown = null;
        }

        public static void ShowNumber(Vector3 position, float amount, Color color, float scale = 1f, string prefix = "") =>
            NumberShown?.Invoke(position, prefix + Mathf.Max(1, Mathf.RoundToInt(amount)), color, scale);

        public static void ShowBanner(string message) => BannerShown?.Invoke(message);
    }
}
