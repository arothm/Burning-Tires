using System;
using System.Collections.Generic;
using BurningTires.Vehicles;
using UnityEngine;
using UnityEngine.UIElements;

namespace BurningTires.UI
{
    // Phone controls (multi-touch, UI Toolkit): two round steering buttons at the bottom left
    // with nitro above them; gas and brake pedals at the bottom right with the handbrake. Each
    // control follows its own finger; a finger sliding off lets go. They feed CarInput.
    public class TouchControls
    {
        readonly List<Pad> pads = new List<Pad>();

        public TouchControls(VisualElement root)
        {
            // steering: bottom left
            Add(root, Icon.Left, 40, null, null, 48, 190, 190, true, v => CarInput.TouchSteer = v ? -1f : (CarInput.TouchSteer < 0 ? 0 : CarInput.TouchSteer));
            Add(root, Icon.Right, 262, null, null, 48, 190, 190, true, v => CarInput.TouchSteer = v ? 1f : (CarInput.TouchSteer > 0 ? 0 : CarInput.TouchSteer));
            // pedals: bottom right
            Add(root, Icon.Gas, null, null, 44, 40, 170, 250, false, v => CarInput.TouchThrottle = v ? 1f : 0f, "GAS");
            Add(root, Icon.Brake, null, null, 234, 40, 190, 170, false, v => CarInput.TouchBrake = v ? 1f : 0f, "BRAKE");
            // nitro: centred above the two steering buttons
            Add(root, Icon.Nitro, 172, null, null, 262, 148, 148, true, v => CarInput.TouchNitro = v, null, new Color(0.25f, 0.6f, 1f));
            Add(root, Icon.Handbrake, null, null, 262, 236, 120, 120, true, v => CarInput.TouchHandbrake = v);
        }

        void Add(VisualElement root, Icon icon, float? left, float? top, float? right, float? bottom, float w, float h, bool round, Action<bool> set, string label = null, Color? tint = null)
        {
            var p = new Pad(icon, w, h, round, set, label, tint ?? GameUI.Accent);
            GameUI.Abs(p, left, top, right, bottom, w, h);
            root.Add(p);
            pads.Add(p);
        }

        public void ReleaseAll() { foreach (var p in pads) p.Release(); }

        class Pad : VisualElement
        {
            readonly Action<bool> set;
            readonly Color tint;
            readonly IconView icon;
            int finger = -1;

            public Pad(Icon ic, float w, float h, bool round, Action<bool> set, string label, Color tint)
            {
                this.set = set; this.tint = tint;
                float rad = round ? Mathf.Min(w, h) / 2 : 36;
                style.borderTopLeftRadius = style.borderTopRightRadius = style.borderBottomLeftRadius = style.borderBottomRightRadius = rad;
                style.borderTopWidth = style.borderBottomWidth = style.borderLeftWidth = style.borderRightWidth = 2;
                style.alignItems = Align.Center; style.justifyContent = Justify.Center;
                Look(false);
                icon = GameUI.Ico(this, ic, Mathf.Min(w, h) * 0.42f, Color.white, 2.4f);
                if (label != null)
                {
                    var l = GameUI.Lbl(this, label, "hud-label");
                    l.style.marginTop = 10; l.style.color = new Color(1, 1, 1, 0.8f);
                }
                RegisterCallback<PointerDownEvent>(e =>
                {
                    if (finger >= 0) return;
                    finger = e.pointerId;
                    this.CapturePointer(e.pointerId);
                    set(true); Look(true);
                    e.StopPropagation();
                });
                RegisterCallback<PointerUpEvent>(e => { if (e.pointerId == finger) Release(); });
                RegisterCallback<PointerCancelEvent>(e => { if (e.pointerId == finger) Release(); });
                // a finger that slides off lets go
                RegisterCallback<PointerMoveEvent>(e => { if (e.pointerId == finger && !ContainsPoint(e.localPosition)) Release(); });
                RegisterCallback<PointerCaptureOutEvent>(_ => { if (finger >= 0) Release(); });
            }

            public void Release()
            {
                if (finger < 0) return;
                int f = finger; finger = -1;
                if (this.HasPointerCapture(f)) this.ReleasePointer(f);
                set(false); Look(false);
            }

            void Look(bool down)
            {
                style.backgroundColor = down ? new Color(tint.r, tint.g, tint.b, 0.8f) : new Color(0.04f, 0.05f, 0.07f, 0.5f);
                var b = down ? Color.Lerp(tint, Color.white, 0.4f) : new Color(1, 1, 1, 0.22f);
                style.borderTopColor = style.borderBottomColor = style.borderLeftColor = style.borderRightColor = b;
                style.scale = new Scale(down ? new Vector3(0.94f, 0.94f, 1) : Vector3.one);
            }
        }
    }
}
