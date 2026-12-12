namespace Wizards
{
    public enum GameState { Playing, LevelUp, Paused, GameOver }

    public enum SkillId { Melee, FireTrail, Orbs, Summon, ChainLightning, Trait }

    public enum StatId
    {
        MeleeDamage, MeleeCooldown, MeleeRange,
        FireDuration, FireDamage,
        OrbCount, OrbDamage, OrbRadius,
        SummonCount, SummonDamage, SummonHealth,
        ChainDamage, ChainBounces,
        Regen, MoveSpeed, Defense, PickupRadius, MaxHealth
    }
}
