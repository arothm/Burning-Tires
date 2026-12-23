using System;
using System.Collections.Generic;
using BurningTires.Core;
using BurningTires.Game;
using BurningTires.Vehicles;
using BurningTires.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace BurningTires.UI
{
    // Every menu screen (UI Toolkit): main menu, pause, settings (tabs of pill options),
    // controls, garage, dealer, tuning shop, race event and results. Screens are a stack; Esc,
    // B or the round back button goes back. A screen has a list panel on the left and an info
    // card on the right, leaving the middle free for the car on the stand. Works with mouse,
    // touch, keyboard and gamepad; phones get no keyboard hints.
    public partial class Menus : MonoBehaviour
    {
        public PanelSettings panelSettings;
        public StyleSheet styleSheet;
        [Tooltip("Paintings behind the main menu; they fade into each other.")]
        public Texture2D[] art;

        const float ArtSeconds = 9f, ArtFade = 1.6f;
        VisualElement artLayer; VisualElement[] pictures; int artAt; float artTime;
        public bool HasArt => art != null && art.Length > 0 && art[0];

        GameManager gm;
        VisualElement root, backdrop, screen; // backdrop covers the whole display; screen keeps to the safe area
        readonly Stack<(Action screen, int sel)> stack = new Stack<(Action, int)>();
        Action current;
        readonly NavList nav = new NavList();
        readonly List<Action> refreshers = new List<Action>();
        ScrollView scroll;
        VisualElement header, infoCard, footer;
        Action<int> tabChange;
        Action secondary; // X on the keyboard or the gamepad (sell a car)
        bool open, touch;
        int builtFrame;
        int settingsTab;

        public bool IsOpen => open;

        void Awake()
        {
            touch = GameUI.Touch;
            GameUI.MakeDocument(gameObject, panelSettings, styleSheet, 20, out root);
            if (touch) root.AddToClassList("bt-touch");
            BuildArt();
            backdrop = GameUI.El(root);
            GameUI.Abs(backdrop, 0, 0, 0, 0);
            screen = GameUI.El(root);
            GameUI.Abs(screen, 0, 0, 0, 0);
            GameUI.Show(root, false);
        }

        void Start()
        {
            gm = GameManager.Instance;
            // test runs: -bt-ui <settings|display|sound|controls|pause|event|dealer|tuning|garage|parts> opens that screen
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-bt-ui");
            if (i >= 0 && i + 1 < args.Length) StartCoroutine(TestScreen(args[i + 1]));
        }

        System.Collections.IEnumerator TestScreen(string which)
        {
            yield return new WaitForSecondsRealtime(2.5f);
            var W = CityLayout.Get();
            switch (which)
            {
                case "settings": gm.SetPaused(true); settingsTab = 0; OpenSettings(); break;
                case "display": settingsTab = 1; OpenSettings(); break;
                case "sound": settingsTab = 2; OpenSettings(); break;
                case "controls": OpenControls(); break;
                case "pause": gm.SetPaused(true); break;
                case "event": gm.EnterLocation(W.locations.Find(l => l.type == "event")); break;
                case "dealer": gm.EnterLocation(W.GetLocation("dealer-budget")); break;
                case "tuning": gm.EnterLocation(W.GetLocation("tune-1")); break;
                case "garage": gm.EnterLocation(W.GetLocation("garage-home")); break;
                case "parts": gm.EnterLocation(W.GetLocation("tune-1")); break;
                case "paint": shopTab = 1; gm.EnterLocation(W.GetLocation("tune-1")); break;
                case "map": gm.OpenMap(); break;
            }
        }

        void BuildArt()
        {
            if (!HasArt) return;
            artLayer = GameUI.El(root); GameUI.Abs(artLayer, 0, 0, 0, 0); artLayer.style.overflow = Overflow.Hidden; artLayer.style.backgroundColor = Color.black; artLayer.pickingMode = PickingMode.Ignore; GameUI.Show(artLayer, false);
            pictures = new VisualElement[2]; artAt = UnityEngine.Random.Range(0, art.Length);
            for (int i = 0; i < 2; i++)
            {
                var p = pictures[i] = GameUI.El(artLayer); GameUI.Abs(p, 0, 0, 0, 0); p.pickingMode = PickingMode.Ignore; p.usageHints = UsageHints.DynamicTransform;
                p.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover); p.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center); p.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center); p.style.opacity = i == 0 ? 1f : 0f;
            }
            pictures[0].style.backgroundImage = art[artAt];
        }

        // two pictures take turns: each drifts slowly closer, and the next one fades in over it
        void MoveArt(float dt)
        {
            if (artLayer == null) return;
            bool on = open && gm && gm.mode == GameManager.Mode.Menu; GameUI.Show(artLayer, on); if (!on) return;
            artTime += Mathf.Min(dt, 0.1f); float fade = Mathf.Clamp01((artTime - ArtSeconds) / ArtFade);
            if (fade > 0f && art.Length > 1) pictures[1].style.backgroundImage = art[(artAt + 1) % art.Length];
            pictures[1].style.opacity = art.Length > 1 ? Mathf.SmoothStep(0f, 1f, fade) : 0f;
            Drift(pictures[0], artTime + ArtFade); Drift(pictures[1], Mathf.Max(0f, artTime - ArtSeconds));
            if (fade >= 1f) { artAt = (artAt + 1) % art.Length; pictures[0].style.backgroundImage = art[artAt]; pictures[1].style.opacity = 0f; artTime = 0f; Drift(pictures[0], ArtFade); }
        }

        static void Drift(VisualElement p, float t) { float k = t / (ArtSeconds + 2f * ArtFade), z = 1.02f + 0.05f * k; p.style.scale = new Scale(new Vector3(z, z, 1f)); p.style.translate = new Translate(new Length(-0.8f * k, LengthUnit.Percent), 0f); }

        void Update()
        {
            MoveArt(Time.unscaledDeltaTime);
            if (!open) return;
            if (touch) GameUI.FitSafeArea(screen);
            var kb = Keyboard.current; var pad = Gamepad.current;
            bool back = (kb?.escapeKey.wasPressedThisFrame ?? false) || (pad?.buttonEast.wasPressedThisFrame ?? false);
            // the game handles Esc itself while paused (it calls Back)
            if (back && !(gm && gm.Paused && (kb?.escapeKey.wasPressedThisFrame ?? false))) { Back(); return; }
            if (tabChange != null)
            {
                if ((kb?.qKey.wasPressedThisFrame ?? false) || (pad?.leftShoulder.wasPressedThisFrame ?? false)) { tabChange(-1); return; }
                if ((kb?.eKey.wasPressedThisFrame ?? false) || (pad?.rightShoulder.wasPressedThisFrame ?? false)) { tabChange(1); return; }
            }
            if (secondary != null && Time.frameCount != builtFrame && ((kb?.xKey.wasPressedThisFrame ?? false) || (kb?.deleteKey.wasPressedThisFrame ?? false) || (pad?.buttonWest.wasPressedThisFrame ?? false))) { secondary(); return; }
            // a key press that opened this screen must not also act on it
            if (Time.frameCount != builtFrame) nav.Update(Time.unscaledDeltaTime);
        }

        // ------------------------------------------------------------ screen stack
        void Clear()
        {
            screen.Clear(); backdrop.Clear();
            nav.Clear(); nav.scroll = null; nav.selectedClass = "bt-row--sel"; nav.horizontal = false; secondary = null;
            refreshers.Clear();
            scroll = null; header = null; infoCard = null; footer = null; tabChange = null;
            builtFrame = Time.frameCount;
            GameUI.Show(root, true);
            open = true;
            CarInput.Locked = true;
        }

        public void CloseAll()
        {
            stack.Clear(); current = null;
            screen.Clear(); backdrop.Clear(); nav.Clear(); refreshers.Clear(); secondary = null;
            GameUI.Show(root, false);
            open = false;
            CarInput.Locked = false;
            if (gm && gm.Paused) gm.SetPaused(false);
        }

        void Show(Action s, bool push = true)
        {
            if (push && current != null) stack.Push((current, nav.index));
            current = s;
            s();
        }

        public void Back()
        {
            if (stack.Count > 0)
            {
                var (s, sel) = stack.Pop();
                current = s; s();
                if (sel >= 0 && sel < nav.items.Count) nav.Select(sel);
                return;
            }
            // nothing to go back to: leave the menu
            if (gm == null) return;
            if (gm.mode == GameManager.Mode.Shop) { gm.LeaveShop(); return; }
            if (gm.mode == GameManager.Mode.Menu) return;
            if (gm.Paused) { gm.SetPaused(false); return; }
            if (gm.race != null && gm.race.state == RaceSession.State.Done) { gm.EndRace(); return; }
            if (gm.mode == GameManager.Mode.Free) { gm.CancelEvent(); return; }
            CloseAll();
        }

        // rebuild the current screen in place, keeping the selection and scroll position
        void Refresh()
        {
            int sel = nav.index;
            float y = scroll != null ? scroll.scrollOffset.y : 0f;
            current?.Invoke();
            if (sel >= 0 && sel < nav.items.Count) nav.Select(sel, false);
            if (scroll != null) scroll.schedule.Execute(() => scroll.scrollOffset = new Vector2(0, y));
        }

        void RefreshValues() { foreach (var r in refreshers) r(); }

        // ------------------------------------------------------------ layout pieces
        // a titled screen: a list panel on the left, an optional info card on the right
        void Screen(string title, string subtitle = null, bool info = true, float listWidth = 760f, bool dim = false, bool backButton = true)
        {
            Clear();
            var bd = GameUI.El(backdrop, "bt-backdrop");
            bd.style.backgroundImage = GameUI.Gradient(new Color(0.015f, 0.02f, 0.03f, dim ? 0.94f : 0.88f), new Color(0.015f, 0.02f, 0.03f, dim ? 0.55f : 0.05f));
            if (info)
            {
                var bd2 = GameUI.El(backdrop, "bt-backdrop");
                bd2.style.backgroundImage = GameUI.Gradient(new Color(0.015f, 0.02f, 0.03f, 0f), new Color(0.015f, 0.02f, 0.03f, 0.7f));
                bd2.style.left = new Length(55, LengthUnit.Percent);
            }

            Header(title, subtitle, backButton);
            var body = GameUI.El(screen, "bt-body");
            body.style.justifyContent = Justify.SpaceBetween;
            var listPanel = GameUI.El(body, "bt-panel", "bt-list-panel");
            listPanel.style.width = listWidth;
            listPanel.style.alignSelf = Align.FlexStart;
            listPanel.style.maxHeight = new Length(100, LengthUnit.Percent);
            scroll = new ScrollView(ScrollViewMode.Vertical);
            scroll.AddToClassList("bt-scroll");
            scroll.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            scroll.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            scroll.mouseWheelScrollSize = 80f;
            scroll.style.flexShrink = 1;
            listPanel.Add(scroll);
            nav.scroll = scroll;
            if (info)
            {
                infoCard = GameUI.El(body, "bt-panel", "bt-info");
                infoCard.style.flexGrow = 0; infoCard.style.width = 620; infoCard.style.alignSelf = Align.FlexStart;
                GameUI.Show(infoCard, false);
            }
            if (!touch)
            {
                footer = GameUI.El(screen, "bt-footer");
                Hints(("↑ ↓", "Select"), ("ENTER", "Confirm"), ("ESC", "Back"));
            }
        }

        // the title bar: back button, title and the player's money
        void Header(string title, string subtitle, bool backButton)
        {
            header = GameUI.El(screen, "bt-header");
            if (backButton)
            {
                var back = GameUI.El(header, "bt-back");
                GameUI.Ico(back, Icon.Back, 30, Color.white, 2.6f);
                back.RegisterCallback<ClickEvent>(_ => Back());
            }
            var tcol = GameUI.El(header);
            GameUI.Lbl(tcol, title.ToUpperInvariant(), "bt-title");
            if (!string.IsNullOrEmpty(subtitle)) GameUI.Lbl(tcol, subtitle, "bt-subtitle");
            var spacer = GameUI.El(header); spacer.style.flexGrow = 1;
            if (gm && gm.career != null && gm.mode != GameManager.Mode.Menu)
            {
                var chip = GameUI.El(header, "bt-chip");
                GameUI.Ico(chip, Icon.Money, 26, GameUI.Good);
                var l = GameUI.Lbl(chip, Career.Fmt(gm.career.Money), "bt-chip-label"); l.style.color = GameUI.Good;
                refreshers.Add(() => l.text = Career.Fmt(gm.career.Money));
            }
        }

        // tabs in the title bar (Q / E or the shoulder buttons)
        void Tabs(string[] names, Icon[] icons, int active, Action<int> pick)
        {
            var tabs = GameUI.El(header, "bt-tabs");
            header.Insert(2, tabs);
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                var t = GameUI.El(tabs, "bt-tab");
                if (i == active) t.AddToClassList("bt-tab--on");
                if (icons != null) GameUI.Ico(t, icons[i], 26, i == active ? new Color(0.06f, 0.07f, 0.09f) : Color.white, 2.2f);
                GameUI.Lbl(t, names[i], "bt-tab-label");
                t.RegisterCallback<ClickEvent>(_ => { if (active != k) pick(k); });
            }
            tabChange = d => pick((active + d + names.Length) % names.Length);
        }

        // keyboard hints in the footer (PC only)
        void Hints(params (string key, string label)[] hints)
        {
            if (footer == null) return;
            footer.Clear();
            foreach (var (key, label) in hints)
            {
                var h = GameUI.El(footer, "bt-hint");
                GameUI.Lbl(h, key, "bt-key");
                GameUI.Lbl(h, label);
            }
        }

        VisualElement List => scroll != null ? scroll.contentContainer : screen;

        void Section(string text) => GameUI.Lbl(List, text.ToUpperInvariant(), "bt-section");

        class RowRef { public VisualElement el, right; public Label label, detail, value; public IconView icon; public NavList.Item item; }

        RowRef Row(string label, Action submit, string value = null, Icon icon = Icon.None, string detail = null, bool enabled = true, Action onSelect = null, VisualElement parent = null)
        {
            var r = new RowRef();
            r.el = GameUI.El(parent ?? List, "bt-row");
            if (icon != Icon.None) { r.icon = GameUI.Ico(r.el, icon, 32, GameUI.Text, 2.2f); r.icon.AddToClassList("bt-row-icon"); }
            var text = GameUI.El(r.el, "bt-row-text");
            text.pickingMode = PickingMode.Ignore;
            r.label = GameUI.Lbl(text, label, "bt-row-label");
            r.detail = GameUI.Lbl(text, detail ?? "", "bt-row-detail");
            r.detail.style.whiteSpace = WhiteSpace.Normal;
            GameUI.Show(r.detail, !string.IsNullOrEmpty(detail));
            r.right = GameUI.El(r.el); r.right.style.flexDirection = FlexDirection.Row; r.right.style.alignItems = Align.Center; r.right.style.flexShrink = 0; // the text column gives way, never the controls
            r.value = GameUI.Lbl(r.right, value ?? "", "bt-row-value");
            r.item = nav.Add(r.el, submit, null, onSelect, enabled);
            return r;
        }

        // a row of pills, one per value: click a pill or use left / right
        RowRef Pills(string label, string help, string[] values, Func<int> get, Action<int> set, Icon icon = Icon.None, int offPill = -1)
        {
            var r = Row(label, null, null, icon, help);
            r.value.RemoveFromHierarchy();
            var box = GameUI.El(r.right, "bt-pills");
            var pills = new List<Label>();
            for (int i = 0; i < values.Length; i++)
            {
                int k = i;
                var p = GameUI.Lbl(box, values[i], "bt-pill");
                p.pickingMode = PickingMode.Position;
                p.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); nav.SelectElement(r.el); if (get() != k) { set(k); RefreshValues(); } });
                pills.Add(p);
            }
            void Sync() { int v = get(); for (int i = 0; i < pills.Count; i++) { pills[i].EnableInClassList("bt-pill--on", i == v && i != offPill); pills[i].EnableInClassList("bt-pill--off-on", i == v && i == offPill); } }
            Sync();
            refreshers.Add(Sync);
            r.item.change = d => { int v = Mathf.Clamp(get() + d, 0, values.Length - 1); if (v != get()) { set(v); RefreshValues(); } };
            return r;
        }

        // a 0..1 slider (volume)
        RowRef Slider(string label, string help, Func<float> get, Action<float> set, Icon icon = Icon.None)
        {
            var r = Row(label, null, null, icon, help);
            var s = GameUI.El(r.right, "bt-slider");
            s.pickingMode = PickingMode.Position;
            var trk = GameUI.El(s, "bt-slider-track"); trk.pickingMode = PickingMode.Ignore;
            var fill = GameUI.El(trk, "bt-slider-fill");
            var knob = GameUI.El(trk, "bt-slider-knob");
            r.value.BringToFront(); r.value.style.minWidth = 70;
            void Sync() { float v = Mathf.Clamp01(get()); fill.style.width = new Length(v * 100, LengthUnit.Percent); knob.style.left = new Length(v * 100, LengthUnit.Percent); r.value.text = Mathf.RoundToInt(v * 100) + "%"; }
            void FromPointer(Vector3 local) { float w = s.layout.width; if (w <= 0) return; set(Mathf.Round(Mathf.Clamp01(local.x / w) * 20f) / 20f); RefreshValues(); }
            s.RegisterCallback<PointerDownEvent>(e => { s.CapturePointer(e.pointerId); FromPointer(e.localPosition); e.StopPropagation(); });
            s.RegisterCallback<PointerMoveEvent>(e => { if (s.HasPointerCapture(e.pointerId)) FromPointer(e.localPosition); });
            s.RegisterCallback<PointerUpEvent>(e => { if (s.HasPointerCapture(e.pointerId)) s.ReleasePointer(e.pointerId); });
            s.RegisterCallback<ClickEvent>(e => e.StopPropagation());
            Sync(); refreshers.Add(Sync);
            r.item.change = d => { set(Mathf.Clamp01(Mathf.Round((get() + d * 0.1f) * 10f) / 10f)); RefreshValues(); };
            return r;
        }

        RowRef Swatch(string label, Color c, Action submit, string value, Action onSelect)
        {
            var r = Row(label, submit, value, Icon.None, null, true, onSelect);
            var sw = new VisualElement(); sw.AddToClassList("bt-swatch"); sw.style.backgroundColor = c; sw.pickingMode = PickingMode.Ignore;
            r.el.Insert(0, sw);
            return r;
        }

        // ------------------------------------------------------------ info card
        void HideInfo() { if (infoCard != null) GameUI.Show(infoCard, false); }

        VisualElement Info(string title, string sub = null, string text = null, string tag = null)
        {
            if (infoCard == null) return null;
            infoCard.Clear();
            GameUI.Show(infoCard, true);
            var tr = GameUI.El(infoCard); tr.style.flexDirection = FlexDirection.Row; tr.style.alignItems = Align.Center;
            var t = GameUI.Lbl(tr, title, "bt-info-title"); t.style.flexShrink = 1; t.style.whiteSpace = WhiteSpace.Normal;
            if (tag != null) { var tg = GameUI.Lbl(tr, tag, "hud-tier"); tg.style.fontSize = 20; }
            if (!string.IsNullOrEmpty(sub)) GameUI.Lbl(infoCard, sub, "bt-subtitle");
            if (!string.IsNullOrEmpty(text)) GameUI.Lbl(infoCard, text, "bt-info-text");
            return infoCard;
        }

        void InfoText(string text) { if (infoCard == null) return; GameUI.Lbl(infoCard, text, "bt-info-text"); }

        void Stats(Vector4 st, Vector4? cmp = null)
        {
            if (infoCard == null) return;
            var box = GameUI.El(infoCard); box.style.marginTop = 18;
            string[] names = { "SPEED", "ACCEL", "HANDLING", "NITRO" };
            for (int i = 0; i < 4; i++)
            {
                var row = GameUI.El(box, "bt-stat");
                GameUI.Lbl(row, names[i], "bt-stat-label");
                var tr = GameUI.El(row, "bt-stat-track");
                float a = Mathf.Clamp01(st[i]);
                if (cmp.HasValue)
                {
                    float b = Mathf.Clamp01(cmp.Value[i]);
                    if (b > a + 0.002f) { var n = GameUI.El(tr, "bt-stat-fill", "bt-stat-fill--new"); n.style.width = new Length(b * 100, LengthUnit.Percent); }
                    var f = GameUI.El(tr, "bt-stat-fill"); f.style.width = new Length(Mathf.Min(a, b) * 100, LengthUnit.Percent);
                    if (b < a - 0.002f) { var lost = GameUI.El(tr, "bt-stat-fill"); lost.style.left = new Length(b * 100, LengthUnit.Percent); lost.style.width = new Length((a - b) * 100, LengthUnit.Percent); lost.style.backgroundColor = new Color(1f, 0.33f, 0.3f, 0.6f); }
                }
                else { var f = GameUI.El(tr, "bt-stat-fill"); f.style.width = new Length(a * 100, LengthUnit.Percent); }
            }
        }

        static Vector4 StatsOf(CarSpec spec, CarPhysics P)
        {
            var tmp = ScriptableObject.CreateInstance<CarSpec>(); tmp.physics = P; tmp.body = spec.body;
            var st = tmp.Stats;
            Destroy(tmp);
            return st;
        }

        // the car card: name, class, tier, power / weight / top speed and the stat bars
        void CarInfo(CarSpec spec, CarPhysics P = null, string extra = null, CarPhysics compare = null)
        {
            P ??= spec.physics;
            var shown = compare ?? P;
            int pi = CarSpec.PIOf(shown, spec.body.wheelRadius);
            float kw = shown.torque * shown.peakRpm / 9549f;
            int top = CarSpec.TopSpeedOf(shown, spec.body.wheelRadius);
            Info(spec.displayName.ToUpperInvariant(), spec.carClass, null, $"TIER {CarRoster.TierOfPI(pi)} · PI {pi}");
            var facts = GameUI.El(infoCard); facts.style.flexDirection = FlexDirection.Row; facts.style.marginTop = 18;
            Fact(facts, Mathf.RoundToInt(kw * 1.36f).ToString(), "HP");
            Fact(facts, Mathf.RoundToInt(shown.mass).ToString(), "KG");
            Fact(facts, top.ToString(), "KM/H");
            Stats(StatsOf(spec, P), compare != null ? StatsOf(spec, compare) : (Vector4?)null);
            if (!string.IsNullOrEmpty(extra)) InfoText(extra);
        }

        static void Fact(VisualElement parent, string value, string unit)
        {
            var f = GameUI.El(parent); f.style.marginRight = 40;
            var v = GameUI.Lbl(f, value, "hud-big"); v.style.fontSize = 40;
            GameUI.Lbl(f, unit, "hud-label");
        }

        // ------------------------------------------------------------ main menu
        public void OpenMain()
        {
            stack.Clear();
            Show(() =>
            {
                Clear();
                nav.selectedClass = "bt-nav--sel";
                var bd = GameUI.El(backdrop, "bt-backdrop");
                bd.style.backgroundImage = GameUI.Gradient(new Color(0.01f, 0.012f, 0.02f, 0.92f), new Color(0.01f, 0.012f, 0.02f, 0f));
                bd.style.right = new Length(30, LengthUnit.Percent);
                var bottom = GameUI.El(backdrop, "bt-backdrop");
                bottom.style.backgroundImage = GameUI.Gradient(new Color(0, 0, 0, 0), new Color(0.01f, 0.012f, 0.02f, 0.6f), true);
                bottom.style.top = new Length(60, LengthUnit.Percent);
                bottom.style.scale = new Scale(new Vector3(1, -1, 1));

                var logo = GameUI.El(screen, "bt-logo");
                var mark = GameUI.El(logo);
                mark.style.width = 132; mark.style.height = 132;
                mark.style.borderTopLeftRadius = mark.style.borderTopRightRadius = mark.style.borderBottomLeftRadius = mark.style.borderBottomRightRadius = 30;
                mark.style.backgroundColor = GameUI.Accent;
                mark.style.alignItems = Align.Center; mark.style.justifyContent = Justify.Center;
                GameUI.Ico(mark, Icon.Wheel, 96, Color.white, 2.2f);
                var words = GameUI.El(logo);
                GameUI.Lbl(words, "BURNING TIRES", "bt-logo-title");
                GameUI.Lbl(words, "STREET RACING", "bt-logo-sub");

                var menu = GameUI.El(screen, "bt-main-nav");
                VisualElement Nav(string label, Icon icon, Action a)
                {
                    var b = GameUI.El(menu, "bt-nav");
                    GameUI.Ico(b, icon, 34, Color.white, 2.4f);
                    GameUI.Lbl(b, label.ToUpperInvariant(), "bt-nav-label");
                    nav.Add(b, a);
                    return b;
                }
                if (Career.HasSave) Nav("Continue", Icon.Play, () => { gm.EnterCity(false); });
                Nav("New career", Icon.Flag, () =>
                {
                    if (Career.HasSave) Confirm("Start a new career?", "Your current save will be replaced.", () => gm.EnterCity(true));
                    else gm.EnterCity(true);
                });
                Nav("Settings", Icon.Settings, OpenSettings);
                Nav("Controls", Icon.Controls, OpenControls);
                if (!Application.isMobilePlatform) Nav("Quit", Icon.Exit, Application.Quit);
                GameUI.Lbl(screen, "v" + Application.version + "  ·  original designs, no real brands", "bt-version");
                if (!touch)
                {
                    footer = GameUI.El(screen, "bt-footer");
                    footer.style.left = 96; footer.style.right = StyleKeyword.Auto;
                    Hints(("↑ ↓", "Select"), ("ENTER", "Confirm"));
                }
                nav.SelectFirst();
            }, false);
        }

        void Confirm(string title, string text, Action yes)
        {
            Show(() =>
            {
                Clear();
                GameUI.El(backdrop, "bt-modal-dim");
                var dimEl = GameUI.El(screen, "bt-modal-dim"); dimEl.style.backgroundColor = Color.clear;
                var m = GameUI.El(dimEl, "bt-panel", "bt-panel-solid", "bt-modal");
                GameUI.Lbl(m, title, "bt-info-title");
                var t = GameUI.Lbl(m, text, "bt-info-text"); t.style.marginBottom = 28;
                Row("Yes", () => { stack.Clear(); current = null; yes(); }, null, Icon.Check, null, true, null, m);
                Row("No", Back, null, Icon.Back, null, true, null, m);
                if (!touch) { footer = GameUI.El(screen, "bt-footer"); Hints(("↑ ↓", "Select"), ("ENTER", "Confirm"), ("ESC", "Back")); }
                nav.Select(1);
            });
        }

        // ------------------------------------------------------------ pause
        public void OpenPause()
        {
            stack.Clear();
            Show(() =>
            {
                Screen("Paused", gm.race != null ? gm.race.ev.name : "Free roam", false, 640f, true);
                Row("Resume", () => gm.SetPaused(false), null, Icon.Play);
                if (gm.race != null && gm.race.state != RaceSession.State.Done)
                {
                    var loc = gm.race.loc;
                    Row("Restart race", () => { gm.SetPaused(false); gm.race.Abandon(); gm.RetryRace(loc); }, null, Icon.Reset);
                    Row("Quit race", () => { gm.SetPaused(false); gm.race.Abandon(); gm.EndRace(); }, null, Icon.Flag);
                }
                else Row("Reset car", () => { gm.SetPaused(false); CarInput.RecoverOverride?.Invoke(gm.player); }, null, Icon.Reset);
                Row("City map", OpenMap, null, Icon.Map);
                Row("Settings", OpenSettings, null, Icon.Settings);
                Row("Controls", OpenControls, null, Icon.Controls);
                Row("Save and quit to menu", () => gm.QuitToMenu(), null, Icon.Exit);
                if (!Application.isMobilePlatform) Row("Quit game", () => { gm.Persist(); Application.Quit(); }, null, Icon.Exit);
                nav.SelectFirst();
            }, false);
        }

        // ------------------------------------------------------------ settings
        static readonly string[] TabNames = { "Graphics", "Display", "Sound" };
        static readonly Icon[] TabIcons = { Icon.Graphics, Icon.Display, Icon.Sound };

        void OpenSettings() => Show(SettingsScreen);

        void SettingsScreen()
        {
            var s = GraphicsOptions.EnsureLoaded();
            Screen("Settings", null, false, touch ? 1700f : 1460f);
            // tabs in the header
            Tabs(TabNames, TabIcons, settingsTab, k => { settingsTab = k; current(); });
            Hints(("Q / E", "Tabs"), ("↑ ↓", "Select"), ("← →", "Change"), ("ESC", "Back"));

            void Changed(bool custom = true)
            {
                if (custom && s.preset != GraphicsPreset.Mobile) s.preset = GraphicsPreset.Custom;
                gm.graphics.Apply(s); s.Save();
            }
            RowRef Opt(string label, string help, string[] values, Func<int> get, Action<int> set, bool custom = true, int offPill = -1)
                => Pills(label, help, values, get, i => { set(i); Changed(custom); }, Icon.None, offPill);

            if (settingsTab == 0)
            {
                // presets: the phone build also offers its own Mobile preset
                var presets = new List<GraphicsPreset>();
                if (Application.isMobilePlatform) presets.Add(GraphicsPreset.Mobile);
                presets.AddRange(new[] { GraphicsPreset.Low, GraphicsPreset.Medium, GraphicsPreset.High, GraphicsPreset.Ultra });
                var names = presets.ConvertAll(p => p.ToString()).ToArray();
                Section("Preset");
                var pr = Pills("Quality preset", "Sets every option below at once. Changing any one option makes the preset Custom.", names,
                    () => presets.IndexOf(s.preset), i => { s.ApplyPreset(presets[i]); gm.graphics.Apply(s); s.Save(); RefreshValues(); });
                refreshers.Add(() => pr.label.text = s.preset == GraphicsPreset.Custom ? "Quality preset · Custom" : "Quality preset");
                pr.label.text = s.preset == GraphicsPreset.Custom ? "Quality preset · Custom" : "Quality preset";
                Section("Options");
                foreach (var o in GameSettings.Options)
                {
                    if (o.pcOnly && Application.isMobilePlatform) continue;
                    var opt = o;
                    int off = o.canBeOff ? 1 : 0;
                    var labels = new string[4 + off];
                    if (off == 1) labels[0] = "Off";
                    for (int k = 0; k < 4; k++) labels[k + off] = GraphicsOption.Levels[k];
                    var row = Opt(o.name, o.help, labels, () => opt.get(s) + off, i => opt.set(s, i - off), true, off == 1 ? 0 : -1);
                    // what the chosen level does, under the help text
                    void Detail() { int v = opt.get(s); string d = v < 0 ? "Off" : opt.detail?.Invoke(v); row.detail.text = string.IsNullOrEmpty(d) ? o.help : $"{o.help}  <color=#ff9a66>{d}</color>"; }
                    Detail(); refreshers.Add(Detail);
                }
                Section("World");
                Opt("City life", "Number of traffic cars and people on the streets.", GraphicsOption.Levels, () => s.cityLife, i => s.cityLife = i);
                Opt("Show FPS", "Frame rate readout" + (touch ? "." : " (also F3)."), new[] { "Off", "On" }, () => s.showFps ? 1 : 0, i => s.showFps = i == 1, false, 0);
            }
            else if (settingsTab == 1)
            {
                if (!Application.isMobilePlatform)
                {
                    Opt("Resolution", "16:9 resolutions. The interface is laid out at 1080p and scales with the height.", GameSettings.Resolutions, () => s.resolution, i => s.resolution = i, false);
                    Opt("Display mode", "Borderless is a fullscreen window; Fullscreen takes exclusive control of the display.", new[] { "Windowed", "Borderless", "Fullscreen" }, () => s.displayMode, i => s.displayMode = i, false);
                    Opt("VSync", "Syncs frames to the display refresh: no tearing, a little more latency.", new[] { "Off", "On" }, () => s.vsync ? 1 : 0, i => s.vsync = i == 1, false, 0);
                }
                Opt("Render scale", "Renders fewer pixels and upscales with AMD FSR 1. Lower is faster.", new[] { "50%", "60%", "70%", "80%", "90%", "100%" },
                    () => Mathf.Clamp((s.renderScale - 50) / 10, 0, 5), i => s.renderScale = 50 + i * 10);
            }
            else
            {
                void Vol() { gm.graphics.Apply(s); s.Save(); }
                Slider("Master volume", "Overall volume.", () => s.masterVolume, v => { s.masterVolume = v; Vol(); }, Icon.Sound);
                Slider("Effects volume", "Engines, tyres, crashes and sirens.", () => s.effectsVolume, v => { s.effectsVolume = v; Vol(); }, Icon.Car);
            }
            nav.SelectFirst();
        }

        void OpenControls()
        {
            Show(() =>
            {
                Screen("Controls", touch ? "Touch" : "Keyboard and gamepad", false, 1300f);
                if (touch)
                {
                    Section("Driving");
                    Bind("◀  ▶", "Steer: the two round buttons at the bottom left");
                    Bind("GAS", "Accelerate: the tall pedal at the bottom right");
                    Bind("BRAKE", "Brake, and reverse when stopped");
                    Bind("NOS", "Nitro: the bolt button above the steering buttons");
                    Bind("P", "Handbrake");
                    Section("Other");
                    Bind("II", "Pause: top right");
                    Bind("CAM", "Change the camera");
                    Bind("↺", "Reset the car onto the road");
                    Bind("MAP", "Tap the round map to open the city map");
                    Bind("ENTER", "Tap the card that shows near a garage, shop or race");
                }
                else
                {
                    Section("Keyboard");
                    Bind("W", "Accelerate"); Bind("S", "Brake, reverse"); Bind("A  D", "Steer");
                    Bind("LEFT SHIFT", "Nitro"); Bind("SPACE", "Handbrake"); Bind("H", "Horn"); Bind("L", "Headlights");
                    Bind("C", "Change the camera"); Bind("↑  ↓  ←  →", "Hold to look: front, rear, left, right");
                    Bind("ENTER  E", "Enter a location"); Bind("M", "City map"); Bind("R", "Reset the car onto the road"); Bind("ESC", "Pause");
                    Bind("F3", "Frame rate, then details"); Bind("F5  –  F8", "Graphics presets");
                    Section("Gamepad");
                    Bind("RT  LT", "Throttle, brake"); Bind("LEFT STICK", "Steer"); Bind("A", "Handbrake"); Bind("B  RB", "Nitro");
                    Bind("RIGHT STICK", "Look around"); Bind("L3", "Horn"); Bind("Y", "Enter a location"); Bind("BACK", "Reset the car"); Bind("R3", "Camera"); Bind("START", "Pause");
                }
                Hints(("ESC", "Back"));
            });
        }

        void Bind(string keys, string action)
        {
            var r = GameUI.El(List, "bt-row");
            r.style.minHeight = 60;
            var ks = GameUI.El(r); ks.style.flexDirection = FlexDirection.Row; ks.style.width = 360;
            foreach (var k in keys.Split(new[] { "  " }, StringSplitOptions.RemoveEmptyEntries)) GameUI.Lbl(ks, k, "bt-key");
            GameUI.Lbl(r, action, "bt-row-label").style.fontSize = 24;
        }

        // ------------------------------------------------------------ race event
        public void OpenEvent(CityLayout.Location loc)
        {
            stack.Clear();
            Show(() =>
            {
                var e = loc.ev; var d = e.Difficulty; var c = gm.career;
                var route = new RaceRoute(CityLayout.Get(), loc.plan, e);
                bool night = GameManager.IsNight(gm.Hour);
                Screen(e.name, $"Tier {e.tier} race · {d.label}" + (night ? " · night" : ""), true, 640f, true);
                Info(e.name.ToUpperInvariant(), $"{route.length / 1000f:F1} km · {route.laps} lap{(route.laps > 1 ? "s" : "")} · {route.corners} corners{(route.bridges ? " · bridge" : "")}{(route.sky ? " · skyway" : "")}", null, "TIER " + e.tier);
                var facts = GameUI.El(infoCard); facts.style.flexDirection = FlexDirection.Row; facts.style.marginTop = 18;
                Fact(facts, Career.Fmt(e.reward), "1ST PRIZE");
                Fact(facts, d.opponents.ToString(), "RIVALS");
                Fact(facts, d.label.ToUpperInvariant(), "DIFFICULTY");
                InfoText($"2nd {Career.Fmt(e.reward * CareerData.Payout[1])} · 3rd {Career.Fmt(e.reward * CareerData.Payout[2])}\n" +
                         (c.IsFirstWin(e) ? $"<color=#ffd060>First win bonus +{Career.Fmt(e.reward * 0.5f)}</color>" : $"Won {c.Wins(e)}×") +
                         $"\nYour car: Tier {c.Tier(gm.owned)} · PI {c.PI(gm.owned)}");
                if (night)
                {
                    var warn = GameUI.El(infoCard); warn.style.flexDirection = FlexDirection.Row; warn.style.marginTop = 20; warn.style.alignItems = Align.Center;
                    warn.style.backgroundColor = new Color(0.5f, 0.06f, 0.06f, 0.5f);
                    warn.style.paddingLeft = warn.style.paddingRight = 18; warn.style.paddingTop = warn.style.paddingBottom = 14;
                    warn.style.borderTopLeftRadius = warn.style.borderTopRightRadius = warn.style.borderBottomLeftRadius = warn.style.borderBottomRightRadius = 12;
                    GameUI.Ico(warn, Icon.Police, 40, Color.white);
                    var wl = GameUI.Lbl(warn, "Night race: the police join. Escape them after the finish to get paid, or pay a fine if busted.", "bt-info-text");
                    wl.style.marginTop = 0; wl.style.marginLeft = 16; wl.style.flexShrink = 1;
                }
                Row("Start race", () => gm.LoadRace(loc), null, Icon.Flag);
                Row("Back", () => gm.CancelEvent(), null, Icon.Back);
                nav.SelectFirst();
            }, false);
        }

        public void OpenResults(RaceSession r)
        {
            stack.Clear();
            Show(() =>
            {
                string head = r.finishPlace > 0 ? (r.finishPlace == 1 ? "Victory" : $"Finished {RaceSession.Ordinal(r.finishPlace)}") : r.finishPlace < 0 ? "Busted" : "Did not finish";
                Screen(head, r.ev.name, true, 640f, true, false);
                Info("RESULTS", $"Best lap {RaceSession.Time(r.playerRacer.bestLap)}");
                var list2 = r.Standings();
                for (int i = 0; i < list2.Count; i++)
                {
                    var x = list2[i];
                    var row = GameUI.El(infoCard, "hud-standing");
                    row.style.height = 52; row.style.marginTop = 6;
                    if (x.player) row.AddToClassList("hud-standing--you");
                    var pos = GameUI.Lbl(row, (i + 1).ToString(), "hud-standing-pos"); pos.style.fontSize = 24; pos.style.width = 44;
                    if (i == 0) pos.style.color = GameUI.Gold;
                    var nm = GameUI.Lbl(row, x.player ? "YOU" : x.name, "hud-standing-name"); nm.style.fontSize = 24;
                    GameUI.Lbl(row, x.finished ? RaceSession.Time(x.finishTime) : x.dnf ? "DNF" : "—", "hud-standing-name").style.flexGrow = 0;
                }
                var prize = GameUI.Lbl(infoCard, r.prize >= 0 ? "+" + Career.Fmt(r.prize) : "-" + Career.Fmt(-r.prize), "hud-big");
                prize.style.fontSize = 64; prize.style.marginTop = 20; prize.style.color = r.prize >= 0 ? GameUI.Good : GameUI.Bad;
                if (!string.IsNullOrEmpty(r.resultNote)) InfoText(r.resultNote);
                Row("Continue", () => gm.EndRace(), null, Icon.Play);
                var loc = r.loc;
                Row("Race again", () => gm.RetryRace(loc), null, Icon.Reset, null, gm.career.CanEnter(r.ev));
                Hints(("↑ ↓", "Select"), ("ENTER", "Confirm"));
                nav.SelectFirst();
            }, false);
        }
    }
}
