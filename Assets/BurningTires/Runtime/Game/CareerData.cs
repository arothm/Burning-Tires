using System;
using UnityEngine;

namespace BurningTires.Game
{
    // Static career definitions, ported from archive/threejs/src/game/Career.js: tuning parts,
    // race events and difficulties, dealers and prices.
    public static class CareerData
    {
        public const int StartMoney = 3000;

        // cars that are no longer in the game and what they cost: a save that still has one gets its money back
        public static readonly System.Collections.Generic.Dictionary<string, int> RemovedCars = new System.Collections.Generic.Dictionary<string, int>
        {
            ["ranger"] = 9000, ["breeze"] = 11000, ["bandit"] = 22000, ["saber"] = 26000, ["vector"] = 30000, ["cobalt"] = 34000,
            ["stallion"] = 48000, ["tempest"] = 58000, ["ronin"] = 66000, ["hornet"] = 74000, ["nomad"] = 112000, ["valkyr"] = 128000,
            ["kestrel"] = 150000, ["raptor"] = 178000, ["phantom"] = 290000, ["aurora"] = 360000, ["spectre"] = 420000, ["zenith"] = 520000,
        };

        // ---------------------------------------------------------------- tuning parts
        public static readonly string[] PartLevels = { "Stock", "Street", "Sport", "Race" };
        public static readonly float[] LevelCost = { 0f, 0.06f, 0.13f, 0.25f };

        public class Part
        {
            public string id, label, info;
            public float weight;
            public Action<Vehicles.CarPhysics, int> apply;
        }

        public static readonly Part[] Parts =
        {
            new Part { id = "engine", label = "Engine", info = "Cams, pistons and ECU: more torque", weight = 1f, apply = (P, l) => P.torque *= 1 + 0.07f * l },
            new Part { id = "turbo", label = "Forced induction", info = "Bigger turbo / supercharger: torque and revs", weight = 0.9f, apply = (P, l) => { P.torque *= 1 + 0.05f * l; P.peakRpm *= 1 + 0.02f * l; P.redline *= 1 + 0.015f * l; } },
            new Part { id = "transmission", label = "Transmission", info = "Quicker shifts, shorter final drive", weight = 0.6f, apply = (P, l) => { P.final *= 1 + 0.025f * l; P.shiftTime = 0.17f * (1 - 0.2f * l); } },
            new Part { id = "tyres", label = "Tyres", info = "Softer, wider compounds: more grip", weight = 0.5f, apply = (P, l) => P.grip += 0.035f * l },
            new Part { id = "brakes", label = "Brakes", info = "Bigger discs and calipers", weight = 0.45f, apply = (P, l) => P.brake *= 1 + 0.1f * l },
            new Part { id = "suspension", label = "Suspension & aero", info = "Lower, stiffer, more downforce", weight = 0.6f, apply = (P, l) => { P.downforce += 0.18f * l; P.grip += 0.01f * l; P.cgHeight *= 1 - 0.04f * l; } },
            new Part { id = "weight", label = "Weight reduction", info = "Carbon panels, stripped interior", weight = 0.7f, apply = (P, l) => P.mass *= 1 - 0.035f * l },
            new Part { id = "nitro", label = "Nitrous", info = "More boost and a bigger bottle", weight = 0.5f, apply = (P, l) => { P.nitroForce *= 1 + 0.12f * l; P.nitroTime = 3.6f * (1 + 0.2f * l); } },
        };

        public static float TierMult(string tier) => tier switch { "D" => 1.5f, "C" => 2.2f, "B" => 3.5f, "A" => 5f, _ => 1f };
        public const int PaintCost = 400, RimCost = 600, CaliperCost = 250, UnderglowCost = 800;

        // ---------------------------------------------------------------- events
        public class Difficulty { public string id, label; public float skill, reward; public int opponents, laps; public Color color; }

        public static readonly Difficulty Easy = new Difficulty { id = "easy", label = "Easy", skill = 0.82f, opponents = 3, laps = 2, reward = 1f, color = new Color32(0x3f, 0xbf, 0x6a, 255) };
        public static readonly Difficulty Medium = new Difficulty { id = "medium", label = "Medium", skill = 0.93f, opponents = 5, laps = 2, reward = 1.6f, color = new Color32(0xff, 0xb0, 0x00, 255) };
        public static readonly Difficulty Hard = new Difficulty { id = "hard", label = "Hard", skill = 1.01f, opponents = 7, laps = 3, reward = 2.4f, color = new Color32(0xff, 0x3b, 0x30, 255) };
        public static Difficulty Diff(string id) => id == "hard" ? Hard : id == "medium" ? Medium : Easy;

        public static readonly float[] Payout = { 1f, 0.55f, 0.35f }; // 1st, 2nd, 3rd; everyone else gets 10%

        public class RaceEvent
        {
            public string id, name, tier, diff;
            public bool skyway;
            public int reward;
            public Difficulty Difficulty => Diff(diff);
        }

        static int TierReward(string t) => t switch { "D" => 5000, "C" => 9000, "B" => 16000, "A" => 30000, _ => 2500 };

        static RaceEvent Ev(string id, string name, string tier, string diff, bool sky = false) =>
            new RaceEvent { id = id, name = name, tier = tier, diff = diff, skyway = sky, reward = Mathf.RoundToInt(TierReward(tier) * Diff(diff).reward / 100f) * 100 };

        public static readonly RaceEvent[] Events =
        {
            Ev("e1", "Rookie Run", "E", "easy"),
            Ev("e2", "Dockside Dash", "E", "medium"),
            Ev("e3", "Old Town Brawl", "E", "hard"),
            Ev("d1", "Skyline Sprint", "D", "easy", true),
            Ev("d2", "Harbor Hustle", "D", "medium"),
            Ev("d3", "Runway Rumble", "D", "hard"),
            Ev("c1", "Neon Nights", "C", "easy"),
            Ev("c2", "Cobblestone Cup", "C", "medium"),
            Ev("c3", "Skyline Showdown", "C", "hard", true),
            Ev("b1", "Terminal Velocity", "B", "easy"),
            Ev("b2", "Container Chaos", "B", "medium"),
            Ev("b3", "Harbor Masters", "B", "hard"),
            Ev("a1", "Old Town Royale", "A", "easy"),
            Ev("a2", "Skyline Legends", "A", "medium", true),
            Ev("a3", "The Grand Finale", "A", "hard", true),
            // beyond the city
            Ev("m1", "Garden Loop", "E", "easy"),
            Ev("m2", "Harvest Run", "D", "easy"),
            Ev("m3", "Canyon Carver", "C", "medium"),
            Ev("m5", "Hilltop Dash", "C", "easy"),
            Ev("m4", "Pine Pass", "B", "medium"),
        };

        public static RaceEvent GetEvent(string id) => Array.Find(Events, e => e.id == id);

        // ---------------------------------------------------------------- dealers
        public class Dealer { public string id, name; public string[] tiers; }
        public static readonly Dealer[] Dealers =
        {
            new Dealer { id = "budget", name = "Budget Autos", tiers = new[] { "E", "D" } },
            new Dealer { id = "velocity", name = "Velocity Motors", tiers = new[] { "C", "B" } },
            new Dealer { id = "apex", name = "Apex Exotics", tiers = new[] { "B", "A" } },
        };
    }
}
