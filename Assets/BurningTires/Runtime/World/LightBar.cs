using UnityEngine;

namespace BurningTires.World
{
    // Police light bar: alternating red/blue flashes (lens emission and two point lights).
    public class LightBar : MonoBehaviour
    {
        public MeshRenderer body;
        public Light red, blue;
        public bool on;
        public float phase;
        public int pattern;
        MaterialPropertyBlock mpb;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        SirenAudio siren;
        void Awake() { mpb = new MaterialPropertyBlock(); phase = Random.value * 4f; siren = gameObject.AddComponent<SirenAudio>(); }

        void Update()
        {
            if (siren) siren.on = on;
            float t = Time.time * 1.6f + phase;
            float r = 0, b = 0;
            if (on)
            {
                float f = Mathf.Repeat(t, 1f);
                if (pattern == 0) { r = f < 0.5f ? Flash(f * 2f) : 0; b = f >= 0.5f ? Flash(f * 2f - 1f) : 0; }
                else { r = Mathf.Sin(t * 9f) > 0.3f && f < 0.5f ? 1 : 0; b = Mathf.Sin(t * 9f) > 0.3f && f >= 0.5f ? 1 : 0; }
            }
            body.GetPropertyBlock(mpb, 1); mpb.SetColor(Emission, new Color(1f, 0.08f, 0.05f) * r * 30f); body.SetPropertyBlock(mpb, 1);
            body.GetPropertyBlock(mpb, 2); mpb.SetColor(Emission, new Color(0.1f, 0.25f, 1f) * b * 30f); body.SetPropertyBlock(mpb, 2);
            if (red) { red.intensity = r * 14f; red.enabled = r > 0.01f; }
            if (blue) { blue.intensity = b * 16f; blue.enabled = b > 0.01f; }
        }

        static float Flash(float x) => x < 0.15f || (x > 0.3f && x < 0.45f) ? 1f : 0f;
    }
}
