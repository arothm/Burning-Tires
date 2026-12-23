using System;
using System.Collections.Generic;
using System.IO;
using BurningTires.Vehicles;
using UnityEditor;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // Data/cars.json (exported from the three.js specs and identities) -> one CarSpec asset per car
    // in Data/Cars, the CarRoster, and a generated prefab per car.
    public static class CarCatalog
    {
        public const string Json = "Assets/BurningTires/Data/cars.json";
        public const string CarDir = "Assets/BurningTires/Data/Cars";
        public const string RosterPath = "Assets/BurningTires/Data/CarRoster.asset";

        [Serializable] class RimDto { public string name, color; }
        [Serializable] class CarDto { public string id, name, tier, cls, badge, color, model, rim; public string[] paints; public int price; public CarBody body; public CarPhysics physics; public CarLook look; }
        [Serializable] class FileDto { public CarDto[] cars; public string[] paints, calipers, aiNames; public RimDto[] rims; }

        static Color Hex(string h) => CarGen.Hex(h, Color.white);

        public static CarRoster Sync()
        {
            Directory.CreateDirectory(CarDir);
            var dto = JsonUtility.FromJson<FileDto>(File.ReadAllText(Json));
            var roster = AssetDatabase.LoadAssetAtPath<CarRoster>(RosterPath);
            if (roster == null) { roster = ScriptableObject.CreateInstance<CarRoster>(); AssetDatabase.CreateAsset(roster, RosterPath); }
            var specs = new List<CarSpec>();
            foreach (var c in dto.cars)
            {
                string path = $"{CarDir}/{c.id}.asset";
                var spec = AssetDatabase.LoadAssetAtPath<CarSpec>(path);
                if (spec == null) { spec = ScriptableObject.CreateInstance<CarSpec>(); AssetDatabase.CreateAsset(spec, path); }
                spec.id = c.id; spec.displayName = c.name; spec.tier = c.tier; spec.price = c.price;
                spec.carClass = c.cls; spec.badge = c.badge; spec.defaultColor = Hex(c.color);
                spec.model = c.model ?? ""; spec.rim = string.IsNullOrEmpty(c.rim) ? "Silver" : c.rim; spec.paints = c.paints != null ? Array.ConvertAll(c.paints, Hex) : new Color[0];
                spec.body = c.body; spec.physics = c.physics; spec.look = c.look ?? new CarLook();
                if (spec.physics.shiftTime <= 0f) spec.physics.shiftTime = 0.17f;
                if (spec.physics.roll <= 0f) spec.physics.roll = 35f;
                if (spec.physics.nitroTime <= 0f) spec.physics.nitroTime = 3.6f;
                if (string.IsNullOrEmpty(spec.body.spokes)) spec.body.spokes = "five";
                EditorUtility.SetDirty(spec);
                specs.Add(spec);
            }
            roster.cars = specs.ToArray();
            roster.paints = Array.ConvertAll(dto.paints, Hex);
            roster.calipers = Array.ConvertAll(dto.calipers, Hex);
            roster.rimNames = Array.ConvertAll(dto.rims, r => r.name);
            roster.rimColors = Array.ConvertAll(dto.rims, r => Hex(r.color));
            roster.aiNames = dto.aiNames;
            EditorUtility.SetDirty(roster);
            AssetDatabase.SaveAssets();
            return roster;
        }

        // Generates prefabs for every car (or the ids given).
        public static void GeneratePrefabs(CarRoster roster, ICollection<string> only = null)
        {
            CarGen.ResetCache();
            foreach (var spec in roster.cars)
            {
                if (only != null && only.Count > 0 && !only.Contains(spec.id)) continue;
                var t = DateTime.Now;
                CarGen.Prefab(spec);
                // keep the link on the asset (the generator's object may be replaced by a reimport)
                AssetDatabase.LoadAssetAtPath<CarSpec>($"{CarDir}/{spec.id}.asset").prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{GenAssets.PrefabDir}/{spec.id}.prefab");
                Debug.Log($"[BurningTires] car {spec.id}: {(DateTime.Now - t).TotalSeconds:0.0} s");
            }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Burning Tires/Generate Cars")]
        public static void GenerateAll()
        {
            TextureGen.ResetCache(); GenAssets.ResetSession();
            GeneratePrefabs(Sync());
        }
    }
}
