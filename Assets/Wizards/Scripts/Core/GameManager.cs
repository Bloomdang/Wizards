using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Wizards
{
    /// <summary>Nơi duy nhất giữ trạng thái ván chơi. Các hệ thống khác đọc State hoặc nghe StateChanged.</summary>
    [DefaultExecutionOrder(-100)]
    public class GameManager : MonoBehaviour
    {
        public const string MenuScene = "MainMenu";
        public const string GameScene = "Game";

        public static GameManager Instance { get; private set; }

        [SerializeField] GameConfig config;
        [SerializeField] MapGrid map;
        [SerializeField] PlayerController player;
        [SerializeField] PlayerProgression progression;
        [SerializeField] EnemyManager enemies;
        [SerializeField] GemManager gems;
        [SerializeField] Effects effects;
        [SerializeField] float gameOverDelay = 1.4f;

        public GameConfig Config => config;
        public MapGrid Map => map;
        public PlayerController Player => player;
        public PlayerProgression Progression => progression;
        public EnemyManager Enemies => enemies;
        public GemManager Gems => gems;
        public Effects Effects => effects;

        public GameState State { get; private set; } = GameState.Playing;
        public bool IsPlaying => State == GameState.Playing;
        public float Elapsed { get; private set; }
        public int Kills { get; private set; }
        public int BossesKilled { get; private set; }

        public event Action<GameState> StateChanged;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            RunResult.Clear();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        void Update()
        {
            if (IsPlaying) Elapsed += Time.deltaTime;

            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame) TogglePause();
            if (keyboard.mKey.wasPressedThisFrame) GameAudio.Muted = !GameAudio.Muted;
        }

#if !UNITY_EDITOR
        void OnApplicationFocus(bool focused)
        {
            if (!focused && IsPlaying) SetState(GameState.Paused);
        }
#endif

        public void SetState(GameState state)
        {
            if (State == GameState.GameOver || State == state) return;
            State = state;
            Time.timeScale = state == GameState.Playing ? 1f : 0f;
            StateChanged?.Invoke(state);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) SetState(GameState.Paused);
            else if (State == GameState.Paused) SetState(GameState.Playing);
        }

        public void RegisterKill(bool boss)
        {
            Kills++;
            if (boss) BossesKilled++;
        }

        public void PlayerDied()
        {
            if (State == GameState.GameOver) return;
            RunResult.Record(this);
            SetState(GameState.GameOver);
            GameAudio.Play(Sfx.GameOver);
            StartCoroutine(ReturnToMenu());
        }

        IEnumerator ReturnToMenu()
        {
            yield return new WaitForSecondsRealtime(gameOverDelay);
            SceneManager.LoadScene(MenuScene);
        }

        public static void StartRun() => SceneManager.LoadScene(GameScene);

        public static void GoToMenu()
        {
            RunResult.Clear();
            SceneManager.LoadScene(MenuScene);
        }
    }
}
