using System;
using System.Collections;
using BurningTires.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace BurningTires.UI
{
    // The layer above everything, alive for the whole run (it starts in the Boot scene): loading
    // screens (artwork, a turning wheel, a progress bar, a driving tip, "Made with Unity"), quick
    // fades to black, and the FPS readout, which stays visible over the HUD and the menus.
    public class Overlay : MonoBehaviour
    {
        public static Overlay Instance { get; private set; }
        // a loading screen is up: the game holds races and sound
        public static bool Busy { get; private set; }

        public PanelSettings panelSettings;
        public StyleSheet styleSheet;
        [Tooltip("Artwork: 0 the start of the game, 1 free roam, 2 races.")]
        public Texture2D[] art;

        VisualElement root, loading, picture, fill, black, safe;
        Label title, tip, fps, detail;
        Spinner spinner;
        bool touch, details;
        int frames; float time, worst;

        static readonly string[] Tips =
        {
            "Lift off before the corner, not in it. Full throttle only when the wheel is straight.",
            "Drifting refills your nitro.",
            "Racing at night pays the same, but the police join in.",
            "Your car's tier decides which races you can enter. Tuning can move it up a tier.",
            "A battered car loses power. Any tuning shop can repair it.",
            "Hard corners ahead? Brake early and let the car settle before you turn.",
            "Break the line of sight to lose the police. Alleys and bridges help.",
            "Sell a car at any garage when you need cash for the next one.",
        };
        static readonly string[] TipsPc = { "Hold the arrow keys to look around the car.", "Press M for the city map.", "Press H for the horn. People step back when they hear it." };

        void Awake()
        {
            if (Instance) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            touch = GameUI.Touch;
            GameUI.MakeDocument(gameObject, panelSettings, styleSheet, 100, out root);
            Build();
        }

        void Build()
        {
            loading = GameUI.El(root);
            GameUI.Abs(loading, 0, 0, 0, 0);
            loading.style.backgroundColor = new Color(0.02f, 0.022f, 0.03f);
            loading.pickingMode = PickingMode.Position; // swallows clicks meant for the menu below
            picture = GameUI.El(loading);
            GameUI.Abs(picture, 0, 0, 0, 0);
            picture.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover);
            picture.style.backgroundPositionX = new BackgroundPosition(BackgroundPositionKeyword.Center);
            picture.style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Center);
            // the picture darkens toward the bottom, where the text sits
            var shade = GameUI.El(loading);
            GameUI.Abs(shade, 0, null, 0, 0);
            shade.style.height = new Length(55, LengthUnit.Percent);
            shade.style.backgroundImage = GameUI.Gradient(new Color(0.01f, 0.012f, 0.02f, 0.95f), new Color(0.01f, 0.012f, 0.02f, 0f), true);

            safe = GameUI.El(loading);
            GameUI.Abs(safe, 0, 0, 0, 0);
            var logo = GameUI.El(safe, "bt-logo");
            var mark = GameUI.El(logo);
            mark.style.width = mark.style.height = 92;
            mark.style.borderTopLeftRadius = mark.style.borderTopRightRadius = mark.style.borderBottomLeftRadius = mark.style.borderBottomRightRadius = 22;
            mark.style.backgroundColor = GameUI.Accent;
            mark.style.alignItems = Align.Center; mark.style.justifyContent = Justify.Center;
            GameUI.Ico(mark, Icon.Wheel, 66, Color.white, 2.2f);
            var words = GameUI.Lbl(logo, "BURNING TIRES", "bt-logo-title");
            words.style.fontSize = 72;

            var row = GameUI.El(safe);
            GameUI.Abs(row, 96, null, 96, 92);
            row.style.flexDirection = FlexDirection.Row; row.style.alignItems = Align.Center;
            spinner = new Spinner(104);
            row.Add(spinner);
            var col = GameUI.El(row); col.style.marginLeft = 34; col.style.flexGrow = 1; col.style.flexShrink = 1;
            title = GameUI.Lbl(col, "", "bt-load-title");
            tip = GameUI.Lbl(col, "", "bt-load-tip");
            var unity = GameUI.Lbl(row, "Made with Unity", "bt-load-unity");
            unity.style.alignSelf = Align.FlexEnd;
            var track = GameUI.El(safe);
            GameUI.Abs(track, 96, null, 96, 56, null, 5);
            track.style.backgroundColor = new Color(1, 1, 1, 0.12f);
            fill = GameUI.El(track);
            GameUI.Abs(fill, 0, 0, null, 0);
            fill.style.backgroundColor = GameUI.Accent;
            GameUI.Show(loading, false);

            black = GameUI.El(root);
            GameUI.Abs(black, 0, 0, 0, 0);
            black.style.backgroundColor = Color.black;
            black.pickingMode = PickingMode.Ignore;
            GameUI.Show(black, false);

            // the frame rate: top right (left of the pause button on phones)
            var box = GameUI.El(root); box.name = "fps";
            fpsBox = box;
            GameUI.Abs(box, null, touch ? 58 : 10, touch ? 160 : 14);
            box.style.alignItems = Align.FlexEnd;
            box.pickingMode = PickingMode.Ignore;
            fps = GameUI.Lbl(box, "", "bt-fps");
            detail = GameUI.Lbl(box, "", "bt-fps-detail");
        }
        VisualElement fpsBox;

        // ------------------------------------------------------------ frame rate
        void Update()
        {
            if (touch)
            {
                GameUI.FitSafeArea(safe);
                // follow the safe area like the HUD does, so it stays beside the pause button
                if (root.panel != null && Screen.width > 0)
                {
                    float s = root.panel.visualTree.layout.width / Screen.width;
                    if (!float.IsNaN(s)) fpsBox.style.right = 160 + (Screen.width - Screen.safeArea.xMax) * s;
                    var gm = Game.GameManager.Instance;
                    fpsBox.style.top = gm && gm.menus && gm.menus.IsOpen ? 8 : 60; // menus have their own header there
                }
            }
            var set = GraphicsOptions.Settings;
            var kb = Keyboard.current;
            if (set != null && kb != null && kb.f3Key.wasPressedThisFrame)
            {
                // F3: off, frame rate, frame rate with details
                if (!set.showFps) { set.showFps = true; details = false; }
                else if (!details) details = true;
                else { set.showFps = false; details = false; }
                set.Save();
            }
            bool on = set != null && set.showFps && !Busy && !Game.GameManager.Has("-bt-nohud");
            GameUI.Show(fpsBox, on);
            frames++; time += Time.unscaledDeltaTime; worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if (time < 0.5f) return;
            float f = frames / time;
            if (on)
            {
                fps.text = $"{f:F0} FPS";
                fps.style.color = f >= 55f ? GameUI.Good : f >= 28f ? GameUI.Gold : GameUI.Bad;
                GameUI.Show(detail, details && !touch);
                detail.text = $"worst {worst * 1000f:F1} ms  ·  {set.preset}  ·  {SystemInfo.graphicsDeviceType}  ·  {Screen.width}×{Screen.height}";
            }
            frames = 0; time = 0f; worst = 0f;
        }

        // ------------------------------------------------------------ loading
        public void Show(string heading, int picture01)
        {
            Busy = true;
            AudioListener.pause = true;
            GameUI.Show(loading, true);
            loading.style.opacity = 1f;
            if (art != null && art.Length > 0) picture.style.backgroundImage = art[Mathf.Clamp(picture01, 0, art.Length - 1)];
            title.text = heading.ToUpperInvariant();
            int n = Tips.Length + (touch ? 0 : TipsPc.Length);
            int k = UnityEngine.Random.Range(0, n);
            tip.text = k < Tips.Length ? Tips[k] : TipsPc[k - Tips.Length];
            Progress(0f);
            spinner.Running = true;
        }

        public void Progress(float p) => fill.style.width = new Length(Mathf.Clamp01(p) * 100f, LengthUnit.Percent);

        public IEnumerator Hide()
        {
            Progress(1f);
            Busy = false;
            AudioListener.pause = Time.timeScale == 0f;
            for (float t = 0f; t < 0.45f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                loading.style.opacity = 1f - Mathf.SmoothStep(0f, 1f, t / 0.45f);
                yield return null;
            }
            GameUI.Show(loading, false);
            spinner.Running = false;
        }

        // Runs work behind a loading screen. minTime keeps it up long enough to read.
        public static void Load(string heading, int picture, Action work, float minTime = 1.6f)
        {
            if (!Instance || Skip) { work(); return; }
            if (Busy) return;
            Instance.StartCoroutine(Instance.LoadRoutine(heading, picture, work, minTime));
        }

        // test runs load at once, unless they ask for the screen (-bt-loading)
        static bool Skip => Game.GameManager.Instance && Game.GameManager.Instance.TestMode && !Game.GameManager.Has("-bt-loading");

        IEnumerator LoadRoutine(string heading, int pic, Action work, float minTime)
        {
            Show(heading, pic);
            float start = Time.realtimeSinceStartup;
            yield return null; yield return null; // let the screen draw before the work blocks a frame
            Progress(0.25f);
            yield return null;
            work();
            Progress(0.7f);
            // a few frames for the first-draw work of the new scene, then the reading time
            for (int i = 0; i < 6; i++) yield return null;
            // and the part of the world around the car
            var st = World.WorldStream.Instance; var gm = Game.GameManager.Instance;
            while (st && Time.realtimeSinceStartup - start < 40f) { float k = st.Ready(gm && gm.player ? gm.player.transform.position : Camera.main ? Camera.main.transform.position : Vector3.zero); if (k >= 1f) break; Progress(0.7f + 0.25f * k); yield return null; }
            while (Time.realtimeSinceStartup - start < minTime)
            {
                Progress(Mathf.Lerp(0.7f, 1f, (Time.realtimeSinceStartup - start) / minTime));
                yield return null;
            }
            yield return Hide();
        }

        // a quick cut through black (going in and out of a shop)
        public static void Fade(Action work)
        {
            if (!Instance || Skip) { work(); return; }
            Instance.StartCoroutine(Instance.FadeRoutine(work));
        }

        bool fading;
        IEnumerator FadeRoutine(Action work)
        {
            if (fading) yield break;
            fading = true;
            GameUI.Show(black, true);
            black.pickingMode = PickingMode.Position;
            for (float t = 0f; t < 0.22f; t += Time.unscaledDeltaTime) { black.style.opacity = t / 0.22f; yield return null; }
            black.style.opacity = 1f;
            yield return null;
            work();
            yield return null; yield return null;
            fading = false;
            black.pickingMode = PickingMode.Ignore;
            for (float t = 0f; t < 0.3f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) { black.style.opacity = 1f - t / 0.3f; yield return null; }
            GameUI.Show(black, false);
        }

        // a car wheel turning inside a sweeping arc
        class Spinner : VisualElement
        {
            public bool Running;
            readonly IconView wheel;
            readonly float size;
            float angle;

            public Spinner(float s)
            {
                size = s;
                style.width = s; style.height = s; style.flexShrink = 0;
                style.alignItems = Align.Center; style.justifyContent = Justify.Center;
                wheel = GameUI.Ico(this, Icon.Wheel, s * 0.62f, Color.white, 2f);
                generateVisualContent += Draw;
                schedule.Execute(() =>
                {
                    if (!Running) return;
                    angle = Mathf.Repeat(Time.realtimeSinceStartup * 260f, 360f);
                    wheel.style.rotate = new Rotate(new Angle(angle * 1.4f));
                    MarkDirtyRepaint();
                }).Every(16);
            }

            void Draw(MeshGenerationContext ctx)
            {
                var p = ctx.painter2D;
                var c = new Vector2(size / 2, size / 2);
                float r = size / 2 - 5f;
                p.lineCap = LineCap.Round;
                p.lineWidth = 6f;
                p.strokeColor = new Color(1, 1, 1, 0.14f);
                p.BeginPath(); p.Arc(c, r, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
                float sweep = 90f + 70f * Mathf.Sin(Time.realtimeSinceStartup * 3f);
                p.strokeColor = GameUI.Accent;
                p.BeginPath(); p.Arc(c, r, Angle.Degrees(angle), Angle.Degrees(angle + sweep)); p.Stroke();
            }
        }
    }
}
