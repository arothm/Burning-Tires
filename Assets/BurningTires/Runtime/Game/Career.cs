using System;
using System.Collections.Generic;
using System.IO;
using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.Game
{
    // The player's progress (port of Career.js): money, owned cars with their parts, paint and
    // condition, race wins and stats, the clock and where the car was left. Saved as JSON in the
    // persistent data folder; written after every purchase or race and every 15 s while driving.
    [Serializable]
    public class OwnedCar
    {
        public string uid, id;
        public Color color, caliper = new Color(0.82f, 0.09f, 0.09f);
        public string rim = "Silver";
        public bool underglow;
        public Color underglowColor = new Color(0.1f, 0.6f, 1f);
        public int[] parts = new int[CareerData.Parts.Length];
        public List<string> bought = new List<string>();
        public float spent, health = 1f;
        public float[] dents = new float[0];
    }

    [Serializable]
    public class CareerStats { public int races, wins, wrecks, busts, escapes; public float earnings; }

    [Serializable]
    public class CareerSave
    {
        public int version = 1;
        public int money = CareerData.StartMoney;
        public List<OwnedCar> cars = new List<OwnedCar>();
        public string current;
        public float hour = 17.5f;
        public bool hasPosition;
        public Vector3 position;
        public int world; // CityLayout.WorldVersion the position belongs to
        public float yaw;
        public CareerStats stats = new CareerStats();
        public List<string> winIds = new List<string>();
        public List<int> winCounts = new List<int>();
        public int uidCounter = 1;
    }

    public class Career
    {
        public static string SavePath => Path.Combine(Application.persistentDataPath, "career.json");
        public CareerSave data;
        public readonly CarRoster roster;

        public Career(CarRoster roster) { this.roster = roster; }

        public static bool HasSave => File.Exists(SavePath);

        public void New(string starterId = "pico")
        {
            data = new CareerSave();
            var c = NewCar(starterId, null);
            data.current = c.uid;
            Save();
        }

        public bool Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return false;
                data = JsonUtility.FromJson<CareerSave>(File.ReadAllText(SavePath));
                if (data == null || data.cars.Count == 0) return false;
                foreach (var c in data.cars) if (c.parts == null || c.parts.Length != CareerData.Parts.Length) Array.Resize(ref c.parts, CareerData.Parts.Length);
                Refunded = RefundRemovedCars(); if (Refunded > 0) Save();
                return true;
            }
            catch (Exception e) { Debug.LogWarning("[BurningTires] could not read the save: " + e.Message); return false; }
        }

        // what the save got back for cars that are no longer in the game
        public int Refunded { get; private set; }

        // cars that left the game are taken back at their full price, with what was spent on them
        public int RefundRemovedCars()
        {
            int back = 0;
            foreach (var c in data.cars) if (CareerData.RemovedCars.TryGetValue(c.id ?? "", out int price) && !roster.Has(c.id)) back += price + Mathf.RoundToInt(c.spent);
            if (back == 0) return 0;
            data.cars.RemoveAll(c => CareerData.RemovedCars.ContainsKey(c.id ?? "") && !roster.Has(c.id));
            AddMoney(back);
            if (data.cars.Count == 0) NewCar("pico", null);
            data.current = Current.uid;
            return back;
        }

        public bool readOnly; // test runs never touch the player's save

        public void Save()
        {
            if (readOnly) return;
            try
            {
                string tmp = SavePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(tmp, SavePath);
            }
            catch (Exception e) { Debug.LogWarning("[BurningTires] could not write the save: " + e.Message); }
        }

        public static void Erase() { if (File.Exists(SavePath)) File.Delete(SavePath); }

        public int Money => data.money;
        public void AddMoney(float n) { data.money = Mathf.Max(0, Mathf.RoundToInt(data.money + n)); }

        OwnedCar NewCar(string id, Color? color)
        {
            var spec = roster.Get(id);
            var c = new OwnedCar { uid = "c" + data.uidCounter++, id = id, color = color ?? spec.defaultColor, rim = spec.rim };
            data.cars.Add(c);
            return c;
        }

        public OwnedCar Current => data.cars.Find(c => c.uid == data.current) ?? data.cars[0];
        public void SetCurrent(string uid) { if (data.cars.Exists(c => c.uid == uid)) { data.current = uid; Save(); } }
        public bool Owns(string id) => data.cars.Exists(c => c.id == id);

        // ---------------------------------------------------------------- derived car data
        public CarSpec Spec(OwnedCar c) => roster.Get(c.id);
        public CarPhysics PhysicsFor(OwnedCar c)
        {
            var spec = Spec(c);
            var P = spec.ClonePhysics();
            for (int i = 0; i < CareerData.Parts.Length; i++) if (c.parts[i] > 0) CareerData.Parts[i].apply(P, c.parts[i]);
            return P;
        }
        public int PI(OwnedCar c) => CarSpec.PIOf(PhysicsFor(c), Spec(c).body.DriveRadius);
        public string Tier(OwnedCar c) => CarRoster.TierOfPI(PI(c));
        public static int TierIndex(string t) => Array.IndexOf(CarRoster.Tiers, t);

        // ---------------------------------------------------------------- dealer
        public OwnedCar BuyCar(string id, Color? color = null)
        {
            var spec = roster.Get(id);
            if (Money < spec.price) return null;
            AddMoney(-spec.price);
            var c = NewCar(id, color);
            data.current = c.uid;
            Save();
            return c;
        }

        public int SellValue(OwnedCar c) => Mathf.RoundToInt((Spec(c).price * 0.6f + c.spent * 0.4f) * (0.6f + 0.4f * c.health) / 100f) * 100;

        public bool SellCar(string uid)
        {
            if (data.cars.Count <= 1) return false;
            var c = data.cars.Find(x => x.uid == uid);
            if (c == null) return false;
            AddMoney(SellValue(c));
            data.cars.Remove(c);
            if (data.current == uid) data.current = data.cars[0].uid;
            Save();
            return true;
        }

        // ---------------------------------------------------------------- tuning shop
        public int PartCost(OwnedCar c, int part, int level) =>
            Mathf.Max(300, Mathf.RoundToInt(Spec(c).price * CareerData.Parts[part].weight * CareerData.LevelCost[level] / 50f) * 50);

        public bool PartOwned(OwnedCar c, int part, int level) => level == 0 || c.bought.Contains(CareerData.Parts[part].id + level);

        // buying a level installs it; owned levels can be swapped back for free
        public bool BuyPart(OwnedCar c, int part, int level)
        {
            if (!PartOwned(c, part, level))
            {
                int cost = PartCost(c, part, level);
                if (Money < cost) return false;
                AddMoney(-cost);
                c.spent += cost;
                c.bought.Add(CareerData.Parts[part].id + level);
            }
            c.parts[part] = level;
            Save();
            return true;
        }

        public int CosmeticCost(OwnedCar c, string kind)
        {
            int baseCost = kind == "paint" ? CareerData.PaintCost : kind == "rim" ? CareerData.RimCost : kind == "caliper" ? CareerData.CaliperCost : CareerData.UnderglowCost;
            return Mathf.RoundToInt(baseCost * CareerData.TierMult(Spec(c).tier) / 50f) * 50;
        }

        public bool PayCosmetic(OwnedCar c, string kind)
        {
            int cost = CosmeticCost(c, kind);
            if (Money < cost) return false;
            AddMoney(-cost);
            c.spent += cost * 0.3f;
            Save();
            return true;
        }

        public int FullRepairCost(OwnedCar c) => Mathf.RoundToInt((Spec(c).price * 0.1f + 400f) / 50f) * 50;
        public int RepairCost(OwnedCar c) => Mathf.RoundToInt(FullRepairCost(c) * (1f - c.health) / 10f) * 10;

        public bool Repair(OwnedCar c)
        {
            int cost = RepairCost(c);
            if (cost <= 0) { c.health = 1f; c.dents = new float[0]; return true; }
            if (Money < cost) return false;
            AddMoney(-cost);
            c.health = 1f; c.dents = new float[0];
            Save();
            return true;
        }

        public (int cost, int paid) WreckCar(OwnedCar c)
        {
            int cost = FullRepairCost(c), paid = Mathf.Min(Money, cost);
            AddMoney(-paid);
            c.health = 1f; c.dents = new float[0];
            data.stats.wrecks++;
            Save();
            return (cost, paid);
        }

        // ---------------------------------------------------------------- races
        public bool CanEnter(CareerData.RaceEvent e, OwnedCar c = null) => TierIndex(Tier(c ?? Current)) <= TierIndex(e.tier);
        public bool IsFirstWin(CareerData.RaceEvent e) => !data.winIds.Contains(e.id);
        public int Wins(CareerData.RaceEvent e) { int i = data.winIds.IndexOf(e.id); return i < 0 ? 0 : data.winCounts[i]; }

        // position: 1-based place, 0 = DNF
        public int AwardRace(CareerData.RaceEvent e, int position)
        {
            var st = data.stats;
            st.races++;
            int prize = 0;
            if (position > 0)
            {
                float k = position - 1 < CareerData.Payout.Length ? CareerData.Payout[position - 1] : 0.1f;
                prize = Mathf.RoundToInt(e.reward * k / 10f) * 10;
                if (position == 1)
                {
                    st.wins++;
                    int i = data.winIds.IndexOf(e.id);
                    if (i < 0) { prize += Mathf.RoundToInt(e.reward * 0.5f / 10f) * 10; data.winIds.Add(e.id); data.winCounts.Add(1); }
                    else data.winCounts[i]++;
                }
            }
            AddMoney(prize);
            st.earnings += prize;
            Save();
            return prize;
        }

        public (int cost, int paid) BustFine(CareerData.RaceEvent e)
        {
            data.stats.races++; data.stats.busts++;
            int cost = Mathf.RoundToInt((e.reward * 0.25f + 250f) / 50f) * 50, paid = Mathf.Min(Money, cost);
            AddMoney(-paid);
            Save();
            return (cost, paid);
        }

        public int EscapeBonus(CareerData.RaceEvent e, int disabled)
        {
            data.stats.escapes++;
            int bonus = Mathf.RoundToInt((e.reward * 0.25f + disabled * 250f) / 10f) * 10;
            AddMoney(bonus);
            data.stats.earnings += bonus;
            Save();
            return bonus;
        }

        public static string Fmt(float n) => "$" + Mathf.RoundToInt(n).ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
