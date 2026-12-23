using UnityEngine;
using UnityEngine.UIElements;

namespace BurningTires.UI
{
    public enum Icon
    {
        None, Garage, Dealer, Tuning, Race, Police, Nitro, Money, Clock, Settings, Pause, Back, Left, Right, Up, Down,
        Gas, Brake, Handbrake, Camera, Reset, Trophy, Car, Paint, Wheel, Wrench, Flag, Play, Exit, Controls, Display,
        Sound, Graphics, Check, Lock, Heart, Star, Map, Person,
    }

    // Every icon in the game, drawn as vectors with Painter2D (crisp at any scale, no textures).
    // Icons are designed on a 24-unit grid centred on (0,0) and scaled into the target rect.
    public static class VectorIcons
    {
        static Vector2 c; static float k; // centre and scale of the current draw

        static Vector2 P(float x, float y) => c + new Vector2(x, y) * k;
        static float S(float v) => v * k;

        public static void Draw(Painter2D p, Icon icon, Vector2 centre, float size, Color color, float stroke = 2f)
        {
            c = centre; k = size / 24f;
            p.strokeColor = color; p.fillColor = color;
            p.lineWidth = S(stroke); p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            switch (icon)
            {
                case Icon.Garage:
                    Poly(p, false, (-9, 10), (-9, -2), (0, -9), (9, -2), (9, 10));
                    Poly(p, false, (-5, 10), (-5, 2), (5, 2), (5, 10));
                    Line(p, -5, 5, 5, 5); Line(p, -5, 8, 5, 8);
                    break;
                case Icon.Dealer: // a price tag
                    Poly(p, true, (-9, -3), (-3, -9), (9, -9), (9, 3), (3, 9), (-3, 9));
                    Circle(p, 4.5f, -4.5f, 1.8f, true);
                    break;
                case Icon.Tuning:
                case Icon.Wrench:
                    p.BeginPath();
                    p.MoveTo(P(-8, 8)); p.LineTo(P(1, -1));
                    p.Stroke();
                    p.lineWidth = S(stroke * 1.6f);
                    p.BeginPath(); p.Arc(P(4, -4), S(4.5f), Angle.Degrees(80), Angle.Degrees(370), ArcDirection.Clockwise); p.Stroke();
                    p.lineWidth = S(stroke);
                    break;
                case Icon.Race:
                case Icon.Flag:
                    Line(p, -7, 10, -7, -9);
                    p.BeginPath(); p.MoveTo(P(-7, -9)); p.LineTo(P(8, -9)); p.LineTo(P(8, 1)); p.LineTo(P(-7, 1)); p.ClosePath(); p.Stroke();
                    for (int i = 0; i < 3; i++) for (int j = 0; j < 2; j++) if ((i + j) % 2 == 0) Rect(p, -7 + i * 5, -9 + j * 5, 5, 5, true);
                    break;
                case Icon.Police: // a badge shield with a star
                    Poly(p, true, (0, -10), (8, -7), (8, 1), (0, 10), (-8, 1), (-8, -7));
                    StarShape(p, 0, -0.5f, 4.2f, 1.8f, false);
                    break;
                case Icon.Nitro: // a lightning bolt
                    Poly(p, true, (2, -11), (-7, 2), (-1, 2), (-3, 11), (7, -2), (1, -2));
                    break;
                case Icon.Money:
                    Circle(p, 0, 0, 9, false);
                    p.BeginPath(); p.MoveTo(P(4, -4)); p.BezierCurveTo(P(2, -7), P(-5, -6), P(-4, -2)); p.BezierCurveTo(P(-3, 1), P(4, 0), P(4, 3)); p.BezierCurveTo(P(4, 7), P(-3, 7), P(-4, 4)); p.Stroke();
                    Line(p, 0, -8, 0, -6); Line(p, 0, 6, 0, 8);
                    break;
                case Icon.Clock:
                    Circle(p, 0, 0, 9, false);
                    Line(p, 0, 0, 0, -5.5f); Line(p, 0, 0, 4, 2);
                    break;
                case Icon.Settings: // a cog
                    p.BeginPath();
                    for (int i = 0; i < 16; i++)
                    {
                        float a0 = i * Mathf.PI * 2f / 16f;
                        float r = i % 2 == 0 ? 10f : 7.5f;
                        float a1 = a0 + Mathf.PI * 2f / 16f;
                        var q0 = P(Mathf.Cos(a0) * r, Mathf.Sin(a0) * r); var q1 = P(Mathf.Cos(a1) * r, Mathf.Sin(a1) * r);
                        if (i == 0) p.MoveTo(q0); else p.LineTo(q0);
                        p.LineTo(q1);
                    }
                    p.ClosePath(); p.Stroke();
                    Circle(p, 0, 0, 3.2f, false);
                    break;
                case Icon.Pause:
                    Rect(p, -6, -8, 4, 16, true); Rect(p, 2, -8, 4, 16, true);
                    break;
                case Icon.Play:
                    Poly(p, true, (-5, -8), (8, 0), (-5, 8));
                    break;
                case Icon.Back: Poly(p, false, (4, -8), (-4, 0), (4, 8)); break;
                case Icon.Left: Poly(p, false, (4, -9), (-5, 0), (4, 9)); break;
                case Icon.Right: Poly(p, false, (-4, -9), (5, 0), (-4, 9)); break;
                case Icon.Up: Poly(p, false, (-9, 4), (0, -5), (9, 4)); break;
                case Icon.Down: Poly(p, false, (-9, -4), (0, 5), (9, -4)); break;
                case Icon.Gas: // a tall pedal with grip lines
                    RoundRect(p, -6, -10, 12, 20, 3, false);
                    for (int i = 0; i < 4; i++) Line(p, -3, -6 + i * 4, 3, -6 + i * 4);
                    break;
                case Icon.Brake:
                    RoundRect(p, -9, -6, 18, 12, 3, false);
                    for (int i = 0; i < 4; i++) Line(p, -5 + i * 3.4f, -3, -5 + i * 3.4f, 3);
                    break;
                case Icon.Handbrake: // (P)
                    Circle(p, 0, 0, 6.5f, false);
                    p.BeginPath(); p.Arc(P(0, 0), S(10), Angle.Degrees(120), Angle.Degrees(240), ArcDirection.Clockwise); p.Stroke();
                    p.BeginPath(); p.Arc(P(0, 0), S(10), Angle.Degrees(-60), Angle.Degrees(60), ArcDirection.Clockwise); p.Stroke();
                    Line(p, -2, 3.5f, -2, -3.5f);
                    p.BeginPath(); p.MoveTo(P(-2, -3.5f)); p.LineTo(P(1, -3.5f)); p.Arc(P(1, -1.5f), S(2), Angle.Degrees(-90), Angle.Degrees(90), ArcDirection.Clockwise); p.LineTo(P(-2, 0.5f)); p.Stroke();
                    break;
                case Icon.Camera:
                    RoundRect(p, -10, -5, 20, 14, 2.5f, false);
                    Poly(p, false, (-4, -5), (-2, -8), (2, -8), (4, -5));
                    Circle(p, 0, 2, 4, false);
                    break;
                case Icon.Reset:
                    p.BeginPath(); p.Arc(P(0, 0), S(8), Angle.Degrees(-60), Angle.Degrees(230), ArcDirection.Clockwise); p.Stroke();
                    Poly(p, true, (4, -11), (6, -5), (0, -5));
                    break;
                case Icon.Trophy:
                    p.BeginPath(); p.MoveTo(P(-6, -9)); p.LineTo(P(6, -9)); p.LineTo(P(5, -1)); p.Arc(P(0, -1), S(5), Angle.Degrees(0), Angle.Degrees(180), ArcDirection.Clockwise); p.ClosePath(); p.Stroke();
                    p.BeginPath(); p.Arc(P(-7, -5), S(3), Angle.Degrees(90), Angle.Degrees(270), ArcDirection.Clockwise); p.Stroke();
                    p.BeginPath(); p.Arc(P(7, -5), S(3), Angle.Degrees(-90), Angle.Degrees(90), ArcDirection.Clockwise); p.Stroke();
                    Line(p, 0, 4, 0, 8); Line(p, -5, 9, 5, 9);
                    break;
                case Icon.Car: // side silhouette
                    p.BeginPath();
                    p.MoveTo(P(-11, 4)); p.LineTo(P(-11, 0)); p.LineTo(P(-7, -1)); p.LineTo(P(-3, -6)); p.LineTo(P(5, -6)); p.LineTo(P(9, -1)); p.LineTo(P(11, 0)); p.LineTo(P(11, 4));
                    p.Stroke();
                    Circle(p, -6, 5, 2.8f, false); Circle(p, 6, 5, 2.8f, false);
                    Line(p, -3, 4, 3, 4);
                    break;
                case Icon.Paint: // a spray can
                    RoundRect(p, -5, -4, 10, 14, 2, false);
                    Rect(p, -2, -8, 4, 4, false);
                    Circle(p, 7, -9, 1, true); Circle(p, 9, -6, 1, true); Circle(p, 10, -10, 1, true);
                    break;
                case Icon.Wheel:
                    Circle(p, 0, 0, 10, false); Circle(p, 0, 0, 5.5f, false); Circle(p, 0, 0, 1.6f, true);
                    for (int i = 0; i < 5; i++) { float a = i * Mathf.PI * 0.4f - Mathf.PI / 2; Line(p, Mathf.Cos(a) * 1.8f, Mathf.Sin(a) * 1.8f, Mathf.Cos(a) * 5.5f, Mathf.Sin(a) * 5.5f); }
                    break;
                case Icon.Exit:
                    Poly(p, false, (2, -9), (-8, -9), (-8, 9), (2, 9));
                    Line(p, -2, 0, 10, 0); Poly(p, false, (6, -4), (10, 0), (6, 4));
                    break;
                case Icon.Controls: // a gamepad
                    p.BeginPath();
                    p.MoveTo(P(-7, -6)); p.LineTo(P(7, -6)); p.BezierCurveTo(P(11, -6), P(12, 6), P(9, 8)); p.BezierCurveTo(P(7, 9), P(5, 4), P(3, 3));
                    p.LineTo(P(-3, 3)); p.BezierCurveTo(P(-5, 4), P(-7, 9), P(-9, 8)); p.BezierCurveTo(P(-12, 6), P(-11, -6), P(-7, -6)); p.Stroke();
                    Line(p, -6, -2, -6, 2); Line(p, -8, 0, -4, 0);
                    Circle(p, 5, -1.5f, 1.1f, true); Circle(p, 7, 0.8f, 1.1f, true);
                    break;
                case Icon.Display:
                    RoundRect(p, -11, -8, 22, 14, 2, false);
                    Line(p, -4, 10, 4, 10); Line(p, 0, 6, 0, 10);
                    break;
                case Icon.Sound:
                    Poly(p, true, (-9, -3), (-5, -3), (0, -8), (0, 8), (-5, 3), (-9, 3));
                    p.BeginPath(); p.Arc(P(1, 0), S(5), Angle.Degrees(-45), Angle.Degrees(45), ArcDirection.Clockwise); p.Stroke();
                    p.BeginPath(); p.Arc(P(1, 0), S(9), Angle.Degrees(-45), Angle.Degrees(45), ArcDirection.Clockwise); p.Stroke();
                    break;
                case Icon.Graphics: // a mountain in a frame
                    RoundRect(p, -11, -8, 22, 16, 2, false);
                    Poly(p, false, (-8, 5), (-3, -1), (1, 3), (4, 0), (8, 5));
                    Circle(p, 5, -4, 1.8f, true);
                    break;
                case Icon.Check: Poly(p, false, (-8, 0), (-2, 6), (9, -6)); break;
                case Icon.Lock:
                    RoundRect(p, -7, -2, 14, 11, 2, true);
                    p.BeginPath(); p.Arc(P(0, -3), S(4.5f), Angle.Degrees(180), Angle.Degrees(360), ArcDirection.Clockwise); p.Stroke();
                    break;
                case Icon.Heart:
                    p.BeginPath(); p.MoveTo(P(0, 9));
                    p.BezierCurveTo(P(-12, 1), P(-8, -10), P(0, -4)); p.BezierCurveTo(P(8, -10), P(12, 1), P(0, 9)); p.Fill();
                    break;
                case Icon.Star: StarShape(p, 0, 0, 10, 4.2f, true); break;
                case Icon.Map:
                    Poly(p, false, (-10, -7), (-3, -9), (3, -7), (10, -9), (10, 7), (3, 9), (-3, 7), (-10, 9), (-10, -7));
                    Line(p, -3, -9, -3, 7); Line(p, 3, -7, 3, 9);
                    break;
                case Icon.Person:
                    Circle(p, 0, -6, 3.6f, false);
                    p.BeginPath(); p.Arc(P(0, 9), S(8), Angle.Degrees(180), Angle.Degrees(360), ArcDirection.Clockwise); p.Stroke();
                    break;
            }
        }

        // ---------------------------------------------------------------- primitives
        static void Line(Painter2D p, float x0, float y0, float x1, float y1) { p.BeginPath(); p.MoveTo(P(x0, y0)); p.LineTo(P(x1, y1)); p.Stroke(); }

        static void Poly(Painter2D p, bool fill, params (float x, float y)[] pts)
        {
            p.BeginPath();
            p.MoveTo(P(pts[0].x, pts[0].y));
            for (int i = 1; i < pts.Length; i++) p.LineTo(P(pts[i].x, pts[i].y));
            if (fill) { p.ClosePath(); p.Fill(); } else p.Stroke();
        }

        static void Circle(Painter2D p, float x, float y, float r, bool fill)
        {
            p.BeginPath(); p.Arc(P(x, y), S(r), Angle.Degrees(0), Angle.Degrees(360), ArcDirection.Clockwise); p.ClosePath();
            if (fill) p.Fill(); else p.Stroke();
        }

        static void Rect(Painter2D p, float x, float y, float w, float h, bool fill)
        {
            p.BeginPath(); p.MoveTo(P(x, y)); p.LineTo(P(x + w, y)); p.LineTo(P(x + w, y + h)); p.LineTo(P(x, y + h)); p.ClosePath();
            if (fill) p.Fill(); else p.Stroke();
        }

        public static void RoundRectPx(Painter2D p, Rect r, float rad, bool fill)
        {
            rad = Mathf.Min(rad, Mathf.Min(r.width, r.height) * 0.5f);
            p.BeginPath();
            p.MoveTo(new Vector2(r.xMin + rad, r.yMin));
            p.ArcTo(new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), rad);
            p.ArcTo(new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax), rad);
            p.ArcTo(new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin), rad);
            p.ArcTo(new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), rad);
            p.ClosePath();
            if (fill) p.Fill(); else p.Stroke();
        }

        static void RoundRect(Painter2D p, float x, float y, float w, float h, float r, bool fill)
        {
            var a = P(x, y); RoundRectPx(p, new Rect(a.x, a.y, S(w), S(h)), S(r), fill);
        }

        static void StarShape(Painter2D p, float x, float y, float r0, float r1, bool fill)
        {
            p.BeginPath();
            for (int i = 0; i < 10; i++)
            {
                float a = -Mathf.PI / 2 + i * Mathf.PI / 5;
                float r = i % 2 == 0 ? r0 : r1;
                var q = P(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r);
                if (i == 0) p.MoveTo(q); else p.LineTo(q);
            }
            p.ClosePath();
            if (fill) p.Fill(); else p.Stroke();
        }
    }

    // A VisualElement that shows one icon, centred and sized to the element.
    public class IconView : VisualElement
    {
        Icon icon; Color color; float stroke;
        public Icon Kind { get => icon; set { if (icon != value) { icon = value; MarkDirtyRepaint(); } } }
        public Color Color { get => color; set { if (color != value) { color = value; MarkDirtyRepaint(); } } }

        public IconView(Icon icon, float size, Color color, float stroke = 2f)
        {
            this.icon = icon; this.color = color; this.stroke = stroke;
            style.width = size; style.height = size;
            style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += ctx =>
            {
                var r = contentRect;
                if (this.icon == Icon.None || r.width <= 0) return;
                VectorIcons.Draw(ctx.painter2D, this.icon, r.center, Mathf.Min(r.width, r.height), this.color, this.stroke);
            };
        }
    }
}
