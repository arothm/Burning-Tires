using System.Collections.Generic;
using UnityEngine;

namespace BurningTires.Vehicles
{
    // Every car in the game, in tier order, plus the shared customisation options.
    [CreateAssetMenu(menuName = "Burning Tires/Car Roster")]
    public class CarRoster : ScriptableObject
    {
        public CarSpec[] cars;
        public Color[] paints;
        public string[] rimNames;
        public Color[] rimColors;
        public Color[] calipers;
        public string[] aiNames;

        public static readonly string[] Tiers = { "E", "D", "C", "B", "A" };
        public static readonly Dictionary<string, int> TierLimit = new Dictionary<string, int> { ["E"] = 370, ["D"] = 480, ["C"] = 590, ["B"] = 780, ["A"] = 999 };
        public static readonly Dictionary<string, Color> TierColor = new Dictionary<string, Color>
        {
            ["E"] = new Color32(0x9a, 0xa3, 0xad, 255), ["D"] = new Color32(0x3f, 0xbf, 0x6a, 255), ["C"] = new Color32(0x2f, 0x8c, 0xff, 255),
            ["B"] = new Color32(0xb4, 0x5c, 0xff, 255), ["A"] = new Color32(0xff, 0x8a, 0x1f, 255),
        };

        public static string TierOfPI(int pi)
        {
            foreach (var t in Tiers) if (pi <= TierLimit[t]) return t;
            return "A";
        }

        public bool Has(string id) => System.Array.Exists(cars, c => c && c.id == id);

        // the first car when there is no such id
        public CarSpec Get(string id)
        {
            foreach (var c in cars) if (c && c.id == id) return c;
            return cars.Length > 0 ? cars[0] : null;
        }

        public List<CarSpec> InTier(string tier)
        {
            var l = new List<CarSpec>();
            foreach (var c in cars) if (c && c.tier == tier) l.Add(c);
            return l;
        }
    }
}
