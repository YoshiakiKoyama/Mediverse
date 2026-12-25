using UnityEngine;
using UnityEngine.UI;

/// <summary>Small vector controls that don't require special glyphs in the menu font.</summary>
internal sealed class HeaderIcon : MaskableGraphic
{
    internal enum Shape { None, Gear, Previous, Next, Pause, Play, Sound, Muted, Down }
    private Shape shape;
    internal void Set(Shape value)
    {
        if (shape == value) return;
        shape = value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        var rect = rectTransform.rect;
        void Triangle(Vector2 a, Vector2 b, Vector2 c)
        {
            int start = mesh.currentVertCount;
            foreach (var point in new[] { a, b, c })
                mesh.AddVert(rect.center + point * (rect.width / 28), color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
        }
        void Line(Vector2 a, Vector2 b, float weight = 2)
        {
            var n = Vector2.Perpendicular(b - a).normalized * weight / 2;
            Triangle(a + n, b + n, b - n);
            Triangle(a + n, b - n, a - n);
        }
        Vector2 Unit(float t) => new(Mathf.Cos(t), Mathf.Sin(t));
        void Arc(Vector2 center, float radius, float angle)
        {
            for (int i = 0; i < 24; i++)
                Line(center + Unit(angle * (i - 12) / 12) * radius,
                    center + Unit(angle * (i - 11) / 12) * radius);
        }
        switch (shape)
        {
            case Shape.Gear:
                Arc(Vector2.zero, 9, Mathf.PI);
                Arc(Vector2.zero, 3, Mathf.PI);
                for (int i = 0; i < 8; i++)
                {
                    var dir = Unit(i * Mathf.PI / 4);
                    Line(dir * 9, dir * 13, 4);
                }
                break;
            case Shape.Pause:
                Line(new(-4, -8), new(-4, 8), 4);
                Line(new(4, -8), new(4, 8), 4);
                break;
            case Shape.Next:
            case Shape.Previous:
            case Shape.Play:
                int d = shape == Shape.Previous ? -1 : 1;
                Triangle(new(-7*d, 9), new(7*d, 0), new(-7*d, -9));
                if (shape != Shape.Play) Line(new(9*d, 9), new(9*d, -9), 3);
                break;
            case Shape.Down:
                Line(new(-8, 4), new(0, -4), 3);
                Line(new(0, -4), new(8, 4), 3);
                break;
            case Shape.Sound:
            case Shape.Muted:
                Line(new(-9, -4), new(-9, 4), 6);
                Triangle(new(-11, 0), new(-1, 10), new(-1, -10));
                if (shape == Shape.Sound)
                {
                    Arc(new(-2, 0), 7, .8f);
                    Arc(new(-2, 0), 12, .8f);
                }
                else
                {
                    Line(new(4, -4), new(12, 4));
                    Line(new(4, 4), new(12, -4));
                }
                break;
        }
    }
}
