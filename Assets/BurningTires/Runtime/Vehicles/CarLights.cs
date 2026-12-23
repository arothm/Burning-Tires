using UnityEngine;

namespace BurningTires.Vehicles
{
    // Lamp emission per zone (head, tail/brake, reverse, indicators) through material property
    // blocks on the body LODs, so every car shares the lamp materials. Headlights also get real
    // spot lights when they are on (night, or the player switches them on with L).
    [RequireComponent(typeof(VehicleController))]
    public class CarLights : MonoBehaviour
    {
        public Renderer[] bodies;
        public int headIndex, tailIndex, reverseIndex, indicatorIndex;
        public Transform headL, headR, tailL, tailR;
        public Transform[] exhausts;

        [Tooltip("Headlights on. Set by the time of day for AI cars; the player toggles with L.")]
        public bool headlights;
        public int indicator; // -1 left, 1 right, 2 hazard
        public bool castLight = true;

        static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        static readonly Color HeadColor = new Color(1f, 0.93f, 0.82f), TailColor = new Color(1f, 0.04f, 0.02f),
                              RevColor = new Color(0.95f, 0.97f, 1f), IndColor = new Color(1f, 0.45f, 0.04f);

        VehicleController vc;
        MaterialPropertyBlock mpb;
        Light[] beams;
        float head = -1, tail = -1, rev = -1, ind = -1;

        void Awake()
        {
            vc = GetComponent<VehicleController>();
            mpb = new MaterialPropertyBlock();
        }

        void EnsureBeams()
        {
            if (beams != null || !castLight) return;
            // a long narrow beam from each lamp, and a soft wide one that shows the kerbs; phones, with
            // four lights per object, get one beam in the middle
            bool phone = Application.isMobilePlatform;
            beams = new Light[phone ? 1 : 3];
            for (int i = 0; i < beams.Length; i++)
            {
                var anchor = i == 1 ? headR : headL;
                if (!anchor) continue;
                var go = new GameObject("Beam", typeof(Light));
                go.transform.SetParent(anchor, false);
                bool wide = i == 2;
                go.transform.localRotation = Quaternion.Euler(wide ? 7f : 3.6f, i == 0 ? -5f : i == 1 ? 5f : 0f, 0f);
                if ((wide || phone) && headR) go.transform.position = (headL.position + headR.position) * 0.5f;
                var l = go.GetComponent<Light>();
                l.type = LightType.Spot;
                l.spotAngle = wide ? 118f : phone ? 60f : 46f; l.innerSpotAngle = wide ? 40f : 8f;
                l.range = wide ? 32f : 110f; l.intensity = wide ? 30f : phone ? 280f : 230f;
                l.color = HeadColor;
                l.shadows = LightShadows.None;
                l.renderMode = LightRenderMode.ForcePixel;
                beams[i] = l;
            }
        }

        void Set(int index, Color c, float k, ref float last)
        {
            if (Mathf.Approximately(k, last)) return;
            last = k;
            foreach (var r in bodies)
            {
                if (!r || index >= r.sharedMaterials.Length) continue;
                r.GetPropertyBlock(mpb, index);
                mpb.SetColor(EmissionId, c * k);
                r.SetPropertyBlock(mpb, index);
            }
        }

        void LateUpdate()
        {
            var c = vc.controls;
            var dmg = vc.Damage;
            bool headOk = !dmg || !dmg.HeadBroken, tailOk = !dmg || !dmg.TailBroken, alive = !dmg || !dmg.Wrecked;
            // only the driver's brakes light up, not a car the game holds still
            bool braking = !vc.Frozen && !c.hold && (c.brake > 0.1f && vc.ForwardSpeed > -0.5f || c.handbrake);
            bool beamOn = headlights && headOk && alive;
            Set(headIndex, HeadColor, !headOk ? 0f : beamOn ? 4f : 0.15f, ref head);
            Set(tailIndex, TailColor, tailOk && alive ? (headlights ? 2.6f : 0f) + (braking ? 6.5f : 0f) : 0f, ref tail);
            Set(reverseIndex, RevColor, vc.Gear == -1 ? 4f : 0f, ref rev);
            bool blink = indicator != 0 && Time.time % 0.8f < 0.4f;
            Set(indicatorIndex, IndColor, blink ? 6f : 0f, ref ind);
            if (beamOn) EnsureBeams();
            if (beams != null) foreach (var b in beams) if (b) b.enabled = beamOn;
        }
    }
}
