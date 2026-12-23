using System;
using UnityEngine;

namespace BurningTires.Vehicles
{
    // Body dimensions (metres) and body options. Field names match the three.js specs
    // (archive/threejs/src/vehicles/specs.js) and Data/cars.json, which is exported from them.
    [Serializable]
    public class CarBody
    {
        public float length = 3.98f, width = 1.76f, wheelbase = 2.46f, axleShift = 0.02f, track = 1.52f;
        [Tooltip("Distance between the rear wheels where it differs from the front; 0: the same.")]
        public float trackRear;
        public float TrackAt(bool front) => front || trackRear <= 0f ? track : trackRear;
        public float wheelRadius = 0.31f, tireWidthF = 0.21f, tireWidthR = 0.21f, rimRatio = 0.66f;
        [Tooltip("Rear wheels where they differ from the front; 0: the same.")]
        public float wheelRadiusRear, rimRatioRear;
        public float RadiusAt(bool front) => front || wheelRadiusRear <= 0f ? wheelRadius : wheelRadiusRear;
        public float RimAt(bool front) => front || rimRatioRear <= 0f ? rimRatio : rimRatioRear;
        public float DriveRadius => RadiusAt(false); // the engine drives the rear wheels
        public float rideHeight = 0.15f, noseHeight = 0.66f, hoodHeight = 0.9f, deckHeight = 1.04f, tailHeight = 1.02f, roofHeight = 1.44f;
        // stations along the length, 0 = rear bumper, 1 = front bumper:
        // windshield base, roof front, roof rear, rear-window base, B-pillar
        public float uWB = 0.7f, uRF = 0.58f, uRR = 0.16f, uRB = 0.08f, uB = 0.42f;
        public float cabinWidth = 0.9f, roofWidth = 0.76f, noseP = 4f, tailP = 10f, fender = 0.035f;
        // "", "roof", "ducktail", "wing", "bigwing"
        public string spoiler = "roof";
        public float wingHeight;
        public bool hoodScoop, hoodVents, sideIntake;
        public int exhaust = 1;
        // "five", "split5", "mesh", "turbine"
        public string spokes = "five";
    }

    // Drivetrain and tyres. Units: kg, N·m, rpm, N.
    [Serializable]
    public class CarPhysics
    {
        public float mass = 1050f, cgHeight = 0.5f, weightFront = 0.6f;
        public float torque = 175f, peakRpm = 5800f, redline = 7200f, idle = 850f;
        public float[] gears = { 3.6f, 2.1f, 1.45f, 1.1f, 0.89f, 0.76f };
        public float final = 4.06f, shiftTime = 0.17f;
        public float grip = 1f, downforce = 0.3f, drag = 0.38f, roll = 35f, brake = 10500f, steerMax = 0.62f;
        [Tooltip("Degrees the rear wheels turn at most: against the front ones at low speed, with them at high speed.")]
        public float rearSteer;
        public float nitroForce = 2800f, nitroTime = 3.6f;
        public int cylinders = 4;
        public float soundCharacter = 1f;
        public object MemberwiseCloneShallow() => MemberwiseClone();
    }

    // Per-car look (from the three.js identities): section style, lamp layout, grille, exhaust tips.
    [Serializable] public class Bulge { public float u0, u1, h, w, x; }
    [Serializable] public class Region { public float x, y0, y1; public bool on; }
    [Serializable] public class Corners { public float x0, x1, y0, y1, rise; public bool on; }
    // t: front (x0,x1,ny0,ny1,slant,sweep), rear (x0,x1,ny0,ny1,rise), wrap (x0,ny0,ny1,len),
    // side (dz0,dz1,ny0,ny1; refR = from the rear axle), cRear/cFront (halfWidth,ny0,ny1).
    // zone: 0 head, 1 tail, 2 stop, 3 reverse, 4 indicator, 6 DRL, 7 fog, 8 accent.
    [Serializable] public class Lamp { public string t, group; public float[] a; public bool refR; public int zone; }
    [Serializable] public class Tip { public float x, r, len, dy, u, oval = 1f, tilt; public bool up; }

    [Serializable]
    public class CarLook
    {
        // "", "round", "square", "taut", "faceted"
        public string section = "";
        public bool lampsLed;
        public Bulge[] bulges = new Bulge[0];
        public Region grille = new Region(), grilleLower = new Region();
        public bool grilleChrome;
        public Corners corners = new Corners();
        public Lamp[] lamps = new Lamp[0];
        public Tip[] tips = new Tip[0];
        public string caliper = "";
    }

    // Driver assists. The player drives with Sport; AI cars use Raw.
    [Serializable]
    public struct Handling
    {
        public float grip, stability, slipDamp, steerRate, tcs, wall, counter, offroad;
        public static readonly Handling Sport = new Handling { grip = 1.07f, stability = 2.6f, slipDamp = 0.8f, steerRate = 3.8f, tcs = 0.9f, wall = 0.7f, counter = 0.65f, offroad = 0.5f };
        public static readonly Handling Raw = new Handling { grip = 1f, stability = 0f, slipDamp = 0f, steerRate = 3.2f, tcs = 1f, wall = 1f, counter = 0.35f, offroad = 1f };
    }

    [CreateAssetMenu(menuName = "Burning Tires/Car Spec")]
    public class CarSpec : ScriptableObject
    {
        public string id = "pico";
        public string displayName = "Pico GTi";
        public string tier = "E";
        public int price = 12500;
        public string carClass = "";
        public string badge = "P";
        [Tooltip("The car's own body model (CarGen.Model), or empty for the shared platform shape.")]
        public string model = "";
        [Tooltip("Factory paints, offered first at the dealer.")]
        public Color[] paints = new Color[0];
        [Tooltip("Rim colour from the factory, a name from the roster.")]
        public string rim = "Silver";
        public Color defaultColor = new Color(0.91f, 0.91f, 0.92f);
        public CarBody body = new CarBody();
        public CarPhysics physics = new CarPhysics();
        public CarLook look = new CarLook();
        // generated prefab (set by the generator)
        public GameObject prefab;
        [Tooltip("Menu picture, rendered by the generator.")]
        public Texture2D thumb;

        // ---------------------------------------------------------------- derived numbers (specs.js)
        public int Horsepower => Mathf.RoundToInt(physics.torque * physics.peakRpm / 9549f * 1.36f);

        // km/h: power-limited and gearing-limited, whichever is lower
        public int TopSpeed => TopSpeedOf(physics, body.DriveRadius);
        public static int TopSpeedOf(CarPhysics P, float wheelRadius)
        {
            float power = P.torque * 0.95f * (P.peakRpm * 2f * Mathf.PI / 60f) * 0.86f, v = 10f;
            for (int i = 0; i < 60; i++) { float need = (P.drag * v * v + P.roll * v) * v; v = Mathf.Max(5f, v + (power - need) / (P.mass * 40f + 1f)); }
            float gearV = P.redline * 2f * Mathf.PI / 60f / (P.gears[P.gears.Length - 1] * P.final) * wheelRadius;
            return Mathf.RoundToInt(Mathf.Min(v, gearV) * 3.6f);
        }

        // Performance Index 100-999: decides the tier a car races in
        public int PI => PIOf(physics, body.DriveRadius);
        public static int PIOf(CarPhysics P, float wheelRadius)
        {
            float kwPerTon = P.torque * P.peakRpm / 9549f / (P.mass / 1000f);
            float pi = 120f + kwPerTon * 1.35f + (P.grip - 1f) * 300f + P.downforce * 12f + TopSpeedOf(P, wheelRadius) * 0.3f + P.brake / P.mass * 2f;
            return Mathf.Clamp(Mathf.RoundToInt(pi), 100, 999);
        }

        public CarPhysics ClonePhysics()
        {
            var c = (CarPhysics)physics.MemberwiseCloneShallow();
            c.gears = (float[])physics.gears.Clone();
            return c;
        }

        // 0..1 bars for the UI: speed, acceleration, handling, nitro
        public Vector4 Stats
        {
            get
            {
                var P = physics;
                float kwPerTon = P.torque * P.peakRpm / 9549f / (P.mass / 1000f);
                return new Vector4(Mathf.Min(1f, (TopSpeed - 120f) / 260f), Mathf.Min(1f, kwPerTon / 520f),
                    Mathf.Min(1f, (P.grip - 0.9f) / 0.48f * 0.75f + P.downforce / 3f * 0.25f), Mathf.Min(1f, P.nitroForce / P.mass / 4.6f));
            }
        }
    }
}
