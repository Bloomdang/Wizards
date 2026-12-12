using UnityEngine;
using UnityEngine.UIElements;

namespace Wizards
{
    /// <summary>Menu chính, hướng dẫn và bảng tổng kết sau khi thua.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class MainMenuView : MonoBehaviour
    {
        VisualElement root, mainPanel, helpPanel, resultPanel;
        Button soundButton;

        void Start()
        {
            Time.timeScale = 1f;
            root = GetComponent<UIDocument>().rootVisualElement;
            mainPanel = root.Q("mainPanel");
            helpPanel = root.Q("helpPanel");
            resultPanel = root.Q("resultPanel");
            soundButton = root.Q<Button>("soundButton");

            OnClick("playButton", GameManager.StartRun);
            OnClick("againButton", GameManager.StartRun);
            OnClick("helpButton", () => Show(helpPanel));
            OnClick("helpBackButton", () => Show(mainPanel));
            OnClick("resultMenuButton", () => Show(mainPanel));
            OnClick("quitButton", Quit);
            OnClick("soundButton", () =>
            {
                GameAudio.Muted = !GameAudio.Muted;
                RefreshSound();
            });

            RefreshSound();
            float best = RunResult.BestTime;
            root.Q<Label>("recordLabel").text = best > 0f ? $"Kỷ lục: {RunResult.FormatTime(best)}" : "";
            if (RunResult.HasResult) FillResult();
            Show(RunResult.HasResult ? resultPanel : mainPanel);
        }

        void OnClick(string buttonName, System.Action action) => root.Q<Button>(buttonName).clicked += () =>
        {
            GameAudio.Play(Sfx.Click);
            action();
        };

        void Show(VisualElement panel)
        {
            foreach (var item in new[] { mainPanel, helpPanel, resultPanel }) item.EnableInClassList("hidden", item != panel);
        }

        void RefreshSound() => soundButton.text = GameAudio.Muted ? "Âm thanh: tắt" : "Âm thanh: bật";

        void FillResult()
        {
            var list = root.Q("resultList");
            AddRow(list, "Thời gian sống sót", RunResult.FormatTime(RunResult.Time));
            AddRow(list, "Số quái đã diệt", RunResult.Kills.ToString());
            AddRow(list, "Boss đã hạ", RunResult.Bosses.ToString());
            AddRow(list, "Cấp đạt được", RunResult.Level.ToString());
            AddRow(list, "Kỷ lục", RunResult.FormatTime(RunResult.BestTime));

            var skills = root.Q("resultSkills");
            foreach (var (skill, level) in RunResult.Skills)
            {
                var icon = new SkillIcon();
                icon.AddToClassList("result-skill");
                icon.SetSkill(skill);
                var label = new Label($"Lv{level}");
                label.AddToClassList("skill-level");
                label.AddToClassList("outlined");
                icon.Add(label);
                skills.Add(icon);
            }
        }

        static void AddRow(VisualElement parent, string title, string value)
        {
            var row = new VisualElement();
            row.AddToClassList("result-row");
            var name = new Label(title);
            name.AddToClassList("result-name");
            var number = new Label(value);
            number.AddToClassList("result-value");
            row.Add(name);
            row.Add(number);
            parent.Add(row);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
