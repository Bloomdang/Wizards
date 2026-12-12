using UnityEngine;

namespace Wizards
{
    /// <summary>Tên layer vật lý, khai báo trong Project Settings > Tags and Layers.</summary>
    public static class Layers
    {
        public const string Obstacle = "Obstacle";
        public const string Player = "Player";
        public const string Enemy = "Enemy";
        public const string Ally = "Ally";
        public const string Pickup = "Pickup";

        public static readonly int ObstacleMask = LayerMask.GetMask(Obstacle);
        public static readonly int EnemyMask = LayerMask.GetMask(Enemy);
        public static readonly int PickupMask = LayerMask.GetMask(Pickup);
        public static readonly int PlayerSideMask = LayerMask.GetMask(Player, Ally);
    }
}
