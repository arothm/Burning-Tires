using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UIElements;

namespace BurningTires.UI
{
    // Shared pieces of the UI Toolkit interface: the document set-up (panel scaled from a
    // 1920x1080 layout by the screen height), colours, element helpers, a gradient texture
    // cache and the keyboard / gamepad navigation that runs beside mouse and touch.
    public static class GameUI
    {
        public static readonly Color Accent = new Color(1f, 0.384f, 0.125f);       // #FF6220
        public static readonly Color AccentSoft = new Color(1f, 0.55f, 0.3f);
        public static readonly Color Text = new Color(0.957f, 0.965f, 0.98f);
        public static readonly Color Dim = new Color(0.925f, 0.94f, 0.97f, 0.58f);
        public static readonly Color Good = new Color(0.43f, 0.92f, 0.59f);
        public static readonly Color Bad = new Color(1f, 0.33f, 0.3f);
        public static readonly Color Blue = new Color(0.33f, 0.62f, 1f);
        public static readonly Color Gold = new Color(1f, 0.8f, 0.3f);

        // phones, or a PC test run with -bt-touch: touch layout, no keyboard hints
        public static bool Touch => Application.isMobilePlatform || Array.IndexOf(Environment.GetCommandLineArgs(), "-bt-touch") >= 0;

        public static UIDocument MakeDocument(GameObject host, PanelSettings panel, StyleSheet sheet, int order, out VisualElement root)
        {
            EnsureEventSystem();
            var doc = host.GetComponent<UIDocument>() ?? host.AddComponent<UIDocument>();
            if (!panel)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1920, 1080);
                panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                panel.match = 1f;
            }
            if (!doc.panelSettings) { doc.panelSettings = panel; doc.sortingOrder = order; }
            root = new VisualElement { name = host.name };
            root.AddToClassList("bt-root");
            root.pickingMode = PickingMode.Ignore;
            if (sheet) root.styleSheets.Add(sheet);
            doc.rootVisualElement.Add(root);
            doc.rootVisualElement.pickingMode = PickingMode.Ignore;
            return doc;
        }

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;
            var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            UnityEngine.Object.DontDestroyOnLoad(es);
        }

        // keep a root inside the screen's safe area (notches, rounded corners), in panel units
        public static void FitSafeArea(VisualElement root)
        {
            if (root.panel == null || Screen.width <= 0 || Screen.height <= 0) return;
            var safe = Screen.safeArea;
            float sx = root.panel.visualTree.layout.width / Screen.width, sy = root.panel.visualTree.layout.height / Screen.height;
            if (float.IsNaN(sx) || sx <= 0) return;
            root.style.left = safe.xMin * sx;
            root.style.right = (Screen.width - safe.xMax) * sx;
            root.style.top = (Screen.height - safe.yMax) * sy;
            root.style.bottom = safe.yMin * sy;
        }

        public static VisualElement El(VisualElement parent, params string[] classes)
        {
            var e = new VisualElement();
            foreach (var c in classes) e.AddToClassList(c);
            parent?.Add(e);
            return e;
        }

        public static Label Lbl(VisualElement parent, string text, params string[] classes)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            foreach (var c in classes) l.AddToClassList(c);
            parent?.Add(l);
            return l;
        }

        public static IconView Ico(VisualElement parent, Icon icon, float size, Color? color = null, float stroke = 2f)
        {
            var v = new IconView(icon, size, color ?? Text, stroke);
            parent?.Add(v);
            return v;
        }

        public static void Abs(VisualElement e, float? left = null, float? top = null, float? right = null, float? bottom = null, float? w = null, float? h = null)
        {
            e.style.position = Position.Absolute;
            if (left.HasValue) e.style.left = left.Value;
            if (top.HasValue) e.style.top = top.Value;
            if (right.HasValue) e.style.right = right.Value;
            if (bottom.HasValue) e.style.bottom = bottom.Value;
            if (w.HasValue) e.style.width = w.Value;
            if (h.HasValue) e.style.height = h.Value;
        }

        public static void Show(VisualElement e, bool on) { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != d) e.style.display = d; }

        public static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGBA(c);

        // ---------------------------------------------------------------- gradient textures
        static readonly Dictionary<string, Texture2D> gradients = new Dictionary<string, Texture2D>();

        // a horizontal (or vertical) gradient between two colours, cached
        public static Texture2D Gradient(Color a, Color b, bool vertical = false, int size = 256)
        {
            string key = $"{a}{b}{vertical}{size}";
            if (gradients.TryGetValue(key, out var t) && t) return t;
            t = new Texture2D(vertical ? 4 : size, vertical ? size : 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[t.width * t.height];
            for (int y = 0; y < t.height; y++)
                for (int x = 0; x < t.width; x++)
                {
                    float f = vertical ? y / (float)(t.height - 1) : x / (float)(t.width - 1);
                    f = f * f * (3f - 2f * f);
                    px[y * t.width + x] = Color.Lerp(a, b, f);
                }
            t.SetPixels(px); t.Apply(false, true);
            gradients[key] = t;
            return t;
        }
    }

    // ---------------------------------------------------------------- keyboard / gamepad navigation
    // A flat list of selectable items. Up / down moves the selection (with key repeat), left /
    // right changes the selected item's value, Enter / A submits. The mouse and touch select on
    // hover and act on click; both paths share the same callbacks.
    public class NavList
    {
        public class Item
        {
            public VisualElement el;
            public Action submit, onSelect;
            public Action<int> change; // -1 / +1
            public bool enabled = true;
        }

        public readonly List<Item> items = new List<Item>();
        public int index = -1;
        public ScrollView scroll;
        public string selectedClass = "bt-row--sel";
        public bool horizontal; // a strip of cards: left / right moves, up / down changes the value
        float repeatTimer; int repeatDir;

        public void Clear() { items.Clear(); index = -1; }

        public Item Add(VisualElement el, Action submit, Action<int> change = null, Action onSelect = null, bool enabled = true)
        {
            var it = new Item { el = el, submit = submit, change = change, onSelect = onSelect, enabled = enabled };
            items.Add(it);
            int i = items.Count - 1;
            el.RegisterCallback<PointerEnterEvent>(e => { if (e.pointerType == UnityEngine.UIElements.PointerType.mouse) Select(i, false); });
            el.RegisterCallback<ClickEvent>(e => { Select(i, false); if (it.enabled) it.submit?.Invoke(); });
            if (!enabled) el.AddToClassList("bt-row--disabled");
            return it;
        }

        // a card in a strip: a click selects it, and a click on the selected card acts (not on touch,
        // where a stray tap must not buy anything: the spec card has a button)
        public Item AddCard(VisualElement el, Action submit, Action onSelect, bool touch)
        {
            var it = new Item { el = el, submit = submit, onSelect = onSelect, enabled = true };
            items.Add(it);
            int i = items.Count - 1;
            el.RegisterCallback<ClickEvent>(e => { if (index != i) Select(i); else if (!touch) it.submit?.Invoke(); });
            return it;
        }

        public void Select(int i, bool scrollTo = true)
        {
            if (i < 0 || i >= items.Count) return;
            if (index >= 0 && index < items.Count) items[index].el.RemoveFromClassList(selectedClass);
            index = i;
            var it = items[i];
            it.el.AddToClassList(selectedClass);
            if (scrollTo && scroll != null) scroll.ScrollTo(it.el);
            it.onSelect?.Invoke();
        }

        public void SelectFirst()
        {
            for (int i = 0; i < items.Count; i++) if (items[i].enabled) { Select(i); return; }
            if (items.Count > 0) Select(0);
        }

        public void SelectElement(VisualElement el) { int i = items.FindIndex(x => x.el == el); if (i >= 0) Select(i); else SelectFirst(); }

        public void Update(float dt)
        {
            if (items.Count == 0) return;
            var kb = Keyboard.current; var pad = Gamepad.current;
            bool up = (kb?.upArrowKey.isPressed ?? false) || (kb?.wKey.isPressed ?? false) || (pad != null && (pad.dpad.up.isPressed || pad.leftStick.y.ReadValue() > 0.6f));
            bool down = (kb?.downArrowKey.isPressed ?? false) || (kb?.sKey.isPressed ?? false) || (pad != null && (pad.dpad.down.isPressed || pad.leftStick.y.ReadValue() < -0.6f));
            bool left = (kb?.leftArrowKey.isPressed ?? false) || (kb?.aKey.isPressed ?? false) || (pad != null && (pad.dpad.left.isPressed || pad.leftStick.x.ReadValue() < -0.6f));
            bool right = (kb?.rightArrowKey.isPressed ?? false) || (kb?.dKey.isPressed ?? false) || (pad != null && (pad.dpad.right.isPressed || pad.leftStick.x.ReadValue() > 0.6f));
            if (horizontal) (up, down, left, right) = (left, right, down, up);
            int dir = up ? 1 : down ? 2 : left ? 3 : right ? 4 : 0;
            bool fire = false;
            if (dir != repeatDir) { repeatDir = dir; repeatTimer = 0.38f; fire = dir != 0; }
            else if (dir != 0) { repeatTimer -= dt; if (repeatTimer <= 0f) { repeatTimer = 0.085f; fire = true; } }
            if (fire)
            {
                if (dir == 1 || dir == 2)
                {
                    int step = dir == 1 ? -1 : 1, i = index < 0 ? 0 : index;
                    for (int n = 0; n < items.Count; n++)
                    {
                        i = (i + step + items.Count) % items.Count;
                        if (items[i].enabled || items[i].change != null) { Select(i); break; }
                    }
                }
                else if (index >= 0 && items[index].change != null) items[index].change(dir == 3 ? -1 : 1);
            }
            bool submit = (kb?.enterKey.wasPressedThisFrame ?? false) || (kb?.numpadEnterKey.wasPressedThisFrame ?? false) || (kb?.spaceKey.wasPressedThisFrame ?? false) || (pad?.buttonSouth.wasPressedThisFrame ?? false);
            if (submit && index >= 0 && items[index].enabled) items[index].submit?.Invoke();
        }
    }
}
