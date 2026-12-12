using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Wizards
{
    /// <summary>
    /// Lên cấp: chữ LEVEL UP trên đầu nhân vật, rồi hiện dần màn chọn thẻ trên nền mờ.
    /// Thẻ bị khóa cho tới khi hiện xong VÀ người chơi đã ngừng click, để không chọn nhầm.
    /// </summary>
    [DefaultExecutionOrder(110)]
    [RequireComponent(typeof(UIDocument))]
    public class LevelUpView : MonoBehaviour
    {
        const string Hidden = "hidden";

        [SerializeField] Volume blurVolume;
        [SerializeField] float textHeight = 3.1f;

        GameManager game;
        Camera mainCamera;
        VisualElement overlay, cardRow;
        Label text, subtitle;
        float elapsed;
        float lastClick;
        bool showing;
        bool ready;

        void Start()
        {
            game = GameManager.Instance;
            mainCamera = Camera.main;
            var root = GetComponent<UIDocument>().rootVisualElement;
            overlay = root.Q("levelUpOverlay");
            cardRow = root.Q("cardRow");
            text = root.Q<Label>("levelUpText");
            subtitle = root.Q<Label>("levelUpSubtitle");
            game.Progression.LevelUpStarted += Show;
            game.StateChanged += OnStateChanged;
            Hide();
        }

        void OnDestroy()
        {
            if (!game) return;
            game.Progression.LevelUpStarted -= Show;
            game.StateChanged -= OnStateChanged;
        }

        void OnStateChanged(GameState state)
        {
            if (state != GameState.LevelUp) Hide();
        }

        void Show()
        {
            showing = true;
            elapsed = 0f;
            subtitle.text = $"Cấp {game.Progression.Level}. Chọn 1 trong 3 thẻ";
            cardRow.Clear();
            var offers = game.Progression.Offers;
            for (int i = 0; i < offers.Count; i++) cardRow.Add(CreateCard(offers[i], i));
            SetReady(false);
            overlay.style.opacity = 0f;
            overlay.AddToClassList(Hidden);
            text.RemoveFromClassList(Hidden);
            blurVolume.weight = 0f;
        }

        void Hide()
        {
            showing = false;
            ready = false;
            overlay.AddToClassList(Hidden);
            text.AddToClassList(Hidden);
            blurVolume.weight = 0f;
        }

        void LateUpdate()
        {
            if (!showing) return;
            var config = game.Config;
            elapsed += Time.unscaledDeltaTime;
            if (!ready && Mouse.current != null && Mouse.current.leftButton.isPressed) lastClick = Time.unscaledTime;

            float fade = Mathf.SmoothStep(0f, 1f, (elapsed - config.levelUpTextTime) / config.levelUpFadeTime);
            text.style.opacity = 1f - fade;
            text.EnableInClassList(Hidden, fade >= 1f);
            if (text.panel != null)
            {
                var point = RuntimePanelUtils.CameraTransformWorldToPanel(text.panel, game.Player.Position + Vector3.up * textHeight, mainCamera);
                text.style.left = point.x;
                text.style.top = point.y - 18f * Mathf.Clamp01(elapsed / config.levelUpTextTime);
                text.style.scale = new Scale(Vector3.one * Mathf.SmoothStep(0.45f, 1f, elapsed / 0.25f));
            }
            overlay.EnableInClassList(Hidden, fade <= 0f);
            overlay.style.opacity = fade;
            blurVolume.weight = fade;

            if (!ready && fade >= 1f && Time.unscaledTime - lastClick > config.levelUpClickGuard) SetReady(true);
            if (ready) ReadNumberKeys();
        }

        void ReadNumberKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame) Choose(0);
            else if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame) Choose(1);
            else if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame) Choose(2);
        }

        void SetReady(bool value)
        {
            ready = value;
            foreach (var card in cardRow.Children()) card.SetEnabled(value);
        }

        void Choose(int index)
        {
            if (ready) game.Progression.Choose(index);
        }

        Button CreateCard(UpgradeOffer offer, int index)
        {
            var config = game.Config;
            var progression = game.Progression;
            var skill = offer.NewSkill ? offer.NewSkill : config.GetSkill(offer.Upgrade ? offer.Upgrade.group : SkillId.Trait);

            var card = new Button(() => Choose(index));
            card.AddToClassList("card");
            card.focusable = false;
            card.style.borderTopColor = card.style.borderRightColor = card.style.borderBottomColor = card.style.borderLeftColor = skill.color;

            var icon = new SkillIcon();
            icon.AddToClassList("card-icon");
            icon.SetSkill(skill);
            card.Add(icon);

            var group = AddLabel(card, offer.NewSkill ? "Kỹ năng mới" : skill.displayName, "card-group");
            group.style.color = skill.color;
            if (offer.NewSkill)
            {
                AddLabel(card, skill.displayName, "card-name");
                AddLabel(card, skill.description, "card-description");
                AddLabel(card, $"Ô tầm xa {progression.RangedCount + 1}/{config.maxRangedSkills}", "card-progress");
            }
            else if (offer.Upgrade)
            {
                var upgrade = offer.Upgrade;
                float value = game.Player.Stats[upgrade.stat];
                AddLabel(card, upgrade.displayName, "card-name");
                AddLabel(card, upgrade.description, "card-description");
                AddLabel(card, $"{upgrade.Format(value)} > {upgrade.Format(upgrade.Apply(value))}", "card-value");
                AddLabel(card, $"Bậc {progression.UpgradeLevel(upgrade) + 1}/{upgrade.maxLevel}", "card-progress");
            }
            else
            {
                AddLabel(card, "Hồi đầy máu", "card-name");
                AddLabel(card, "Mọi nâng cấp đã đạt cấp tối đa.", "card-description");
            }
            AddLabel(card, $"Phím {index + 1}", "card-key");
            return card;
        }

        static Label AddLabel(VisualElement parent, string content, string className)
        {
            var label = new Label(content) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(className);
            parent.Add(label);
            return label;
        }
    }
}
