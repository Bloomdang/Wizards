using UnityEngine;
using UnityEngine.UIElements;

namespace Wizards
{
    /// <summary>Ô tròn vẽ biểu tượng kỹ năng và phần che hồi chiêu. Đặt kích thước bằng USS.</summary>
    public class SkillIcon : VisualElement
    {
        static readonly Color Empty = new(1f, 1f, 1f, 0.28f);

        SkillId id;
        Color color = Empty;
        bool hasSkill;
        float cooldown;

        public SkillIcon()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void SetSkill(SkillDefinition skill)
        {
            hasSkill = skill;
            if (hasSkill)
            {
                id = skill.id;
                color = skill.color;
            }
            MarkDirtyRepaint();
        }

        /// <summary>0 = sẵn sàng, 1 = vừa dùng.</summary>
        public void SetCooldown(float fraction)
        {
            fraction = Mathf.Clamp01(fraction);
            if (Mathf.Approximately(cooldown, fraction)) return;
            cooldown = fraction;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            var rect = contentRect;
            float radius = Mathf.Min(rect.width, rect.height) * 0.5f - 2f;
            if (radius < 2f) return;
            var painter = context.painter2D;
            var centre = rect.center;

            painter.fillColor = new Color(0.05f, 0.05f, 0.07f, 0.88f);
            Circle(painter, centre, radius);
            painter.Fill();
            if (hasSkill) DrawGlyph(painter, centre, radius * 0.055f);
            if (cooldown > 0f)
            {
                painter.fillColor = new Color(0f, 0f, 0f, 0.62f);
                painter.BeginPath();
                painter.MoveTo(centre);
                painter.Arc(centre, radius - 1f, Angle.Degrees(-90f), Angle.Degrees(-90f + 359.9f * cooldown));
                painter.ClosePath();
                painter.Fill();
            }
            painter.strokeColor = color;
            painter.lineWidth = 2.5f;
            Circle(painter, centre, radius);
            painter.Stroke();
        }

        static void Circle(Painter2D painter, Vector2 centre, float radius)
        {
            painter.BeginPath();
            painter.Arc(centre, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            painter.ClosePath();
        }

        /// <summary>Tọa độ biểu tượng nằm trong khoảng -10 tới 10, trục y hướng xuống.</summary>
        void DrawGlyph(Painter2D painter, Vector2 centre, float scale)
        {
            Vector2 P(float x, float y) => centre + new Vector2(x, y) * scale;

            painter.fillColor = color;
            painter.strokeColor = color;
            painter.lineWidth = 1.8f * scale;
            painter.lineJoin = LineJoin.Round;
            painter.BeginPath();
            switch (id)
            {
                case SkillId.Melee:
                    painter.MoveTo(P(-1.4f, -6f));
                    painter.BezierCurveTo(P(3f, -6f), P(7f, 0f), P(5f, 6f));
                    painter.QuadraticCurveTo(P(4f, 0f), P(-1.4f, -6f));
                    painter.Fill();
                    break;
                case SkillId.FireTrail:
                    painter.MoveTo(P(0f, -8f));
                    painter.BezierCurveTo(P(7f, -2f), P(7f, 7f), P(0f, 7f));
                    painter.BezierCurveTo(P(-7f, 7f), P(-6f, 0f), P(-3f, -2f));
                    painter.QuadraticCurveTo(P(-1f, 0f), P(0f, -8f));
                    painter.Fill();
                    break;
                case SkillId.Orbs:
                    Circle(painter, centre, 6f * scale);
                    painter.Stroke();
                    Circle(painter, P(5f, 3.4f), 3f * scale);
                    painter.Fill();
                    Circle(painter, P(-5f, -3.4f), 3f * scale);
                    painter.Fill();
                    break;
                case SkillId.Summon:
                    Circle(painter, P(0f, -4f), 3.2f * scale);
                    painter.Fill();
                    Polygon(painter, P(-5f, 7f), P(-4f, 1f), P(4f, 1f), P(5f, 7f));
                    painter.Fill();
                    break;
                case SkillId.ChainLightning:
                    Polygon(painter, P(2f, -8f), P(-5f, 1f), P(0f, 1f), P(-2f, 8f), P(5f, -2f), P(0f, -2f));
                    painter.Fill();
                    break;
                default:
                    Polygon(painter, P(0f, -7f), P(6f, -4f), P(5f, 3f), P(0f, 8f), P(-5f, 3f), P(-6f, -4f));
                    painter.Stroke();
                    break;
            }
        }

        static void Polygon(Painter2D painter, params Vector2[] points)
        {
            painter.BeginPath();
            painter.MoveTo(points[0]);
            for (int i = 1; i < points.Length; i++) painter.LineTo(points[i]);
            painter.ClosePath();
        }
    }
}
