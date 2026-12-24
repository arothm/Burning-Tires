using System;
using System.Collections.Generic;
using BurningTires.CameraRig;
using BurningTires.Core;
using BurningTires.UI;
using BurningTires.Vehicles;
using BurningTires.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BurningTires.Game
{
    // The game loop (port of main.js and FreeRoam.js): the main menu over the city, free roam
    // with the clock, location prompts, wrecks and towing, autosave; shops (garage, dealer,
    // tuning) with a showroom camera; races. Menus and the HUD call in here.
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public CarRoster roster;
        public GameObject barrierPrefab, gantryPrefab, arrowPrefab, lightBarPrefab;
        public Camera cam;
        public ChaseCamera chase;
        public Hud hud;
        public Menus menus;
        public GraphicsOptions graphics;

        public enum Mode { Menu, Free, Shop, Race }
        public Mode mode { get; private set; } = Mode.Menu;
        public Career career;
        public VehicleController player;
        public OwnedCar owned;
        public RaceSession race;
        public bool TestMode { get; private set; }
        public bool Paused { get; private set; }

        public const float HoursPerSecond = 1f / 30f; // a day every 12 minutes
        public const float InteractRadius = 7.5f;
        public float Hour { get => career?.data != null ? career.data.hour : menuHour; set { if (career?.data != null) career.data.hour = value; else menuHour = value; } }
        float menuHour = 18.6f;
        public static bool IsNight(float h) => h >= 19.5f || h < 5.5f;
        public bool Headlights => Hour >= 18.8f || Hour < 6.4f;
        public static event Action<float> HourChanged;

        public CityLayout.Location Nearby { get; private set; }
        public CityLayout.Location ShopLocation { get; private set; }
        CityLayout W;
        float saveTimer, wreckTimer;
        bool towed;
        float orbit;

        void Awake()
        {
            Instance = this;
            W = CityLayout.Get();
        }

        void Start()
        {
            CarInput.RecoverOverride = Recover;
            TestMode = Has("-bt-autodrive") || Has("-bt-race") || Has("-bt-ui");
            if (TestMode)
            {
                career = new Career(roster) { readOnly = true };
                career.New();
                career.data.hour = float.TryParse(Arg("-bt-hour"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var h) ? h : 14f;
                string carId = Arg("-bt-car");
                if (carId != null && roster.Get(carId)) { var c = career.data.cars[0]; c.id = carId; c.color = roster.Get(carId).defaultColor; }
                StartFreeRoam();
                // -bt-rich: money and a few cars, for the shop screens
                if (Has("-bt-rich"))
                {
                    career.data.money = 90000;
                    foreach (var id in new[] { "mako", "trevo", "sivik" }) if (roster.Get(id)) career.BuyCar(id);
                    career.SetCurrent(career.data.cars[0].uid); owned = career.Current;
                }
                if (Arg("-bt-gps") != null && player) gps.Set(W.GetLocation(Arg("-bt-gps")), player.transform.position, player.transform.forward); // drives there with -bt-autodrive
                string ev = Arg("-bt-race");
                if (ev != null)
                {
                    var loc = W.locations.Find(l => l.type == "event" && l.ev.id == ev) ?? W.locations.Find(l => l.type == "event");
                    StartRace(loc, true);
                }
                return;
            }
            ShowMenu();
        }

        // ------------------------------------------------------------ menu, career
        public void ShowMenu()
        {
            EndRace(false);
            CloseShop(false);
            if (player) { Destroy(player.gameObject); player = null; }
            mode = Mode.Menu;
            Paused = false;
            Time.timeScale = 1f;
            chase.enabled = false;
            hud.SetVisible(false);
            menus.OpenMain();
        }

        public void NewCareer()
        {
            career = new Career(roster);
            career.New();
            StartFreeRoam();
        }

        public bool ContinueCareer()
        {
            career = new Career(roster);
            if (!career.Load()) return false;
            StartFreeRoam();
            if (career.Refunded > 0) hud.Toast($"OLD CARS TAKEN BACK \u00b7 +{Career.Fmt(career.Refunded)}", Color.white);
            return true;
        }

        void StartFreeRoam()
        {
            gps.Clear();
            owned = career.Current;
            Vector3 pos; float yaw;
            if (career.data.hasPosition && career.data.world == CityLayout.WorldVersion && !TestMode) { pos = career.data.position; yaw = career.data.yaw; }
            else pos = W.SpawnAt(W.GetLocation("garage-home") ?? W.locations[0], out yaw);
            SpawnPlayer(owned, pos + Vector3.up * 0.5f, yaw);
            mode = Mode.Free;
            menus.CloseAll();
            hud.SetVisible(true);
            chase.enabled = true;
            chase.Snap();
        }

        public void SpawnPlayer(OwnedCar c, Vector3 pos, float yaw)
        {
            if (player) Destroy(player.gameObject);
            var spec = career.Spec(c);
            var go = Instantiate(spec.prefab, pos, Quaternion.Euler(0, yaw, 0));
            go.name = "Player " + spec.displayName;
            player = go.GetComponent<VehicleController>();
            player.isPlayer = true;
            player.SetPhysics(career.PhysicsFor(c));
            CarAppearance.Apply(go, c, roster);
            var dmg = player.Damage;
            if (dmg)
            {
                dmg.Restore(c.dents, c.health);
                dmg.Wrecks += OnWreck;
            }
            var input = go.GetComponent<CarInput>();
            if (input) input.enabled = !(TestMode && Has("-bt-race"));
            owned = c;
            chase.target = player;
            chase.Snap();
            hud.car = player;
            hud.SetCar(spec.displayName);
            var traffic = Traffic.Instance;
            if (traffic) { if ((pos - lastSpawn).sqrMagnitude > 400f * 400f) traffic.Clear(); lastSpawn = pos; traffic.SetFocus(go.transform); traffic.AddMover(go.GetComponent<Rigidbody>()); }
            Pedestrians.Instance?.SetFocus(go.transform);
            var stream = WorldStream.Instance; if (stream) { stream.focus = go.transform; stream.Landed(); } holding = false; HoldForWorld();
            var lights = go.GetComponent<CarLights>();
            if (lights) lights.headlights = Headlights;
            wreckTimer = 0; towed = false;
        }

        // The road under the car may still be loading: hold the car until it is there.
        Vector3 lastSpawn; bool holding; Vector3 heldVelocity; float sunk;
        void HoldForWorld()
        {
            var st = WorldStream.Instance; if (!st || !player || !player.gameObject.activeSelf) return; bool wait = st.Ready(player.transform.position, 30f) < 1f; if (wait == holding) return; holding = wait; var rb = player.GetComponent<Rigidbody>();
            if (wait) { heldVelocity = rb.linearVelocity; rb.isKinematic = true; } else { rb.isKinematic = false; rb.linearVelocity = heldVelocity; }
        }
        // a car in the river or the sea goes back to the road
        void Drown(float dt)
        {
            if (!player || holding || mode != Mode.Free && mode != Mode.Race) { sunk = 0f; return; } var p = player.transform.position; bool lake = new Vector2(p.x - W.lake.x, p.z - W.lake.z).magnitude < W.lakeR * 1.3f && p.y < W.lake.y - 0.7f; sunk = p.y < CityLayout.WaterY - 0.7f || lake ? sunk + dt : 0f; if (sunk > 1.1f) { sunk = 0f; Recover(player); hud.Toast("OUT OF THE WATER", Color.white); }
        }

        // write the car's condition and position into the save
        public void Persist()
        {
            if (career == null || !player || owned == null) return;
            var dmg = player.Damage;
            if (dmg && !dmg.Wrecked) { owned.health = dmg.Health; owned.dents = dmg.Serialize(); }
            if (mode == Mode.Free)
            {
                career.data.hasPosition = true;
                career.data.position = player.transform.position;
                career.data.world = CityLayout.WorldVersion;
                career.data.yaw = player.transform.eulerAngles.y;
            }
            career.Save();
        }

        public void SetPaused(bool p)
        {
            if (mode == Mode.Menu || mode == Mode.Shop) return;
            Paused = p;
            Time.timeScale = p ? 0f : 1f;
            AudioListener.pause = p;
            hud.SetVisible(!p); // the pause menu stands alone over the frozen frame
            if (p) menus.OpenPause(); else menus.CloseAll();
        }

        public void QuitToMenu() => Overlay.Load("Back to the menu", 0, () => { if (mode == Mode.Free) Persist(); if (race != null) { race.Abandon(); } SetPausedSilently(false); ShowMenu(); }, 1.2f);
        void SetPausedSilently(bool p) { if (!p) hud.SetVisible(true); Paused = p; Time.timeScale = p ? 0f : 1f; AudioListener.pause = p; }

        // behind the menu's artwork the camera draws nothing
        int worldMask; CameraClearFlags worldClear; bool hidden;
        void ShowWorld(bool on)
        {
            if (on != hidden || !cam) return; hidden = !on;
            if (hidden) { worldMask = cam.cullingMask; worldClear = cam.clearFlags; cam.cullingMask = 0; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; }
            else { cam.cullingMask = worldMask; cam.clearFlags = worldClear; }
            var probe = FindAnyObjectByType<Core.ProbeFollow>(); if (probe) probe.enabled = on;
        }

        // ------------------------------------------------------------ per frame
        void Update()
        {
            HoldForWorld(); Drown(Time.deltaTime); ShowWorld(mode != Mode.Menu || !menus.HasArt);
            float dt = Time.deltaTime;
            if (mode != Mode.Menu || true)
            {
                Hour = Mathf.Repeat(Hour + dt * HoursPerSecond, 24f);
                HourChanged?.Invoke(Hour);
            }
            if (Traffic.Instance) Traffic.Instance.night = Headlights;
            // a loading screen is up: nothing else moves on
            if (Overlay.Busy) return;
            bool map = Keyboard.current?.mKey.wasPressedThisFrame ?? false;
            if (map && (mode == Mode.Free || mode == Mode.Race)) { if (Paused) SetPaused(false); else OpenMap(); return; }
            bool esc = (Keyboard.current?.escapeKey.wasPressedThisFrame ?? false) || (Gamepad.current?.startButton.wasPressedThisFrame ?? false);

            switch (mode)
            {
                case Mode.Menu:
                    if (menus.HasArt) { var g = W.GetLocation("garage-home"); if (g != null) cam.transform.position = new Vector3(g.x, 3f, g.z); break; } // the world waits there, unseen
                    orbit += dt * 4f;
                    var c = new Vector3(0, 0, 0);
                    var home = W.GetLocation("garage-home");
                    if (home != null) c = new Vector3(home.x, 0, home.z);
                    // a slow orbit above the rooftops (the tallest towers reach about 200 m)
                    cam.transform.position = c + Quaternion.Euler(0, orbit, 0) * new Vector3(0, 240f, -420f);
                    cam.transform.LookAt(c + Vector3.up * 20f);
                    break;
                case Mode.Free:
                    if (esc && !menus.IsOpen) { SetPaused(true); break; }
                    if (esc && menus.IsOpen && Paused) { menus.Back(); break; }
                    if (Paused) break;
                    FreeRoam(dt);
                    break;
                case Mode.Shop:
                    // the stand turns slowly until someone turns it by hand; close-ups hold still
                    idleTurn += dt;
                    if (idleTurn > 0f && view == DisplayView.Car) displayYaw += dt * 9f;
                    if (room) room.stand.localRotation = Quaternion.Slerp(room.stand.localRotation, Quaternion.Euler(0, displayYaw, 0), 1f - Mathf.Exp(-9f * dt));
                    PlaceShopCamera(1f - Mathf.Exp(-6f * dt));
                    break;
                case Mode.Race:
                    if (esc && !menus.IsOpen && race != null && race.state != RaceSession.State.Done) { SetPaused(true); break; }
                    if (esc && menus.IsOpen && Paused) { menus.Back(); break; }
                    if (Paused) break;
                    race?.Update(dt);
                    break;
            }
            if (player)
            {
                var lights = player.GetComponent<CarLights>();
                if (lights && !lightsManual) lights.headlights = Headlights;
                if (Keyboard.current != null && Keyboard.current.lKey.wasPressedThisFrame && lights) { lightsManual = true; lights.headlights = !lights.headlights; }
            }
        }
        bool lightsManual;

        // directions to the place chosen on the map
        public readonly Gps gps = new Gps();

        void FreeRoam(float dt)
        {
            if (!player) return;
            if (gps.Update(player.transform.position, player.transform.forward, dt)) { hud.Toast($"ARRIVED  \u00b7  {gps.Target.name.ToUpperInvariant()}", Color.white); if (TestMode) Debug.Log($"[BurningTires] gps: arrived at {gps.Target.name}, t {Time.timeSinceLevelLoad:F0}"); gps.Clear(); }
            // wreck: burn for a moment, then a tow to the nearest garage
            if (player.Wrecked)
            {
                wreckTimer += dt;
                if (wreckTimer > 3.2f && !towed) { towed = true; Tow(); }
                return;
            }
            // nitro refills slowly while cruising
            if (!player.NitroActive) player.RefillNitro(dt * 0.03f);
            Nearby = player.SpeedMs < 9f ? FindNearby() : null;
            hud.Prompt(Nearby);
            bool enter = (Keyboard.current?.enterKey.wasPressedThisFrame ?? false) || (Keyboard.current?.eKey.wasPressedThisFrame ?? false) || (Gamepad.current?.buttonNorth.wasPressedThisFrame ?? false);
            if (Nearby != null && enter) EnterLocation(Nearby);
            saveTimer += dt;
            if (saveTimer > 15f && !TestMode) { saveTimer = 0; Persist(); }
        }

        CityLayout.Location FindNearby()
        {
            CityLayout.Location best = null; float bd = InteractRadius;
            var p = player.transform.position;
            foreach (var l in W.locations)
            {
                float d = Vector2.Distance(new Vector2(l.x, l.z), new Vector2(p.x, p.z));
                if (d < bd) { bd = d; best = l; }
            }
            return best;
        }

        // what the HUD's prompt card says about a location
        public (string title, string body, bool ok) PromptInfo(CityLayout.Location loc)
        {
            if (loc.type == "event")
            {
                var e = loc.ev;
                bool ok = career.CanEnter(e);
                string night = IsNight(Hour) ? " · <color=#ff5a50>POLICE</color>" : "";
                return (e.name.ToUpperInvariant(), ok ? $"Tier {e.tier} race · {e.Difficulty.label} · {Career.Fmt(e.reward)}{night}" : $"<color=#ff6a60>Your car is too fast: Tier {career.Tier(owned)}</color>", ok);
            }
            string kind = loc.type == "dealer" ? $"Car dealer · Tier {string.Join(" & ", loc.dealer.tiers)} cars" : loc.type == "tuning" ? "Tuning shop · upgrades, paint, repairs" : "Garage · switch cars";
            return (loc.name.ToUpperInvariant(), kind, true);
        }

        public string PromptFor(CityLayout.Location loc)
        {
            if (loc.type == "event")
            {
                var e = loc.ev;
                bool ok = career.CanEnter(e);
                string night = IsNight(Hour) ? " · <color=#ff5050>POLICE</color>" : "";
                return $"<b>{e.name.ToUpperInvariant()}</b>\nTier {e.tier} race · {e.Difficulty.label} · {Career.Fmt(e.reward)}{night}\n" +
                       (ok ? "<color=#ffb070>Press ENTER to race</color>" : $"<color=#ff6060>Your car is too fast: Tier {career.Tier(owned)}</color>");
            }
            string kind = loc.type == "dealer" ? $"Car dealer · Tier {string.Join(" & ", loc.dealer.tiers)} cars" : loc.type == "tuning" ? "Tuning shop · upgrades, paint, repairs" : "Garage · switch cars";
            return $"<b>{loc.name.ToUpperInvariant()}</b>\n{kind}\n<color=#ffb070>Press ENTER to go in</color>";
        }

        void OnWreck()
        {
            if (mode != Mode.Free) return;
            wreckTimer = 0; towed = false;
            hud.Toast($"WRECKED · TOW {Career.Fmt(career.FullRepairCost(owned))}", new Color(1f, 0.25f, 0.2f));
        }

        void Tow()
        {
            var p = player.transform.position;
            var garage = W.NearestOf("garage", p.x, p.z);
            var (cost, paid) = career.WreckCar(owned);
            var at = W.SpawnAt(garage, out float yaw);
            SpawnPlayer(owned, at + Vector3.up * 0.5f, yaw);
            Persist();
            hud.Toast($"TOWED TO {garage.name.ToUpperInvariant()} · -{Career.Fmt(paid)}{(paid < cost ? " (all you had)" : "")}", new Color(1f, 0.35f, 0.3f));
        }

        // R: back onto the nearest road, facing along it
        void Recover(VehicleController v)
        {
            if (race != null && v == player && race.state != RaceSession.State.Done && race.state != RaceSession.State.Escape) { race.ResetPlayer(); return; }
            var p = W.Recover(v.transform.position, v.transform.forward, out float yaw);
            v.ResetTo(p + Vector3.up * 0.4f, yaw);
            hud.Toast("RESET", Color.white);
        }

        // ------------------------------------------------------------ shops and events
        public void EnterLocation(CityLayout.Location loc)
        {
            if (gps.Target == loc) gps.Clear();
            if (loc.type == "event")
            {
                if (!career.CanEnter(loc.ev)) { hud.Toast("TOO FAST FOR THIS TIER", new Color(1f, 0.3f, 0.3f)); return; }
                hud.Prompt(null, Color.white);
                menus.OpenEvent(loc);
                player.Frozen = true;
                return;
            }
            player.Frozen = true;
            Overlay.Fade(() => EnterShop(loc));
        }

        // into the showroom: the car on the street is put away and one stands in the room instead
        void EnterShop(CityLayout.Location loc)
        {
            if (mode != Mode.Free || !player) return;
            Persist();
            ShopLocation = loc;
            hud.Prompt(null, Color.white);
            mode = Mode.Shop;
            chase.enabled = false;
            hud.SetVisible(false);
            room = Showroom.Find(loc.type);
            if (room) room.Open();
            DayNight.Instance?.Apply(Hour, true);
            player.gameObject.SetActive(false);
            displayYaw = 212f; displayZoom = 0f; idleTurn = 0f;
            menus.OpenShop(loc);
            PlaceShopCamera(1f);
        }

        public void CancelEvent() { if (player) player.Frozen = false; menus.CloseAll(); }

        // ------------------------------------------------------------ the showroom
        public enum DisplayView { Car, Wheel, Low }
        Showroom room;
        GameObject display;
        CarSpec displaySpec; OwnedCar displayOwned;
        DisplayView view;
        float displayYaw, displayZoom, idleTurn;
        readonly List<GameObject> parked = new List<GameObject>();

        // puts a car on the stand (or repaints the one that is there)
        public void Display(CarSpec spec, Color paint, OwnedCar look = null, DisplayView v = DisplayView.Car)
        {
            if (v != view) { view = v; idleTurn = 0f; if (v == DisplayView.Wheel) displayYaw = 284f; else displayYaw = 212f; }
            if (display && displaySpec == spec && displayOwned == look && look == null)
            {
                CarAppearance.Apply(display, paint, CarAppearance.RimOf(roster, spec.rim), new Color(0.82f, 0.09f, 0.09f), null);
                return;
            }
            if (!(display && displaySpec == spec && displayOwned == look))
            {
                if (display) Destroy(display);
                display = StandingCar(spec, paint, look, room ? room.stand : player.transform);
                displaySpec = spec; displayOwned = look;
                room?.RefreshReflections();
            }
            else RestyleDisplay(look);
        }

        // the look being browsed (paint, rims, glow) on the car that is already there
        public void RestyleDisplay(OwnedCar look)
        {
            if (!display) return;
            CarAppearance.Apply(display, look, roster);
        }

        public void TurnDisplay(float degrees) { displayYaw += degrees; idleTurn = -4f; }
        public void ZoomDisplay(float d) => displayZoom = Mathf.Clamp(displayZoom + d, -2.4f, 1.2f);

        // cars parked around the room (null clears them)
        public void FillSlots(List<(CarSpec spec, Color paint, OwnedCar look)> cars)
        {
            foreach (var p in parked) if (p) Destroy(p);
            parked.Clear();
            if (cars == null || !room || room.slots == null) return;
            int max = Application.isMobilePlatform ? 1 : room.slots.Length;
            for (int i = 0; i < cars.Count && parked.Count < max; i++)
                parked.Add(StandingCar(cars[i].spec, cars[i].paint, cars[i].look, room.slots[parked.Count]));
            room.RefreshReflections();
        }

        // a car without its driver, sound or physics
        GameObject StandingCar(CarSpec spec, Color paint, OwnedCar look, Transform at)
        {
            var go = Instantiate(spec.prefab, at.position + Vector3.up * 0.02f, at.rotation);
            foreach (var mb in go.GetComponentsInChildren<MonoBehaviour>()) if (!(mb is CarLights) && !(mb is CarDamage)) mb.enabled = false;
            go.GetComponent<Rigidbody>().isKinematic = true;
            foreach (var c in go.GetComponentsInChildren<Collider>()) c.enabled = false;
            var lights = go.GetComponent<CarLights>();
            if (lights) lights.castLight = false;
            if (look != null)
            {
                CarAppearance.Apply(go, look, roster);
                var d = go.GetComponent<CarDamage>();
                if (d && look.dents != null && look.dents.Length > 0) d.Restore(look.dents, look.health);
            }
            else CarAppearance.Apply(go, paint, CarAppearance.RimOf(roster, spec.rim), new Color(0.82f, 0.09f, 0.09f), null);
            var contact = go.transform.Find("Contact");
            if (contact) contact.gameObject.SetActive(true); // the soft shadow under a parked car
            go.transform.SetParent(at, true);
            return go;
        }

        void PlaceShopCamera(float blend)
        {
            var at = room ? room.stand.parent : null;
            Vector3 P(Vector3 v) => at ? at.TransformPoint(v) : (player ? player.transform.position : Vector3.zero) + v;
            Vector3 pos, look; float fov;
            switch (view)
            {
                case DisplayView.Wheel: pos = new Vector3(-1.1f, 0.85f, -3.5f); look = new Vector3(-0.62f, 0.2f, 0f); fov = 40f; break;
                case DisplayView.Low: pos = new Vector3(-0.4f, 0.65f, -6.4f); look = new Vector3(0.85f, 0.12f, 0f); fov = 40f; break;
                default: pos = new Vector3(-0.3f, 1.7f, -7.1f); look = new Vector3(0.95f, 0.2f, 0f); fov = 40f; break;
            }
            pos += (look - pos).normalized * -displayZoom;
            var t = cam.transform;
            t.position = Vector3.Lerp(t.position, P(pos), blend);
            var rot = Quaternion.LookRotation(P(look) - P(pos), Vector3.up);
            t.rotation = Quaternion.Slerp(t.rotation, rot, blend);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, blend);
        }

        // apply changes made in a shop to the player's car and the one on the stand
        public void RefreshPlayerLook()
        {
            if (!player) return;
            CarAppearance.Apply(player.gameObject, owned, roster); player.SetPhysics(career.PhysicsFor(owned));
            if (display && displayOwned == owned)
            {
                CarAppearance.Apply(display, owned, roster);
                var d = display.GetComponent<CarDamage>();
                if (d && (owned.dents == null || owned.dents.Length == 0)) d.Repair();
            }
        }

        public void LeaveShop() => Overlay.Fade(() => CloseShop());

        public void CloseShop(bool respawn = true)
        {
            if (mode != Mode.Shop) return;
            if (display) { Destroy(display); display = null; }
            displaySpec = null; displayOwned = null; view = DisplayView.Car;
            FillSlots(null);
            if (room) { room.Close(); room = null; }
            mode = Mode.Free;
            var loc = ShopLocation;
            ShopLocation = null;
            if (respawn && loc != null)
            {
                var at = W.SpawnAt(loc, out float yaw);
                SpawnPlayer(career.Current, at + Vector3.up * 0.5f, yaw);
                Persist();
            }
            if (player) { player.gameObject.SetActive(true); player.Frozen = false; }
            chase.enabled = true;
            chase.Snap();
            hud.SetVisible(true);
            menus.CloseAll();
            DayNight.Instance?.Apply(Hour, true);
        }

        // ------------------------------------------------------------ loading screens
        public void EnterCity(bool fresh) => Overlay.Load("Entering the city", 1, () => { if (fresh || !ContinueCareer()) NewCareer(); }, 2.2f);
        public void LoadRace(CityLayout.Location loc) => Overlay.Load(loc.ev.name, 2, () => StartRace(loc), 2.2f);

        // the city map, straight from the road (M, or a tap on the minimap)
        public void OpenMap()
        {
            if ((mode != Mode.Free && mode != Mode.Race) || menus.IsOpen || Overlay.Busy) return;
            Paused = true; Time.timeScale = 0f; AudioListener.pause = true;
            hud.SetVisible(false);
            menus.OpenMap();
        }

        public void StartRace(CityLayout.Location loc, bool autopilot = false)
        {
            if (race != null) return;
            if (!TestMode) Persist();
            menus.CloseAll();
            mode = Mode.Race;
            chase.enabled = true;
            hud.SetVisible(true);
            Nearby = null;
            hud.Prompt(null, Color.white);
            race = new RaceSession(this, loc, autopilot);
            hud.race = race;
            chase.Snap();
        }

        public void OnRaceComplete(RaceSession r)
        {
            if (player) { player.Frozen = r.finishPlace < 0; }
            menus.OpenResults(r);
        }

        // results closed (or race abandoned): back to free roam where the car stands
        public void EndRace(bool persist = true)
        {
            if (race == null) return;
            race.Dispose();
            race = null;
            hud.race = null;
            mode = Mode.Free;
            menus.CloseAll();
            if (player)
            {
                if (player.Wrecked) { towed = true; Tow(); }
                player.Frozen = false;
            }
            if (persist && !TestMode) Persist();
        }

        public void RetryRace(CityLayout.Location loc) => Overlay.Load(loc.ev.name, 2, () =>
        {
            EndRace(false);
            owned.health = Mathf.Max(owned.health, player && player.Damage ? player.Damage.Health : 1f);
            StartRace(loc);
        });

        void OnApplicationQuit() { if (mode == Mode.Free && !TestMode) Persist(); }

        public static bool Has(string name) => Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;
        public static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }
    }
}
