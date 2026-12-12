using UnityEngine;
using UnityEngine.UIElements;

namespace Wizards
{
    [RequireComponent(typeof(UIDocument))]
    public class PauseView : MonoBehaviour
    {
        GameManager game;
        VisualElement overlay;
        Button soundButton;

        void Start()
        {
            game = GameManager.Instance;
            var root = GetComponent<UIDocument>().rootVisualElement;
            overlay = root.Q("pauseOverlay");
            soundButton = overlay.Q<Button>("soundButton");
            overlay.Q<Button>("resumeButton").clicked += game.TogglePause;
            overlay.Q<Button>("restartButton").clicked += GameManager.StartRun;
            overlay.Q<Button>("menuButton").clicked += GameManager.GoToMenu;
            soundButton.clicked += () =>
            {
                GameAudio.Muted = !GameAudio.Muted;
                RefreshSound();
            };
            game.StateChanged += OnStateChanged;
        }

        void OnDestroy()
        {
            if (game) game.StateChanged -= OnStateChanged;
        }

        void OnStateChanged(GameState state)
        {
            overlay.EnableInClassList("hidden", state != GameState.Paused);
            RefreshSound();
        }

        void RefreshSound() => soundButton.text = GameAudio.Muted ? "Âm thanh: tắt" : "Âm thanh: bật";
    }
}
