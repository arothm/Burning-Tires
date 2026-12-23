using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.Game
{
    // Paint, rim, caliper colour and underglow on a spawned car, through property blocks so the
    // generated materials stay shared.
    public static class CarAppearance
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        const int RimSlot = 1, CaliperSlot = 0;

        public static void Apply(GameObject car, Color paint, Color rim, Color caliper, Color? underglow)
        {
            var dmg = car.GetComponent<CarDamage>();
            if (dmg) dmg.SetPaint(paint);
            else
            {
                var lights = car.GetComponent<CarLights>();
                var mpb0 = new MaterialPropertyBlock();
                if (lights) foreach (var r in lights.bodies) { if (!r) continue; r.GetPropertyBlock(mpb0, 0); mpb0.SetColor(BaseColor, paint); r.SetPropertyBlock(mpb0, 0); }
            }
            var mpb = new MaterialPropertyBlock();
            foreach (var r in car.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name.StartsWith("Wheel") && r.sharedMaterials.Length > RimSlot)
                {
                    r.GetPropertyBlock(mpb, RimSlot); mpb.SetColor(BaseColor, rim); r.SetPropertyBlock(mpb, RimSlot);
                }
                else if (r.name == "Corner" && r.sharedMaterials.Length > CaliperSlot)
                {
                    r.GetPropertyBlock(mpb, CaliperSlot); mpb.SetColor(BaseColor, caliper); r.SetPropertyBlock(mpb, CaliperSlot);
                }
            }
            var glow = car.transform.Find("Underglow");
            if (underglow.HasValue)
            {
                Light l;
                if (!glow)
                {
                    var go = new GameObject("Underglow", typeof(Light));
                    go.transform.SetParent(car.transform, false);
                    go.transform.localPosition = new Vector3(0, 0.12f, 0);
                    go.transform.localRotation = Quaternion.Euler(90, 0, 0);
                    l = go.GetComponent<Light>();
                    l.type = LightType.Spot; l.spotAngle = 150f; l.innerSpotAngle = 90f; l.range = 2.2f; l.shadows = LightShadows.None;
                }
                else l = glow.GetComponent<Light>();
                l.color = underglow.Value; l.intensity = 6f;
            }
            else if (glow) Object.Destroy(glow.gameObject);
        }

        public static Color RimOf(CarRoster roster, string name)
        {
            int i = System.Array.IndexOf(roster.rimNames, name);
            return i >= 0 ? roster.rimColors[i] : new Color(0.79f, 0.8f, 0.82f);
        }

        public static void Apply(GameObject car, OwnedCar c, CarRoster roster)
        {
            Color rim = RimOf(roster, c.rim);
            var set = car.GetComponent<CarWheelSet>(); if (set) { bool on = c.rim == set.label; set.Show(on); if (on) rim = set.color; }
            Apply(car, c.color, rim, c.caliper, c.underglow ? c.underglowColor : (Color?)null);
        }
    }
}
