using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Wizards
{
    /// <summary>Một element duy nhất vẽ mọi thanh máu nhỏ và số sát thương, đỡ phải tạo hàng trăm Label.</summary>
    public class WorldOverlay : VisualElement
    {
        struct Bar
        {
            public Vector2 position;
            public float width;
            public float fraction;
            public Color color;
        }

        struct Number
        {
            public Vector2 position;
            public string text;
            public float size;
            public Color color;
        }

        readonly List<Bar> bars = new();
        readonly List<Number> numbers = new();

        public WorldOverlay()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("screen");
            generateVisualContent += Draw;
        }

        public void Begin()
        {
            bars.Clear();
            numbers.Clear();
        }

        public void AddBar(Vector2 position, float width, float fraction, Color color) =>
            bars.Add(new Bar { position = position, width = width, fraction = Mathf.Clamp01(fraction), color = color });

        public void AddNumber(Vector2 position, string text, float size, Color color) =>
            numbers.Add(new Number { position = position, text = text, size = size, color = color });

        public void End() => MarkDirtyRepaint();

        void Draw(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            foreach (var bar in bars)
            {
                var corner = bar.position - new Vector2(bar.width * 0.5f, 0f);
                Rectangle(painter, corner - Vector2.one, new Vector2(bar.width + 2f, 6f), new Color(0f, 0f, 0f, 0.75f));
                if (bar.fraction > 0f) Rectangle(painter, corner, new Vector2(bar.width * bar.fraction, 4f), bar.color);
            }
            foreach (var number in numbers)
            {
                var position = number.position - new Vector2(number.text.Length * number.size * 0.28f, number.size * 0.6f);
                context.DrawText(number.text, position + new Vector2(1.5f, 1.5f), number.size, new Color(0f, 0f, 0f, number.color.a * 0.8f));
                context.DrawText(number.text, position, number.size, number.color);
            }
        }

        static void Rectangle(Painter2D painter, Vector2 corner, Vector2 size, Color color)
        {
            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(corner);
            painter.LineTo(corner + new Vector2(size.x, 0f));
            painter.LineTo(corner + size);
            painter.LineTo(corner + new Vector2(0f, size.y));
            painter.ClosePath();
            painter.Fill();
        }
    }
}
