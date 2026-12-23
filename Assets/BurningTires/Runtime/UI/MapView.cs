using System;
using BurningTires.Game;
using BurningTires.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace BurningTires.UI
{
    // The full city map: north up, dragged with a finger or the mouse, zoomed with the wheel or a
    // pinch, with every garage, dealer, tuning shop and race, the race route and the player.
    public class MapView : VisualElement
    {
        public event Action<CityLayout.Location> Picked;
        readonly GameManager gm;
        readonly VisualElement image, roads, overlay;
        CityLayout.Location focus;
        Vector2 centre;          // world point in the middle of the view
        float zoom = 1f;         // 1 shows the whole city across the view's height
        int a = -1, b = -1; Vector2 pa, pb; float moved;

        public MapView(Texture2D tex, GameManager gm)
        {
            this.gm = gm;
            style.overflow = Overflow.Hidden;
            image = GameUI.El(this);
            image.style.position = Position.Absolute;
            image.style.backgroundImage = tex;
            image.pickingMode = PickingMode.Ignore;
            roads = GameUI.El(this); GameUI.Abs(roads, 0, 0, 0, 0); roads.pickingMode = PickingMode.Ignore; roads.generateVisualContent += c => { if (H > 0f) { Minimap.Roads(c.painter2D, CityLayout.Get(), ToView, Scale, new Vector3(centre.x, 0, centre.y), Mathf.Max(H, resolvedStyle.width) * 0.75f / Scale); } };
            names = GameUI.El(this); GameUI.Abs(names, 0, 0, 0, 0); names.pickingMode = PickingMode.Ignore; foreach (var r in Regions()) { var l = GameUI.Lbl(names, CityLayout.Name(r.r).ToUpperInvariant(), "bt-info-text"); l.style.position = Position.Absolute; l.style.marginTop = 0; l.style.unityTextAlign = TextAnchor.MiddleCenter; l.style.width = 300; l.style.fontSize = 19; l.style.letterSpacing = 3; l.style.color = new Color(1, 1, 1, 0.62f); l.pickingMode = PickingMode.Ignore; labels.Add((l, r.at)); }
            overlay = GameUI.El(this);
            GameUI.Abs(overlay, 0, 0, 0, 0);
            overlay.pickingMode = PickingMode.Ignore;
            overlay.generateVisualContent += Draw;
            pickingMode = PickingMode.Position;
            RegisterCallback<GeometryChangedEvent>(_ => Place());
            RegisterCallback<WheelEvent>(e => { ZoomAt(e.localMousePosition, e.delta.y < 0 ? 1.18f : 1f / 1.18f); e.StopPropagation(); });
            RegisterCallback<PointerDownEvent>(e =>
            {
                if (a < 0) { a = e.pointerId; pa = e.localPosition; moved = 0f; } else if (b < 0) { b = e.pointerId; pb = e.localPosition; }
                this.CapturePointer(e.pointerId);
            });
            RegisterCallback<PointerMoveEvent>(e =>
            {
                Vector2 q = e.localPosition;
                if (e.pointerId == a && b < 0) { var d = q - pa; pa = q; moved += d.magnitude; centre += new Vector2(-d.x, d.y) / Scale; Place(); }
                else if (a >= 0 && b >= 0 && (e.pointerId == a || e.pointerId == b))
                {
                    float d0 = Vector2.Distance(pa, pb);
                    if (e.pointerId == a) pa = q; else pb = q;
                    float d1 = Vector2.Distance(pa, pb);
                    if (d0 > 1f) ZoomAt((pa + pb) * 0.5f, d1 / d0);
                    moved = 100f;
                }
            });
            RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.pointerId == a && b < 0 && moved < 8f) Pick(e.localPosition);
                if (e.pointerId == a) { a = b; pa = pb; b = -1; } else if (e.pointerId == b) b = -1;
                this.ReleasePointer(e.pointerId);
            });
            schedule.Execute(() => overlay.MarkDirtyRepaint()).Every(60);
        }

        readonly VisualElement names; readonly System.Collections.Generic.List<(Label l, Vector2 at)> labels = new System.Collections.Generic.List<(Label, Vector2)>();
        // the middle of each region
        static System.Collections.Generic.IEnumerable<(Region r, Vector2 at)> Regions()
        {
            var W = CityLayout.Get(); var sum = new Vector3[12]; for (int j = 0; j < W.rh; j++) for (int i = 0; i < W.rw; i++) sum[W.raster[j * W.rw + i]] += new Vector3(-CityLayout.HalfX + (i + 0.5f) * CityLayout.Raster, -CityLayout.HalfZ + (j + 0.5f) * CityLayout.Raster, 1f); for (int k = 1; k < 12; k++) if (sum[k].z > 100f) yield return ((Region)k, new Vector2(sum[k].x, sum[k].y) / sum[k].z);
        }

        float H => float.IsNaN(resolvedStyle.height) ? 0f : resolvedStyle.height;
        float Scale => Mathf.Max(1e-4f, H / (CityLayout.HalfZ * 2.06f) * zoom); // panel units per metre
        Vector2 ToView(float x, float z) => new Vector2(resolvedStyle.width * 0.5f + (x - centre.x) * Scale, H * 0.5f - (z - centre.y) * Scale);

        public void Focus(CityLayout.Location l)
        {
            focus = l;
            if (zoom < 2.2f) zoom = 2.2f; centre = new Vector2(l.x, l.z);
            Place();
        }

        public void Look(Vector3 p) { zoom = 2f; centre = new Vector2(p.x, p.z); Place(); }

        void ZoomAt(Vector2 at, float k)
        {
            float z1 = Mathf.Clamp(zoom * k, 0.7f, 14f);
            // the point under the cursor stays put
            var w = new Vector2(centre.x + (at.x - resolvedStyle.width * 0.5f) / Scale, centre.y - (at.y - H * 0.5f) / Scale);
            zoom = z1;
            centre = new Vector2(w.x - (at.x - resolvedStyle.width * 0.5f) / Scale, w.y + (at.y - H * 0.5f) / Scale);
            Place();
        }

        void Place()
        {
            if (H <= 0f) return;
            float lx = Mathf.Max(0f, CityLayout.HalfX * 1.03f - resolvedStyle.width * 0.5f / Scale), lz = Mathf.Max(0f, CityLayout.HalfZ * 1.03f - H * 0.5f / Scale);
            centre = new Vector2(Mathf.Clamp(centre.x, -lx, lx), Mathf.Clamp(centre.y, -lz, lz));
            float e = Minimap.Extent, s = Scale;
            var tl = ToView(-e, e);
            image.style.left = tl.x; image.style.top = tl.y;
            image.style.width = e * 2f * s; image.style.height = e * 2f * s;
            foreach (var (l, at) in labels) { var v = ToView(at.x, at.y); l.style.left = v.x - 150f; l.style.top = v.y - 12f; } roads.MarkDirtyRepaint();
            overlay.MarkDirtyRepaint();
        }

        void Pick(Vector2 at)
        {
            CityLayout.Location best = null; float bd = 44f;
            foreach (var l in CityLayout.Get().locations) { float d = Vector2.Distance(at, ToView(l.x, l.z)); if (d < bd) { bd = d; best = l; } }
            if (best != null) Picked?.Invoke(best);
        }

        void Draw(MeshGenerationContext ctx)
        {
            if (H <= 0f) return;
            var p = ctx.painter2D;
            var race = gm.race;
            if (race != null)
            {
                p.strokeColor = GameUI.Accent; p.lineWidth = 6f; p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round;
                p.BeginPath();
                for (float s = 0; s <= race.track.length; s += 12f) { var q = race.track.PointAt(s); var v = ToView(q.x, q.z); if (s == 0) p.MoveTo(v); else p.LineTo(v); }
                p.ClosePath(); p.Stroke();
            }
            foreach (var l in CityLayout.Get().locations) if (l != focus) Pin(p, l, 17f);
            if (focus != null)
            {
                var c = ToView(focus.x, focus.z);
                float k = 0.5f + 0.5f * Mathf.Sin(Time.realtimeSinceStartup * 5f);
                p.strokeColor = new Color(1, 1, 1, 0.8f - 0.5f * k); p.lineWidth = 4f;
                p.BeginPath(); p.Arc(c, 32f + 10f * k, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
                Pin(p, focus, 26f);
            }
            if (gm.player)
            {
                var t = gm.player.transform;
                var c = ToView(t.position.x, t.position.z);
                float yaw = t.eulerAngles.y * Mathf.Deg2Rad;
                Vector2 R(float x, float y) => c + new Vector2(x * Mathf.Cos(yaw) - y * Mathf.Sin(yaw), x * Mathf.Sin(yaw) + y * Mathf.Cos(yaw));
                p.fillColor = new Color(1f, 0.384f, 0.125f, 0.25f);
                p.BeginPath(); p.Arc(c, 34f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                foreach (var (col, s) in new[] { (Color.white, 1f), (GameUI.Accent, 0.68f) })
                {
                    p.fillColor = col;
                    p.BeginPath(); p.MoveTo(R(0, -22 * s)); p.LineTo(R(15 * s, 17 * s)); p.LineTo(R(0, 9 * s)); p.LineTo(R(-15 * s, 17 * s)); p.ClosePath(); p.Fill();
                }
            }
        }

        void Pin(Painter2D p, CityLayout.Location l, float r)
        {
            var c = ToView(l.x, l.z);
            p.fillColor = new Color(0.03f, 0.04f, 0.05f, 0.95f);
            p.BeginPath(); p.Arc(c, r + 3f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            p.fillColor = l.color;
            p.BeginPath(); p.Arc(c, r, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            VectorIcons.Draw(p, Hud.IconFor(l), c, r * 1.3f, Color.white, 2.4f);
        }
    }
}
