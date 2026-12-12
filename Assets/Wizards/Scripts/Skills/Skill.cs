using UnityEngine;

namespace Wizards
{
    /// <summary>Lớp gốc của mọi kỹ năng. Thêm kỹ năng mới: kế thừa lớp này và viết Tick.</summary>
    public abstract class Skill : MonoBehaviour
    {
        protected GameManager Game { get; private set; }
        protected GameConfig Config => Game.Config;
        protected PlayerController Player => Game.Player;
        protected PlayerStats Stats => Game.Player.Stats;

        public abstract SkillId Id { get; }
        public bool Unlocked { get; private set; }
        public virtual float CooldownRemaining => 0f;
        public virtual float CooldownDuration => 0f;

        protected virtual void Awake() => Game = GameManager.Instance;

        public void Unlock()
        {
            Unlocked = true;
            OnUnlocked();
        }

        protected virtual void OnUnlocked() { }
        protected abstract void Tick(float deltaTime);

        void Update()
        {
            if (Unlocked && Game.IsPlaying) Tick(Time.deltaTime);
        }
    }
}
