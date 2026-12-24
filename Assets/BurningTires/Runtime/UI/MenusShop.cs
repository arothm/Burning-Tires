using System;
using System.Collections.Generic;
using BurningTires.Game;
using BurningTires.Vehicles;
using BurningTires.World;
using UnityEngine;
using UnityEngine.UIElements;

namespace BurningTires.UI
{
    // The showroom screens (garage, dealer, tuning shop) and the city map. The car stands in a
    // furnished room; a strip of cards runs along the bottom, tabs sit in the title bar and a
    // spec card with the buttons is on the right. Dragging anywhere else turns the car.
    public partial class Menus
    {
        int shopTab;

        // ------------------------------------------------------------ layout
        ScrollView strip;
        VisualElement actions; // buttons at the foot of the spec card

        void Stage(string title, string subtitle)
        {
            Clear();
            // soft shades behind the text only: the room stays visible
            var top = GameUI.El(backdrop, "bt-backdrop");
            top.style.backgroundImage = GameUI.Gradient(new Color(0.01f, 0.012f, 0.02f, 0f), new Color(0.01f, 0.012f, 0.02f, 0.8f), true);
            top.style.bottom = new Length(74, LengthUnit.Percent);
            var low = GameUI.El(backdrop, "bt-backdrop");
            low.style.backgroundImage = GameUI.Gradient(new Color(0.01f, 0.012f, 0.02f, 0.92f), new Color(0.01f, 0.012f, 0.02f, 0f), true);
            low.style.top = new Length(55, LengthUnit.Percent);

            // drag to turn the car, wheel to come closer
            var drag = GameUI.El(screen);
            GameUI.Abs(drag, 0, 0, 0, 0);
            drag.pickingMode = PickingMode.Position;
            int finger = -1; float lastX = 0f;
            drag.RegisterCallback<PointerDownEvent>(e => { if (finger >= 0) return; finger = e.pointerId; lastX = e.position.x; drag.CapturePointer(finger); });
            drag.RegisterCallback<PointerMoveEvent>(e => { if (e.pointerId != finger) return; gm.TurnDisplay((e.position.x - lastX) * -0.35f); lastX = e.position.x; });
            drag.RegisterCallback<PointerUpEvent>(e => { if (e.pointerId != finger) return; int f = finger; finger = -1; drag.ReleasePointer(f); });
            drag.RegisterCallback<PointerCaptureOutEvent>(_ => finger = -1);
            drag.RegisterCallback<WheelEvent>(e => gm.ZoomDisplay(e.delta.y * 0.12f));

            Header(title, subtitle, true);

            infoCard = GameUI.El(screen, "bt-panel", "shop-info");
            GameUI.Show(infoCard, false);

            strip = new ScrollView(ScrollViewMode.Horizontal);
            strip.AddToClassList("shop-strip");
            strip.horizontalScrollerVisibility = ScrollerVisibility.Hidden;
            strip.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            strip.touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped;
            strip.mouseWheelScrollSize = 120f;
            screen.Add(strip);
            nav.scroll = strip;
            nav.horizontal = true;
            nav.selectedClass = "shop-card--sel";
            if (!touch) footer = GameUI.El(screen, "bt-footer");
        }

        VisualElement Card(string title, string sub, string value, Color valueColor, Action submit, Action select, Texture2D thumb = null, Icon icon = Icon.None, Color? swatch = null, bool wide = true)
        {
            var c = GameUI.El(strip.contentContainer, "shop-card");
            if (!wide) c.AddToClassList("shop-card--small");
            c.pickingMode = PickingMode.Position;
            var pic = GameUI.El(c, "shop-card-pic");
            pic.pickingMode = PickingMode.Ignore;
            if (thumb) { pic.style.backgroundImage = thumb; pic.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Cover); }
            else if (swatch.HasValue)
            {
                var s = GameUI.El(pic, "shop-card-swatch");
                s.style.backgroundColor = swatch.Value; s.pickingMode = PickingMode.Ignore;
                // a painted ball rather than a flat dot
                s.style.backgroundImage = GameUI.Gradient(new Color(0, 0, 0, 0.45f), new Color(1, 1, 1, 0.35f), true);
            }
            else if (icon != Icon.None) GameUI.Ico(pic, icon, 64, new Color(1, 1, 1, 0.9f), 1.8f);
            var foot = GameUI.El(c, "shop-card-foot"); foot.pickingMode = PickingMode.Ignore;
            var col = GameUI.El(foot); col.style.flexGrow = 1; col.style.flexShrink = 1; col.pickingMode = PickingMode.Ignore;
            GameUI.Lbl(col, title, "shop-card-title");
            var sl = GameUI.Lbl(col, sub ?? "", "shop-card-sub"); GameUI.Show(sl, !string.IsNullOrEmpty(sub));
            var v = GameUI.Lbl(foot, value ?? "", "shop-card-value"); v.style.color = valueColor;
            // a click selects a card; clicking the selected one acts on it (phones use the button)
            nav.AddCard(c, submit, select, touch);
            return c;
        }

        Label Button(string text, Action act, bool primary, bool enabled = true)
        {
            actions ??= GameUI.El(infoCard, "shop-actions");
            var b = GameUI.Lbl(actions, text, "shop-btn");
            if (primary) b.AddToClassList("shop-btn--primary");
            if (!enabled) b.AddToClassList("shop-btn--off");
            b.pickingMode = PickingMode.Position;
            b.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); if (enabled) act(); });
            return b;
        }

        // the car's spec card, with a condition bar when it is owned
        void Spec(CarSpec spec, CarPhysics P, OwnedCar owned = null, CarPhysics compare = null)
        {
            actions = null;
            CarInfo(spec, P, null, compare);
            if (owned != null)
            {
                var row = GameUI.El(infoCard, "bt-stat");
                GameUI.Lbl(row, "CONDITION", "bt-stat-label");
                var tr = GameUI.El(row, "bt-stat-track");
                var f = GameUI.El(tr, "bt-stat-fill");
                f.style.width = new Length(owned.health * 100f, LengthUnit.Percent);
                f.style.backgroundColor = Color.Lerp(GameUI.Bad, GameUI.Good, owned.health);
            }
        }

        // ------------------------------------------------------------ entry
        public void OpenShop(CityLayout.Location loc, bool keepTab = false)
        {
            stack.Clear();
            if (!keepTab && !gm.TestMode) shopTab = 0;
            if (loc.type == "dealer") Show(() => Dealer(loc), false);
            else if (loc.type == "tuning") Show(() => Tuning(loc), false);
            else Show(() => Garage(loc), false);
        }

        // ------------------------------------------------------------ garage
        void Garage(CityLayout.Location loc)
        {
            var c = gm.career;
            Stage(loc.name, $"Garage  ·  {c.data.cars.Count} car{(c.data.cars.Count == 1 ? "" : "s")}");
            Hints(("← →", "Choose a car"), ("ENTER", "Drive"), ("X", "Sell"), ("ESC", "Leave"));
            int sel = 0, i = 0;
            foreach (var car in c.data.cars)
            {
                var oc = car; var spec = c.Spec(car);
                bool cur = car.uid == c.data.current;
                void Drive() { c.SetCurrent(oc.uid); gm.owned = oc; gm.LeaveShop(); }
                void Sell() => Confirm($"Sell the {spec.displayName}?", $"You get {Career.Fmt(c.SellValue(oc))}.", () =>
                {
                    c.SellCar(oc.uid); gm.owned = c.Current;
                    gm.hud.Toast("SOLD", GameUI.Good);
                    Show(() => Garage(loc), false);
                });
                Card(spec.displayName, $"Tier {c.Tier(car)}  ·  PI {c.PI(car)}", cur ? "DRIVING" : "", GameUI.Good, Drive, () =>
                {
                    Spec(spec, c.PhysicsFor(oc), oc);
                    Button(cur ? "KEEP DRIVING" : "DRIVE", Drive, true);
                    bool can = c.data.cars.Count > 1;
                    Button(can ? $"SELL  {Career.Fmt(c.SellValue(oc))}" : "YOUR ONLY CAR", Sell, false, can);
                    secondary = can ? Sell : null;
                    gm.Display(spec, oc.color, oc);
                }, spec.thumb, Icon.Car);
                if (cur) sel = i;
                i++;
            }
            // the other cars you own stand around the room
            gm.FillSlots(c.data.cars.FindAll(x => x.uid != c.data.current).ConvertAll(x => (c.Spec(x), x.color, x)));
            nav.Select(sel);
        }

        // ------------------------------------------------------------ dealer
        int dealerPaint;
        void Dealer(CityLayout.Location loc)
        {
            var c = gm.career;
            var tiers = loc.dealer.tiers;
            shopTab = Mathf.Clamp(shopTab, 0, tiers.Length - 1);
            Stage(loc.name, "Car dealer");
            Tabs(Array.ConvertAll(tiers, t => "Tier " + t), null, shopTab, k => { shopTab = k; dealerPaint = 0; current(); });
            Hints(("Q / E", "Tier"), ("← →", "Choose a car"), ("↑ ↓", "Colour"), ("ENTER", "Buy"), ("ESC", "Leave"));
            var cars = gm.roster.InTier(tiers[shopTab]);
            foreach (var spec in cars)
            {
                var sp = spec;
                bool owns = c.Owns(sp.id), afford = c.Money >= sp.price;
                var cols = PaintsFor(sp);
                void Buy()
                {
                    if (c.Money < sp.price) { gm.hud.Toast("NOT ENOUGH MONEY", GameUI.Bad); return; }
                    int paint = Mathf.Clamp(dealerPaint, 0, cols.Count - 1);
                    Confirm($"Buy the {sp.displayName}?", $"{Career.Fmt(sp.price)} of your {Career.Fmt(c.Money)}. You drive it out of the showroom.", () =>
                    {
                        var car = c.BuyCar(sp.id, cols[paint]);
                        if (car == null) { OpenShop(loc, true); return; }
                        gm.owned = car;
                        gm.hud.Toast($"BOUGHT {sp.displayName.ToUpperInvariant()}", GameUI.Good);
                        gm.LeaveShop();
                    });
                }
                Card(sp.displayName, sp.carClass, owns ? "OWNED" : Career.Fmt(sp.price), owns ? GameUI.Good : afford ? Color.white : GameUI.Bad, Buy, () =>
                {
                    Spec(sp, null);
                    dealerPaint = Mathf.Clamp(dealerPaint, 0, cols.Count - 1);
                    var row = GameUI.El(infoCard, "shop-swatches");
                    var dots = new List<VisualElement>();
                    void Mark() { for (int k = 0; k < dots.Count; k++) dots[k].EnableInClassList("shop-dot--on", k == dealerPaint); }
                    void Pick(int k) { dealerPaint = k; Mark(); gm.Display(sp, cols[k]); }
                    for (int k = 0; k < cols.Count; k++)
                    {
                        int n = k;
                        var d = GameUI.El(row, "shop-dot");
                        d.style.backgroundColor = cols[k];
                        d.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); Pick(n); });
                        dots.Add(d);
                    }
                    Mark();
                    nav.items[nav.index].change = s => Pick((dealerPaint + s + cols.Count) % cols.Count);
                    Button(afford ? $"BUY  {Career.Fmt(sp.price)}" : $"{Career.Fmt(sp.price - c.Money)} SHORT", Buy, true, afford);
                    gm.Display(sp, cols[dealerPaint]);
                }, sp.thumb, Icon.Car);
            }
            gm.FillSlots(cars.ConvertAll(x => (x, x.defaultColor, (OwnedCar)null)));
            nav.SelectFirst();
        }

        // ------------------------------------------------------------ tuning
        static readonly string[] TuneTabs = { "Performance", "Paint", "Rims", "Calipers", "Glow", "Repair" };
        static readonly Icon[] TuneIcons = { Icon.Wrench, Icon.Paint, Icon.Wheel, Icon.Brake, Icon.Star, Icon.Heart };
        static readonly Icon[] PartIcons = { Icon.Gas, Icon.Up, Icon.Settings, Icon.Wheel, Icon.Brake, Icon.Tuning, Icon.Down, Icon.Nitro };

        void Tuning(CityLayout.Location loc)
        {
            var c = gm.career; var car = gm.owned; var spec = c.Spec(car);
            shopTab = Mathf.Clamp(shopTab, 0, TuneTabs.Length - 1);
            Stage(loc.name, $"{spec.displayName}  ·  Tier {c.Tier(car)}  ·  PI {c.PI(car)}");
            Tabs(TuneTabs, TuneIcons, shopTab, k => { shopTab = k; current(); });
            gm.Display(spec, car.color, car, shopTab == 2 || shopTab == 3 ? GameManager.DisplayView.Wheel : shopTab == 4 ? GameManager.DisplayView.Low : GameManager.DisplayView.Car);
            gm.FillSlots(null);
            switch (shopTab)
            {
                case 0: Parts(car, spec); break;
                case 5: Repairs(car, spec); break;
                default: Looks(car, spec, shopTab == 1 ? "paint" : shopTab == 2 ? "rim" : shopTab == 3 ? "caliper" : "underglow"); break;
            }
        }

        void Parts(OwnedCar car, CarSpec spec)
        {
            var c = gm.career;
            Hints(("Q / E", "Section"), ("← →", "Part"), ("↑ ↓", "Level"), ("ENTER", "Install"), ("ESC", "Leave"));
            var browse = (int[])car.parts.Clone();
            for (int p = 0; p < CareerData.Parts.Length; p++)
            {
                int part = p;
                var def = CareerData.Parts[p];
                void Install()
                {
                    int lv = browse[part];
                    if (lv == car.parts[part]) return;
                    if (!c.PartOwned(car, part, lv) && c.Money < c.PartCost(car, part, lv)) { gm.hud.Toast("NOT ENOUGH MONEY", GameUI.Bad); return; }
                    c.BuyPart(car, part, lv);
                    gm.RefreshPlayerLook();
                    int at = nav.index;
                    current(); nav.Select(at);
                }
                void Select()
                {
                    PartSpec(car, spec, part, browse[part]);
                    var pills = GameUI.El(infoCard, "bt-pills"); pills.style.marginLeft = 0; pills.style.marginTop = 18;
                    for (int l = 0; l < 4; l++)
                    {
                        int lv = l;
                        var b = GameUI.Lbl(pills, CareerData.PartLevels[l], "bt-pill"); b.style.minWidth = 92; b.style.marginLeft = 0; b.style.marginRight = 8;
                        b.EnableInClassList("bt-pill--on", l == browse[part]);
                        b.pickingMode = PickingMode.Position;
                        b.RegisterCallback<ClickEvent>(e => { e.StopPropagation(); browse[part] = lv; Select(); });
                    }
                    int cur = browse[part];
                    bool own = c.PartOwned(car, part, cur), fitted = cur == car.parts[part];
                    int cost = own ? 0 : c.PartCost(car, part, cur);
                    Button(fitted ? "FITTED" : own ? "FIT" : $"BUY AND FIT  {Career.Fmt(cost)}", Install, true, !fitted && c.Money >= cost);
                }
                var card = Card(def.label, CareerData.PartLevels[car.parts[p]], "", Color.white, Install, Select, null, PartIcons[p], null, false);
                // three marks: fitted levels orange, owned levels white
                var dots = GameUI.El(card, "shop-dots");
                for (int l = 0; l < 3; l++)
                    GameUI.El(dots, "shop-level").style.backgroundColor = l < car.parts[part] ? GameUI.Accent : c.PartOwned(car, part, l + 1) ? new Color(1, 1, 1, 0.55f) : new Color(1, 1, 1, 0.14f);
                nav.items[nav.items.Count - 1].change = s => { browse[part] = Mathf.Clamp(browse[part] + s, 0, 3); Select(); };
            }
            nav.SelectFirst();
        }

        void PartSpec(OwnedCar car, CarSpec spec, int part, int level)
        {
            var c = gm.career;
            var P = c.PhysicsFor(car);
            // physics with the browsed level instead of the installed one
            var test = spec.ClonePhysics();
            for (int i = 0; i < CareerData.Parts.Length; i++) { int l = i == part ? level : car.parts[i]; if (l > 0) CareerData.Parts[i].apply(test, l); }
            int pi0 = CarSpec.PIOf(P, spec.body.DriveRadius), pi1 = CarSpec.PIOf(test, spec.body.DriveRadius);
            string t0 = CarRoster.TierOfPI(pi0), t1 = CarRoster.TierOfPI(pi1);
            var def = CareerData.Parts[part];
            Spec(spec, P, null, test);
            string delta = pi1 == pi0 ? "" : $"\nPI {pi0} → <b>{pi1}</b>" + (t0 != t1 ? $"  <color=#ffb060>(moves the car to Tier {t1})</color>" : "");
            InfoText($"<b>{def.label}</b>\n{def.info}{delta}");
        }

        void Looks(OwnedCar car, CarSpec spec, string kind)
        {
            var c = gm.career;
            int cost = c.CosmeticCost(car, kind);
            Hints(("Q / E", "Section"), ("← →", "Choose"), ("ENTER", "Buy"), ("ESC", "Leave"));
            int sel = 0;
            // the stand shows a copy of the car with the choice applied; buying writes to the real one
            void Option(string name, Color colour, bool fitted, Action<OwnedCar> apply, bool free = false)
            {
                void Buy()
                {
                    if (fitted) return;
                    if (!free && !c.PayCosmetic(car, kind)) { gm.hud.Toast("NOT ENOUGH MONEY", GameUI.Bad); return; }
                    apply(car); c.Save(); gm.RefreshPlayerLook();
                    int at = nav.index;
                    current(); nav.Select(at);
                }
                if (fitted) sel = nav.items.Count;
                Card(name, null, fitted ? "FITTED" : free ? "FREE" : Career.Fmt(cost), fitted ? GameUI.Good : c.Money >= cost || free ? Color.white : GameUI.Bad, Buy, () =>
                {
                    Spec(spec, c.PhysicsFor(car));
                    InfoText($"<b>{name}</b>\nThe car on the stand shows it. Buying fits it.");
                    Button(fitted ? "FITTED" : free ? "FIT" : $"BUY  {Career.Fmt(cost)}", Buy, true, !fitted && (free || c.Money >= cost));
                    var look = JsonUtility.FromJson<OwnedCar>(JsonUtility.ToJson(car));
                    apply(look);
                    gm.RestyleDisplay(look);
                }, null, Icon.None, colour, false);
            }
            if (kind == "paint")
                foreach (var pc in PaintsFor(spec)) { var col = pc; Option(ColourName(col), col, Same(col, car.color), o => o.color = col); }
            else if (kind == "rim")
            {
                for (int i = 0; i < gm.roster.rimNames.Length; i++) { string nm = gm.roster.rimNames[i]; Option(nm, gm.roster.rimColors[i], nm == car.rim, o => o.rim = nm); }
                var set = spec.prefab ? spec.prefab.GetComponent<CarWheelSet>() : null; if (set) Option(set.label, set.color, car.rim == set.label, o => o.rim = set.label);
            }
            else if (kind == "caliper")
                foreach (var cc in gm.roster.calipers) { var col = cc; Option(ColourName(col), col, Same(col, car.caliper), o => o.caliper = col); }
            else
            {
                Option("Off", new Color(0.12f, 0.12f, 0.14f), !car.underglow, o => o.underglow = false, true);
                foreach (var cc in new[] { new Color(0.1f, 0.6f, 1f), new Color(1f, 0.15f, 0.6f), new Color(0.3f, 1f, 0.4f), new Color(0.7f, 0.3f, 1f), new Color(1f, 0.5f, 0.1f) })
                { var col = cc; Option(ColourName(col), col, car.underglow && Same(col, car.underglowColor), o => { o.underglow = true; o.underglowColor = col; }); }
            }
            nav.Select(sel);
        }

        // the car's factory paints first, then the shop's own
        List<Color> PaintsFor(CarSpec spec)
        {
            var cols = new List<Color> { spec.defaultColor };
            if (spec.paints != null) foreach (var c in spec.paints) if (!cols.Exists(q => Same(q, c))) cols.Add(c);
            foreach (var c in gm.roster.paints) if (!cols.Exists(q => Same(q, c))) cols.Add(c);
            return cols;
        }

        static bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.02f;

        // a plain name for a paint colour
        static string ColourName(Color c)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            if (v < 0.16f) return "Black";
            if (s < 0.12f) return v > 0.85f ? "White" : v > 0.55f ? "Silver" : "Graphite";
            float d = h * 360f;
            string n = d < 14f || d >= 345f ? "Red" : d < 40f ? "Orange" : d < 66f ? "Yellow" : d < 160f ? "Green" : d < 195f ? "Teal" : d < 255f ? "Blue" : d < 292f ? "Purple" : "Pink";
            return v < 0.45f ? "Dark " + n.ToLowerInvariant() : s < 0.45f ? "Pale " + n.ToLowerInvariant() : n;
        }

        void Repairs(OwnedCar car, CarSpec spec)
        {
            var c = gm.career;
            Hints(("Q / E", "Section"), ("ENTER", "Repair"), ("ESC", "Leave"));
            int cost = c.RepairCost(car);
            bool need = cost > 0;
            void Do()
            {
                if (!need) return;
                if (!c.Repair(car)) { gm.hud.Toast("NOT ENOUGH MONEY", GameUI.Bad); return; }
                gm.RefreshPlayerLook();
                current();
            }
            Card("Full repair", need ? $"Condition {Mathf.RoundToInt(car.health * 100)}%" : "Nothing to fix", need ? Career.Fmt(cost) : "OK", need ? c.Money >= cost ? Color.white : GameUI.Bad : GameUI.Good, Do, () =>
            {
                Spec(spec, c.PhysicsFor(car), car);
                InfoText(need ? "Straightens every panel and brings the engine back to full power." : "The car is in perfect condition.");
                Button(need ? $"REPAIR  {Career.Fmt(cost)}" : "NOTHING TO FIX", Do, true, need && c.Money >= cost);
            }, null, Icon.Wrench);
            nav.SelectFirst();
        }

        // ------------------------------------------------------------ city map
        public void OpenMap() => Show(() =>
        {
            Screen("City map", gm.race != null ? gm.race.ev.name : (touch ? "Tap a place for directions, pinch to zoom" : "Click a place for directions, scroll to zoom"), false, 620f, true);
            var body = scroll.parent.parent;
            var map = new MapView(gm.hud, gm);
            // choosing a place sets it as the destination; choosing it again clears it
            Action refresh = null;
            void Go(CityLayout.Location to)
            {
                if (gm.race != null || !gm.player) { map.Focus(to); return; }
                var pt = gm.player.transform; if (gm.gps.Target == to) { gm.gps.Clear(); map.Unfocus(); } else { gm.gps.Set(to, pt.position, pt.forward); map.Fit(gm.gps); }
                refresh?.Invoke();
            }
            map.AddToClassList("map-view");
            body.Add(map);
            var p = gm.player ? gm.player.transform.position : Vector3.zero;
            void Group(string title, string type)
            {
                Section(title);
                var l = CityLayout.Get().locations.FindAll(x => x.type == type);
                l.Sort((a, b) => Dist(a, p).CompareTo(Dist(b, p)));
                foreach (var loc in l)
                {
                    var lo = loc;
                    string sub = lo.type == "event" ? $"Tier {lo.ev.tier}  ·  {lo.ev.Difficulty.label}  ·  {Career.Fmt(lo.ev.reward)}" : lo.type == "dealer" ? "Tier " + string.Join(" and ", lo.dealer.tiers) + " cars" : null;
                    float d = Dist(lo, p);
                    var r = Row(lo.name, () => Go(lo), d < 950f ? $"{Mathf.RoundToInt(d / 10f) * 10} m" : $"{d / 1000f:F1} km", Hud.IconFor(lo), sub, true, () => map.Focus(lo));
                    r.icon.Color = lo.color; string far = r.value.text;
                    map.Picked += x => { if (x == lo) { nav.SelectElement(r.el); Go(lo); } };
                    void Mark() { bool on = gm.race == null && gm.gps.Target == lo; r.value.text = on ? Hud.Metres(gm.gps.Left).ToLowerInvariant().Replace("km", "km") : far; r.value.style.color = on ? new StyleColor(MapStyle.Dark.route) : new StyleColor(StyleKeyword.Null); r.detail.text = on ? "Destination  \u00b7  choose again to clear" : sub ?? ""; GameUI.Show(r.detail, r.detail.text != ""); }
                    refresh += Mark; Mark();
                }
            }
            Group("Garages", "garage");
            Group("Dealers", "dealer");
            Group("Tuning shops", "tuning");
            Group("Races", "event"); if (gm.player) map.Look(gm.player.transform.position); if (gm.race == null && gm.gps.Target != null) map.schedule.Execute(() => map.Fit(gm.gps)).StartingIn(30);
            Hints(("↑ ↓", "Select"), ("ENTER", "Set destination"), ("SCROLL", "Zoom"), ("M  ESC", "Close"));
        }, current != null);

        static float Dist(CityLayout.Location l, Vector3 p) => Vector2.Distance(new Vector2(l.x, l.z), new Vector2(p.x, p.z));
    }
}
