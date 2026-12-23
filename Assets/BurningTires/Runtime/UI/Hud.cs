using System.Collections.Generic;
using BurningTires.Game;
using BurningTires.Vehicles;
using BurningTires.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace BurningTires.UI
{
    // The driving HUD (UI Toolkit, laid out at 1920x1080 and scaled by the screen height):
    // a car card (name, tier, money, clock, condition), a round speedometer with rev and nitro
    // arcs, a rotating round minimap with location icons, traffic, rivals, police and the race
    // route, location prompts, toasts, the race panel and the police banner. Phones get their
    // own layout with touch controls and a pause button.
    public class Hud : MonoBehaviour
    {
        public VehicleController car;
        public RaceSession race;
        public string carName = "";
        [Tooltip("Baked by the scene builder; built at start when missing.")]
        public Texture2D minimap;
        public PanelSettings panelSettings;
        public StyleSheet styleSheet;

        VisualElement root, safeRoot, mapRoot, mapImage, promptBox, racePanel, policePanel, standingsBox, policeFill, healthFill, carCard, pauseBtn;
        Label carTitle, tierLabel, moneyLabel, clockLabel, toast, countdown, posLabel, posOf, lapLabel, timeLabel, bestLabel, offRoute, policeText, promptTitle, promptText, promptKey;
        IconView promptIcon;
        VisualElement promptIconBox;
        Gauge gauge;
        MapOverlay overlay;
        TouchControls touch;
        bool touchMode;
        float toastTime, countScale = 1f;
        string lastCount = "";
        CityLayout W;
        CityLayout.Location promptLoc;

        void Awake()
        {
            touchMode = GameUI.Touch;
            GameUI.MakeDocument(gameObject, panelSettings, styleSheet, 0, out root);
            safeRoot = GameUI.El(root);
            GameUI.Abs(safeRoot, 0, 0, 0, 0);
            safeRoot.pickingMode = PickingMode.Ignore;
            Build();
        }

        void Start()
        {
            W = CityLayout.Get();
            if (mapImage != null) mapImage.style.backgroundImage = minimap ? minimap : Minimap.Build(W);
        }

        // ------------------------------------------------------------ layout
        void Build()
        {
            float mapSize = touchMode ? 250f : 300f;
            // car card: top left (beside the minimap on phones)
            carCard = GameUI.El(safeRoot, "bt-glass");
            GameUI.Abs(carCard, touchMode ? 40 + mapSize + 24 : 48, touchMode ? 36 : 40);
            carCard.style.paddingLeft = 22; carCard.style.paddingRight = 24; carCard.style.paddingTop = 14; carCard.style.paddingBottom = 16;
            carCard.pickingMode = PickingMode.Ignore;
            var titleRow = GameUI.El(carCard); titleRow.style.flexDirection = FlexDirection.Row; titleRow.style.alignItems = Align.Center;
            GameUI.Ico(titleRow, Icon.Car, 30, GameUI.AccentSoft);
            carTitle = GameUI.Lbl(titleRow, "", "hud-value"); carTitle.style.marginLeft = 12; carTitle.style.fontSize = 28;
            tierLabel = GameUI.Lbl(titleRow, "", "hud-tier");
            var infoRow = GameUI.El(carCard); infoRow.style.flexDirection = FlexDirection.Row; infoRow.style.alignItems = Align.Center; infoRow.style.marginTop = 8;
            GameUI.Ico(infoRow, Icon.Money, 22, GameUI.Good);
            moneyLabel = GameUI.Lbl(infoRow, "", "hud-value"); moneyLabel.style.fontSize = 23; moneyLabel.style.color = GameUI.Good; moneyLabel.style.marginLeft = 8; moneyLabel.style.marginRight = 26;
            GameUI.Ico(infoRow, Icon.Clock, 22, GameUI.Dim);
            clockLabel = GameUI.Lbl(infoRow, "", "hud-value"); clockLabel.style.fontSize = 23; clockLabel.style.marginLeft = 8;
            var healthRow = GameUI.El(carCard); healthRow.style.flexDirection = FlexDirection.Row; healthRow.style.alignItems = Align.Center; healthRow.style.marginTop = 10;
            GameUI.Ico(healthRow, Icon.Wrench, 18, GameUI.Dim);
            var track = GameUI.El(healthRow, "bt-stat-track"); track.style.marginLeft = 10; track.style.width = 230; track.style.height = 8;
            healthFill = GameUI.El(track, "bt-stat-fill");

            // minimap: bottom left on PC, top left on phones
            mapRoot = GameUI.El(safeRoot);
            if (touchMode) GameUI.Abs(mapRoot, 40, 36, null, null, mapSize, mapSize);
            else GameUI.Abs(mapRoot, 48, null, null, 44, mapSize, mapSize);
            mapRoot.style.borderTopLeftRadius = mapRoot.style.borderTopRightRadius = mapRoot.style.borderBottomLeftRadius = mapRoot.style.borderBottomRightRadius = mapSize / 2;
            mapRoot.style.overflow = Overflow.Hidden;
            mapRoot.style.backgroundColor = new Color(0.04f, 0.05f, 0.07f, 0.82f);
            mapRoot.pickingMode = PickingMode.Ignore;
            mapImage = GameUI.El(mapRoot);
            mapImage.style.position = Position.Absolute;
            mapImage.pickingMode = PickingMode.Ignore;
            mapRoads = new RoadLayer(); mapImage.Add(mapRoads);
            overlay = new MapOverlay(this, mapSize);
            mapRoot.Add(overlay);
            if (touchMode)
            {
                // a tap on the minimap opens the city map
                mapRoot.pickingMode = PickingMode.Position;
                mapRoot.RegisterCallback<ClickEvent>(_ => GameManager.Instance?.OpenMap());
            }

            // speedometer: bottom right on PC, bottom centre on phones
            gauge = new Gauge(touchMode ? 270f : 330f);
            if (touchMode) { GameUI.Abs(gauge, null, null, null, 18); gauge.style.left = new Length(50, LengthUnit.Percent); gauge.style.marginLeft = -135; }
            else GameUI.Abs(gauge, null, null, 52, 34);
            safeRoot.Add(gauge);

            // location prompt
            promptBox = GameUI.El(safeRoot, "bt-panel", "hud-prompt");
            if (touchMode) promptBox.style.bottom = 320;
            promptIconBox = GameUI.El(promptBox, "hud-prompt-icon");
            promptIcon = GameUI.Ico(promptIconBox, Icon.Race, 42, Color.white, 2.4f);
            var pt = GameUI.El(promptBox); pt.style.flexGrow = 1; pt.style.flexShrink = 1;
            promptTitle = GameUI.Lbl(pt, "", "hud-prompt-title");
            promptText = GameUI.Lbl(pt, "", "hud-prompt-text");
            promptKey = GameUI.Lbl(promptBox, touchMode ? "ENTER" : "ENTER", "hud-prompt-key");
            promptKey.pickingMode = PickingMode.Position;
            promptKey.RegisterCallback<ClickEvent>(_ => { var gm = GameManager.Instance; if (gm && promptLoc != null) gm.EnterLocation(promptLoc); });
            promptBox.pickingMode = PickingMode.Ignore;
            GameUI.Show(promptBox, false);

            toast = GameUI.Lbl(safeRoot, "", "hud-toast");
            countdown = GameUI.Lbl(safeRoot, "", "hud-countdown");

            // race panel: top right
            racePanel = GameUI.El(safeRoot);
            GameUI.Abs(racePanel, null, 36, touchMode ? 300 : 48, null, 380); // phones: the frame rate sits beside the pause button
            racePanel.pickingMode = PickingMode.Ignore;
            var posCard = GameUI.El(racePanel, "bt-glass");
            posCard.style.paddingLeft = 24; posCard.style.paddingRight = 24; posCard.style.paddingTop = 10; posCard.style.paddingBottom = 16;
            var posRow = GameUI.El(posCard); posRow.style.flexDirection = FlexDirection.Row; posRow.style.alignItems = Align.FlexEnd;
            posLabel = GameUI.Lbl(posRow, "1", "hud-big"); posLabel.style.fontSize = 96; posLabel.style.marginBottom = -10;
            posOf = GameUI.Lbl(posRow, "/4", "hud-big"); posOf.style.fontSize = 40; posOf.style.color = GameUI.Dim; posOf.style.marginLeft = 4;
            var posSide = GameUI.El(posRow); posSide.style.flexGrow = 1; posSide.style.alignItems = Align.FlexEnd;
            GameUI.Lbl(posSide, "POSITION", "hud-label");
            lapLabel = GameUI.Lbl(posSide, "", "hud-value"); lapLabel.style.marginTop = 6;
            var timeRow = GameUI.El(posCard); timeRow.style.flexDirection = FlexDirection.Row; timeRow.style.marginTop = 10;
            GameUI.Ico(timeRow, Icon.Clock, 22, GameUI.Dim);
            timeLabel = GameUI.Lbl(timeRow, "", "hud-value"); timeLabel.style.marginLeft = 8; timeLabel.style.flexGrow = 1;
            bestLabel = GameUI.Lbl(timeRow, "", "hud-value"); bestLabel.style.color = GameUI.Dim; bestLabel.style.fontSize = 20;
            offRoute = GameUI.Lbl(posCard, "OFF ROUTE", "hud-value"); offRoute.style.color = GameUI.Bad; offRoute.style.marginTop = 6;
            standingsBox = GameUI.El(racePanel); standingsBox.style.marginTop = 10;
            GameUI.Show(racePanel, false);

            // police banner: top centre
            policePanel = GameUI.El(safeRoot, "bt-panel");
            GameUI.Abs(policePanel, null, 36, null, null, 640);
            policePanel.style.left = new Length(50, LengthUnit.Percent); policePanel.style.marginLeft = -320;
            policePanel.style.paddingLeft = 22; policePanel.style.paddingRight = 22; policePanel.style.paddingTop = 14; policePanel.style.paddingBottom = 16;
            policePanel.style.borderTopWidth = policePanel.style.borderBottomWidth = policePanel.style.borderLeftWidth = policePanel.style.borderRightWidth = 2;
            policePanel.pickingMode = PickingMode.Ignore;
            var prow = GameUI.El(policePanel); prow.style.flexDirection = FlexDirection.Row; prow.style.alignItems = Align.Center;
            GameUI.Ico(prow, Icon.Police, 34, Color.white);
            policeText = GameUI.Lbl(prow, "", "hud-value"); policeText.style.marginLeft = 14; policeText.style.fontSize = 24;
            var ptrack = GameUI.El(policePanel, "bt-stat-track"); ptrack.style.marginTop = 12; ptrack.style.height = 8;
            policeFill = GameUI.El(ptrack, "bt-stat-fill");
            GameUI.Show(policePanel, false);

            if (touchMode)
            {
                touch = new TouchControls(safeRoot);
                // pause, top right
                pauseBtn = RoundButton(safeRoot, Icon.Pause, 96, () => { var gm = GameManager.Instance; if (gm && !gm.Paused) gm.SetPaused(true); });
                GameUI.Abs(pauseBtn, null, 36, 40);
                var camBtn = RoundButton(safeRoot, Icon.Camera, 84, () => FindAnyObjectByType<CameraRig.ChaseCamera>()?.NextMode());
                GameUI.Abs(camBtn, null, 150, 46);
                var resetBtn = RoundButton(safeRoot, Icon.Reset, 84, () => { var gm = GameManager.Instance; if (gm && gm.player) CarInput.RecoverOverride?.Invoke(gm.player); });
                GameUI.Abs(resetBtn, null, 252, 46);
            }
        }

        static VisualElement RoundButton(VisualElement parent, Icon icon, float size, System.Action onClick)
        {
            var b = GameUI.El(parent, "hud-round-btn");
            b.style.width = size; b.style.height = size;
            b.style.borderTopLeftRadius = b.style.borderTopRightRadius = b.style.borderBottomLeftRadius = b.style.borderBottomRightRadius = size / 2;
            GameUI.Ico(b, icon, size * 0.42f, Color.white, 2.4f);
            b.RegisterCallback<ClickEvent>(_ => onClick());
            return b;
        }

        // ------------------------------------------------------------ API used by the game
        public void SetVisible(bool v) { v &= !GameManager.Has("-bt-nohud"); if (root != null) GameUI.Show(root, v); if (!v && touch != null) touch.ReleaseAll(); }
        public void SetCar(string name) { carName = name; }

        // a location's prompt card (null hides it)
        public void Prompt(CityLayout.Location loc)
        {
            // called every frame: refresh the text a few times a second
            if (loc == promptLoc && (loc == null || Time.frameCount % 10 != 0)) return;
            promptLoc = loc;
            GameUI.Show(promptBox, loc != null);
            var gm = GameManager.Instance;
            if (loc == null || !gm) return;
            var info = gm.PromptInfo(loc);
            promptTitle.text = info.title;
            promptText.text = info.body;
            promptKey.text = info.ok ? (touchMode ? (loc.type == "event" ? "RACE" : "ENTER") : "ENTER") : "LOCKED";
            promptKey.style.backgroundColor = info.ok ? GameUI.Accent : new Color(0.4f, 0.12f, 0.12f);
            promptIcon.Kind = IconFor(loc);
            promptIconBox.style.backgroundColor = loc.color;
        }

        // plain text prompt (null or empty hides it)
        public void Prompt(string text, Color color)
        {
            if (string.IsNullOrEmpty(text)) { promptLoc = null; GameUI.Show(promptBox, false); return; }
            promptLoc = null;
            GameUI.Show(promptBox, true);
            promptTitle.text = text; promptText.text = ""; promptIconBox.style.backgroundColor = color; promptIcon.Kind = Icon.Map;
            GameUI.Show(promptKey, false);
        }

        public static Icon IconFor(CityLayout.Location l) => l.type switch { "event" => Icon.Race, "dealer" => Icon.Dealer, "tuning" => Icon.Tuning, _ => Icon.Garage };

        public void Toast(string text, Color color)
        {
            toast.text = text; toast.style.color = color; toastTime = 2.6f;
            toast.style.opacity = 1f;
        }

        // ------------------------------------------------------------ per frame
        void Update()
        {
            if (toastTime > 0)
            {
                toastTime -= Time.unscaledDeltaTime;
                toast.style.opacity = Mathf.Clamp01(toastTime / 0.5f);
                toast.style.translate = new Translate(0, Mathf.Clamp01((2.6f - toastTime) / 0.25f) * 0f + (1f - Mathf.Clamp01((2.6f - toastTime) / 0.2f)) * -20f);
                if (toastTime <= 0) toast.text = "";
            }
            if (touchMode) GameUI.FitSafeArea(safeRoot);
            if (promptLoc != null) GameUI.Show(promptKey, true);
            var gm = GameManager.Instance;
            if (!car) return;
            gauge.SetCar(car);
            if (gm && gm.career != null)
            {
                float h = gm.Hour;
                int hh = (int)h, mm = (int)((h - hh) * 60f);
                carTitle.text = carName.ToUpperInvariant();
                tierLabel.text = $"TIER {gm.career.Tier(gm.owned)}  ·  PI {gm.career.PI(gm.owned)}";
                moneyLabel.text = Career.Fmt(gm.career.Money);
                clockLabel.text = $"{hh:00}:{mm:00}";
                float health = car.Damage ? car.Damage.Health : 1f;
                healthFill.style.width = new Length(health * 100f, LengthUnit.Percent);
                healthFill.style.backgroundColor = Color.Lerp(GameUI.Bad, GameUI.Good, health);
            }
            UpdateMap();
            UpdateRace();
        }

        void UpdateRace()
        {
            bool on = race != null;
            GameUI.Show(racePanel, on);
            if (!on) { countdown.text = ""; GameUI.Show(policePanel, false); return; }
            string cd = "";
            if (race.state == RaceSession.State.Countdown) { int n = Mathf.CeilToInt(race.countdown - 0.5f); cd = n > 0 ? n.ToString() : "GO"; }
            else if (race.time < 1f) cd = "GO";
            if (cd != lastCount) { lastCount = cd; countScale = 1.7f; }
            countScale = Mathf.Lerp(countScale, 1f, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 9f));
            countdown.text = cd;
            countdown.style.color = cd == "GO" ? GameUI.Accent : Color.white;
            countdown.style.scale = new Scale(new Vector2(countScale, countScale));
            countdown.style.opacity = Mathf.Clamp01(2.2f - countScale);

            posLabel.text = race.PlayerPosition.ToString();
            posOf.text = "/" + race.racers.Count;
            lapLabel.text = $"LAP {race.PlayerLap}/{race.laps}";
            timeLabel.text = RaceSession.Time(race.PlayerLapTime);
            bestLabel.text = "BEST " + RaceSession.Time(race.playerRacer.bestLap);
            GameUI.Show(offRoute, race.PlayerOffRoute);

            var list = race.Standings();
            while (standingsBox.childCount < list.Count)
            {
                var row = GameUI.El(standingsBox, "hud-standing");
                GameUI.Lbl(row, "", "hud-standing-pos");
                GameUI.Lbl(row, "", "hud-standing-name");
            }
            for (int i = 0; i < standingsBox.childCount; i++)
            {
                var row = standingsBox[i];
                GameUI.Show(row, i < list.Count);
                if (i >= list.Count) continue;
                ((Label)row[0]).text = (i + 1).ToString();
                ((Label)row[1]).text = list[i].player ? "YOU" : list[i].name;
                row.EnableInClassList("hud-standing--you", list[i].player);
            }

            var pol = race.police;
            bool pon = pol != null && pol.status != Police.Status.Idle;
            GameUI.Show(policePanel, pon);
            if (pon)
            {
                bool flash = Mathf.Repeat(Time.time, 0.6f) < 0.3f;
                Color edge = pol.status == Police.Status.Pursuit ? (flash ? GameUI.Bad : GameUI.Blue) : pol.status == Police.Status.Escaped ? GameUI.Good : pol.status == Police.Status.Cooldown ? GameUI.Blue : GameUI.Bad;
                policePanel.style.borderTopColor = policePanel.style.borderBottomColor = policePanel.style.borderLeftColor = policePanel.style.borderRightColor = edge;
                policeText.text = pol.status switch
                {
                    Police.Status.Pursuit => $"POLICE IN PURSUIT  ·  {pol.UnitCount} UNIT{(pol.UnitCount == 1 ? "" : "S")}",
                    Police.Status.Cooldown => "OUT OF SIGHT  ·  STAY HIDDEN",
                    Police.Status.Escaped => "ESCAPED",
                    _ => "BUSTED",
                };
                float f = pol.status == Police.Status.Cooldown ? pol.cooldown / Police.Cooldown : pol.bust;
                policeFill.style.width = new Length(Mathf.Clamp01(f) * 100f, LengthUnit.Percent);
                policeFill.style.backgroundColor = pol.status == Police.Status.Cooldown ? GameUI.Blue : GameUI.Bad;
            }
        }

        // the map image moves and turns under the fixed arrow (heading up)
        public const float MapScale = 0.5f; // panel units per metre
        void UpdateMap()
        {
            if (W == null) return;
            var p = car.transform.position;
            float yaw = car.transform.eulerAngles.y;
            float size = Minimap.Extent * 2f * MapScale;
            float half = overlay.size * 0.5f;
            float u = (p.x + Minimap.Extent) * MapScale, v = (Minimap.Extent - p.z) * MapScale;
            mapImage.style.width = size; mapImage.style.height = size;
            mapImage.style.left = half - u; mapImage.style.top = half - v;
            mapImage.style.transformOrigin = new TransformOrigin(u, v, 0);
            mapImage.style.rotate = new Rotate(new Angle(-yaw));
            mapRoads.Show(W, p); overlay.Set(p, yaw, race);
        }

        RoadLayer mapRoads;
        // the roads around the car, redrawn only after it has gone some way
        class RoadLayer : VisualElement
        {
            CityLayout W; Vector3 at = Vector3.one * 1e9f;
            public RoadLayer() { style.position = Position.Absolute; style.left = 0; style.top = 0; style.width = Minimap.Extent * 2f * MapScale; style.height = Minimap.Extent * 2f * MapScale; pickingMode = PickingMode.Ignore; generateVisualContent += c => { if (W != null) Minimap.Roads(c.painter2D, W, (x, z) => new Vector2((x + Minimap.Extent) * MapScale, (Minimap.Extent - z) * MapScale), MapScale, at, 640f); }; }
            public void Show(CityLayout w, Vector3 p) { if (w == W && (p - at).sqrMagnitude < 200f * 200f) return; W = w; at = p; MarkDirtyRepaint(); }
        }

        // ------------------------------------------------------------ minimap overlay
        class MapOverlay : VisualElement
        {
            readonly Hud hud;
            public readonly float size;
            Vector3 pos; float yaw; RaceSession race;
            readonly List<Vector2> route = new List<Vector2>();

            public MapOverlay(Hud h, float s)
            {
                hud = h; size = s;
                style.position = Position.Absolute; style.left = 0; style.top = 0; style.width = s; style.height = s;
                pickingMode = PickingMode.Ignore;
                generateVisualContent += Draw;
            }

            public void Set(Vector3 p, float y, RaceSession r) { pos = p; yaw = y; race = r; MarkDirtyRepaint(); }

            Vector2 ToMap(float x, float z)
            {
                float dx = (x - pos.x) * MapScale, dy = -(z - pos.z) * MapScale;
                float a = -yaw * Mathf.Deg2Rad, ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                return new Vector2(size / 2 + dx * ca - dy * sa, size / 2 + dx * sa + dy * ca);
            }

            bool Inside(Vector2 m, float margin) => (m - new Vector2(size / 2, size / 2)).sqrMagnitude < (size / 2 - margin) * (size / 2 - margin);

            void Draw(MeshGenerationContext ctx)
            {
                var p = ctx.painter2D;
                var W = hud.W;
                if (W == null) return;
                float R = size / 2;
                // the race route ahead as a line
                if (race != null && race.track != null)
                {
                    p.strokeColor = new Color(1f, 0.42f, 0.15f, 0.95f); p.lineWidth = 5f; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
                    p.BeginPath();
                    for (int i = 0; i < 40; i++)
                    {
                        var q = race.track.PointAt(race.playerRacer.ai.info.s + i * 10f);
                        var m = ToMap(q.x, q.z);
                        if (i == 0) p.MoveTo(m); else p.LineTo(m);
                    }
                    p.Stroke();
                }
                // traffic
                if (race == null && Traffic.Instance)
                {
                    p.fillColor = new Color(1, 1, 1, 0.45f);
                    foreach (var d in Traffic.Instance.Dots())
                    {
                        var m = ToMap(d.x, d.y);
                        if (!Inside(m, 4)) continue;
                        p.BeginPath(); p.Arc(m, 3f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                    }
                }
                if (race != null)
                {
                    foreach (var r in race.racers)
                    {
                        if (r.player || !r.v) continue;
                        var m = ToMap(r.v.transform.position.x, r.v.transform.position.z);
                        if (!Inside(m, 6)) continue;
                        p.fillColor = GameUI.Gold; p.BeginPath(); p.Arc(m, 6f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                    }
                    if (race.police != null)
                        foreach (var d in race.police.Dots())
                        {
                            var m = ToMap(d.x, d.y);
                            if (!Inside(m, 6)) continue;
                            p.fillColor = Mathf.Repeat(Time.time, 0.5f) < 0.25f ? GameUI.Bad : GameUI.Blue;
                            p.BeginPath(); p.Arc(m, 7f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                        }
                }
                // locations: a coloured disc with the type's icon (clamped to the rim when far)
                if (race == null)
                    foreach (var l in W.locations)
                    {
                        if (Mathf.Abs(l.x - pos.x) > 900 || Mathf.Abs(l.z - pos.z) > 900) continue;
                        var m = ToMap(l.x, l.z);
                        var c = new Vector2(R, R);
                        bool edge = !Inside(m, 18);
                        if (edge) { if ((m - c).magnitude > R * 2.4f) continue; m = c + (m - c).normalized * (R - 18); }
                        p.fillColor = new Color(0.05f, 0.06f, 0.08f, 0.9f);
                        p.BeginPath(); p.Arc(m, edge ? 12f : 15f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                        p.fillColor = l.color;
                        p.BeginPath(); p.Arc(m, edge ? 10f : 13f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                        VectorIcons.Draw(p, IconFor(l), m, edge ? 13f : 17f, Color.white, 2.6f);
                    }
                // the ring and north marker
                p.strokeColor = new Color(1, 1, 1, 0.16f); p.lineWidth = 3f;
                p.BeginPath(); p.Arc(new Vector2(R, R), R - 1.5f, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
                var north = new Vector2(R, R) + (Vector2)(Quaternion.Euler(0, 0, yaw) * new Vector2(0, -(R - 16)));
                p.fillColor = new Color(0.05f, 0.06f, 0.08f, 0.9f);
                p.BeginPath(); p.Arc(north, 11f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
                p.strokeColor = GameUI.Accent; p.lineWidth = 2.4f;
                p.BeginPath(); p.MoveTo(north + new Vector2(-4, 5)); p.LineTo(north + new Vector2(-4, -5)); p.LineTo(north + new Vector2(4, 5)); p.LineTo(north + new Vector2(4, -5)); p.Stroke();
                // the player's arrow
                var ctr = new Vector2(R, R);
                p.fillColor = Color.white;
                p.BeginPath(); p.MoveTo(ctr + new Vector2(0, -14)); p.LineTo(ctr + new Vector2(10, 11)); p.LineTo(ctr + new Vector2(0, 6)); p.LineTo(ctr + new Vector2(-10, 11)); p.ClosePath(); p.Fill();
                p.fillColor = GameUI.Accent;
                p.BeginPath(); p.MoveTo(ctr + new Vector2(0, -9)); p.LineTo(ctr + new Vector2(6, 7)); p.LineTo(ctr + new Vector2(0, 3.5f)); p.LineTo(ctr + new Vector2(-6, 7)); p.ClosePath(); p.Fill();
            }
        }
    }

    // ---------------------------------------------------------------- speedometer
    // A 270° dial: rev arc (white to orange to red near the redline) with rpm ticks, a nitro
    // arc inside it, the speed in the middle and the gear in a badge.
    public class Gauge : VisualElement
    {
        readonly float size;
        readonly Label speed, unit, gear;
        readonly VisualElement gearBadge;
        readonly List<Label> tickLabels = new List<Label>();
        VehicleController car;
        float rev, nitro, redFrac = 0.9f; bool nitroOn, limiter;
        int tickCount = -1;
        const float Start = 135f, Sweep = 270f;

        public Gauge(float s)
        {
            size = s;
            style.width = s; style.height = s;
            pickingMode = PickingMode.Ignore;
            var disc = GameUI.El(this);
            GameUI.Abs(disc, 0, 0, null, null, s, s);
            disc.style.borderTopLeftRadius = disc.style.borderTopRightRadius = disc.style.borderBottomLeftRadius = disc.style.borderBottomRightRadius = s / 2;
            disc.style.backgroundColor = new Color(0.04f, 0.05f, 0.07f, 0.72f);
            disc.pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            speed = GameUI.Lbl(this, "0", "hud-big");
            GameUI.Abs(speed, 0, s * 0.27f, null, null, s, null);
            speed.style.fontSize = s * 0.3f; speed.style.unityTextAlign = TextAnchor.MiddleCenter;
            unit = GameUI.Lbl(this, "KM/H", "hud-label");
            GameUI.Abs(unit, 0, s * 0.58f, null, null, s, null);
            unit.style.unityTextAlign = TextAnchor.MiddleCenter; unit.style.fontSize = s * 0.05f;
            gearBadge = GameUI.El(this);
            GameUI.Abs(gearBadge, s / 2 - s * 0.1f, s * 0.7f, null, null, s * 0.2f, s * 0.2f);
            gearBadge.style.borderTopLeftRadius = gearBadge.style.borderTopRightRadius = gearBadge.style.borderBottomLeftRadius = gearBadge.style.borderBottomRightRadius = s * 0.1f;
            gearBadge.style.backgroundColor = new Color(1, 1, 1, 0.1f);
            gearBadge.style.justifyContent = Justify.Center; gearBadge.style.alignItems = Align.Center;
            gear = GameUI.Lbl(gearBadge, "N", "hud-big");
            gear.style.fontSize = s * 0.12f; gear.style.color = GameUI.Gold;
        }

        public void SetCar(VehicleController c)
        {
            car = c;
            var P = c.Physics ?? c.spec.physics;
            rev = Mathf.InverseLerp(0f, P.redline * 1.05f, c.Rpm);
            redFrac = P.redline * 0.92f / (P.redline * 1.05f);
            nitro = c.Nitro; nitroOn = c.NitroActive; limiter = c.Limiter;
            speed.text = Mathf.RoundToInt(c.SpeedMs * 3.6f).ToString();
            gear.text = c.Gear == -1 ? "R" : c.SpeedMs < 0.5f && c.controls.throttle < 0.05f && c.Gear == 1 ? "N" : c.Gear.ToString();
            gear.style.color = limiter ? GameUI.Bad : GameUI.Gold;
            int ticks = Mathf.FloorToInt(P.redline * 1.05f / 1000f);
            if (ticks != tickCount) BuildTicks(ticks, P.redline * 1.05f);
            MarkDirtyRepaint();
        }

        void BuildTicks(int count, float max)
        {
            tickCount = count;
            foreach (var l in tickLabels) l.RemoveFromHierarchy();
            tickLabels.Clear();
            float R = size / 2 - 50;
            for (int i = 0; i <= count; i++)
            {
                float a = (Start + Sweep * (i * 1000f / max)) * Mathf.Deg2Rad;
                var l = GameUI.Lbl(this, i.ToString(), "hud-label");
                l.style.fontSize = size * 0.05f; l.style.letterSpacing = 0;
                l.style.unityTextAlign = TextAnchor.MiddleCenter;
                GameUI.Abs(l, size / 2 + Mathf.Cos(a) * R - 15, size / 2 + Mathf.Sin(a) * R - 12, null, null, 30, 24);
                tickLabels.Add(l);
            }
        }

        void Arc(Painter2D p, float r, float from, float to, Color c, float w)
        {
            if (to <= from) return;
            p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Butt;
            p.BeginPath(); p.Arc(new Vector2(size / 2, size / 2), r, Angle.Degrees(from), Angle.Degrees(to)); p.Stroke();
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float R = size / 2 - 16;
            // track and redline zone
            Arc(p, R, Start, Start + Sweep, new Color(1, 1, 1, 0.1f), 12f);
            Arc(p, R, Start + Sweep * redFrac, Start + Sweep, new Color(0.9f, 0.12f, 0.1f, 0.55f), 12f);
            // rev fill in segments: white, then orange, then red
            int seg = 48;
            for (int i = 0; i < seg; i++)
            {
                float f0 = i / (float)seg, f1 = (i + 1) / (float)seg;
                if (f0 >= rev) break;
                float f = Mathf.Min(f1, rev);
                Color c = f0 < 0.6f ? Color.Lerp(new Color(1, 1, 1, 0.92f), GameUI.Accent, f0 / 0.6f) : Color.Lerp(GameUI.Accent, GameUI.Bad, (f0 - 0.6f) / (redFrac - 0.6f));
                Arc(p, R, Start + Sweep * f0, Start + Sweep * f + 0.4f, c, 12f);
            }
            // ticks
            p.strokeColor = new Color(1, 1, 1, 0.5f); p.lineWidth = 2f; p.lineCap = LineCap.Round;
            var ctr = new Vector2(size / 2, size / 2);
            for (int i = 0; i <= tickCount * 2; i++)
            {
                float frac = i * 500f / ((tickCount + 1) * 1000f) * ((tickCount + 1) * 1000f) / Mathf.Max(1f, (tickCount * 1000f + 999f));
                float a = (Start + Sweep * Mathf.Clamp01(frac)) * Mathf.Deg2Rad;
                var dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float len = i % 2 == 0 ? 12f : 6f;
                p.BeginPath(); p.MoveTo(ctr + dir * (R - 12)); p.LineTo(ctr + dir * (R - 12 - len)); p.Stroke();
            }
            // nitro arc
            float rn = R - 30;
            Arc(p, rn, Start + 20, Start + Sweep - 20, new Color(1, 1, 1, 0.06f), 5f);
            Arc(p, rn, Start + 20, Start + 20 + (Sweep - 40) * Mathf.Clamp01(nitro), nitroOn ? new Color(0.65f, 0.9f, 1f) : GameUI.Blue, 5f);
            // the needle tip
            float na = (Start + Sweep * rev) * Mathf.Deg2Rad;
            var nd = new Vector2(Mathf.Cos(na), Mathf.Sin(na));
            p.fillColor = Color.white;
            p.BeginPath(); p.Arc(ctr + nd * R, 8f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
        }
    }
    // The map: land, regions, water and blocks in a texture (north up) baked by the scene builder,
    // and the roads as lines, so they stay sharp at any zoom.
    public static class Minimap
    {
        public const float Extent = 5400f; // metres from the centre to the edge
        public const int Size = 2048;
        public static Texture2D Build(CityLayout W) { var t = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 2 }; t.SetPixels32(Pixels(W)); t.Apply(true, true); return t; }

        static Color Land(World.Region r) => r switch { World.Region.Sea => new Color32(24, 60, 98, 255), World.Region.Downtown => new Color32(38, 41, 49, 255), World.Region.OldTown => new Color32(50, 43, 40, 255), World.Region.Beachfront => new Color32(86, 78, 58, 255), World.Region.Harbour => new Color32(40, 46, 55, 255), World.Region.Industrial => new Color32(46, 45, 50, 255), World.Region.Suburbs => new Color32(40, 56, 42, 255), World.Region.Uptown => new Color32(48, 58, 48, 255), World.Region.Canyon => new Color32(76, 57, 42, 255), World.Region.Highlands => new Color32(27, 48, 36, 255), World.Region.Farmland => new Color32(64, 66, 40, 255), _ => new Color32(56, 58, 50, 255) };

        public static Color32[] Pixels(CityLayout W)
        {
            const int S = Size; float mpp = Extent * 2f / S; var px = new Color32[S * S]; Color block = new Color32(24, 27, 34, 255), park = new Color32(44, 88, 56, 255), yard = new Color32(33, 36, 42, 255), water = new Color32(28, 70, 114, 255); var riv = W.river; var near = new float[S * S]; for (int i = 0; i < near.Length; i++) near[i] = 1e9f;
            for (int k = 0; k < riv.Length - 1; k++) { var m = (riv[k] + riv[k + 1]) * 0.5f; int cx = (int)((m.x + Extent) / mpp), cy = (int)((m.y + Extent) / mpp), r = (int)(48f / mpp) + 2; for (int y = cy - r; y <= cy + r; y++) for (int x = cx - r; x <= cx + r; x++) if (x >= 0 && y >= 0 && x < S && y < S) { var p = new Vector2(-Extent + (x + 0.5f) * mpp, -Extent + (y + 0.5f) * mpp); var d = riv[k + 1] - riv[k]; float t = Mathf.Clamp01(Vector2.Dot(p - riv[k], d) / d.sqrMagnitude); near[y * S + x] = Mathf.Min(near[y * S + x], (riv[k] + d * t - p).magnitude); } }
            Color Sample(float x, float z)
            {
                if (Mathf.Abs(x) > CityLayout.HalfX || Mathf.Abs(z) > CityLayout.HalfZ) return new Color(0, 0, 0, 0);
                var b = W.BlockAt(x, z); if (b != null) return b.use == BlockUse.Water ? water : b.use == BlockUse.Park ? park : b.use == BlockUse.Yard ? yard : block; if ((new Vector2(x - W.lake.x, z - W.lake.z)).magnitude < W.lakeR) return water;
                // the regions' borders, softened over the raster
                Color c = Color.black; for (int i = 0; i < 4; i++) c += Land(W.RegionAt(x + ((i & 1) - 0.5f) * 30f, z + ((i >> 1) - 0.5f) * 30f)); c /= 4f; c.a = 1f; return c;
            }
            for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float wx = -Extent + x * mpp, wz = -Extent + y * mpp, q = mpp * 0.25f; var c = (Sample(wx + q, wz + q) + Sample(wx + 3 * q, wz + q) + Sample(wx + q, wz + 3 * q) + Sample(wx + 3 * q, wz + 3 * q)) * 0.25f; if (near[y * S + x] < 29f && c.a > 0.5f) c = water; px[y * S + x] = c; }
            return px;
        }

        static Color Paint(RoadKind k) => k switch { RoadKind.Motorway => new Color32(214, 172, 84, 255), RoadKind.Boulevard => new Color32(196, 198, 206, 255), RoadKind.Avenue => new Color32(180, 183, 192, 255), RoadKind.Viaduct => new Color32(150, 160, 214, 255), RoadKind.Dirt => new Color32(140, 116, 84, 255), RoadKind.Track => new Color32(206, 92, 78, 255), RoadKind.Runway => new Color32(96, 99, 106, 255), _ => new Color32(146, 150, 160, 255) };
        // draws the roads within reach of a point; scale: panel units per metre
        public static void Roads(Painter2D p, CityLayout W, System.Func<float, float, Vector2> to, float scale, Vector3 at, float reach)
        {
            p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round;
            for (int pass = 0; pass < 3; pass++) foreach (var e in W.edges)
            {
                int layer = e.Sky ? 2 : e.kind == RoadKind.Motorway || e.kind == RoadKind.Boulevard || e.kind == RoadKind.Avenue ? 1 : 0; if (layer != pass) continue; var m = e.pts[e.pts.Length / 2]; if (new Vector2(m.x - at.x, m.z - at.z).magnitude - e.len * 0.5f > reach) continue; float w = Mathf.Max(e.w * scale, layer == 1 ? 2.2f : 1.3f); if (e.Sky) w *= 0.8f; p.strokeColor = Paint(e.kind); p.lineWidth = w; p.BeginPath(); int step = scale > 0.25f ? 2 : 4; int n = e.pts.Length; p.MoveTo(to(e.pts[0].x, e.pts[0].z)); for (int i = step; i < n - 1; i += step) p.LineTo(to(e.pts[i].x, e.pts[i].z)); p.LineTo(to(e.pts[n - 1].x, e.pts[n - 1].z)); p.Stroke();
            }
        }
    }
}
