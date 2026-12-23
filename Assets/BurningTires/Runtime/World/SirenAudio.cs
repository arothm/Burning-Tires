using BurningTires.Core;
using UnityEngine;

namespace BurningTires.World
{
    // Police siren (port of AudioSystem.createSiren): a sawtooth and a detuned square swept by a
    // slow LFO (wail), switching to a fast yelp close to the camera, through a band-pass.
    [RequireComponent(typeof(AudioSource))]
    public class SirenAudio : MonoBehaviour
    {
        public bool on;
        AudioSource src;
        volatile float tGain, tLfo = 0.3f, tDepth = 330f;
        float gain, lfoRate = 0.3f, depth = 330f;
        double p1, p2, plfo;
        float low, band;
        int sr;

        void Awake()
        {
            src = GetComponent<AudioSource>();
            sr = AudioSettings.outputSampleRate;
            var dc = AudioClip.Create("dc", sr, 1, sr, false);
            var d = new float[sr]; for (int i = 0; i < sr; i++) d[i] = 1f; dc.SetData(d, 0);
            src.clip = dc; src.loop = true; src.spatialBlend = 1f; src.minDistance = 12f; src.maxDistance = 600f;
            src.rolloffMode = AudioRolloffMode.Logarithmic; src.dopplerLevel = 0.6f; src.playOnAwake = false;
        }

        void Update()
        {
            bool play = on && Time.timeScale > 0f;
            if (play && !src.isPlaying) src.Play();
            if (!play && src.isPlaying) src.Stop();
            if (!play) return;
            var s = GraphicsOptions.Settings;
            tGain = 0.22f * (s != null ? s.effectsVolume : 0.9f);
            var cam = Camera.main;
            bool close = cam && Vector3.Distance(cam.transform.position, transform.position) < 35f;
            tLfo = close ? 4f : 0.3f;
            tDepth = close ? 260f : 330f;
        }

        void OnAudioFilterRead(float[] data, int channels)
        {
            float k = 1f - Mathf.Exp(-1f / (0.15f * sr));
            float fb = 2f * Mathf.Sin(Mathf.PI * 1150f / sr);
            for (int i = 0; i < data.Length; i += channels)
            {
                gain += (tGain - gain) * k; lfoRate += (tLfo - lfoRate) * k; depth += (tDepth - depth) * k;
                plfo += lfoRate / sr;
                float f = 950f + Mathf.Sin((float)(plfo * 2.0 * System.Math.PI)) * depth;
                p1 += f / sr; p2 += (f + 2f) / sr;
                float saw = (float)(2.0 * (p1 - System.Math.Floor(p1)) - 1.0);
                float sq = (p2 - System.Math.Floor(p2)) < 0.5 ? 1f : -1f;
                float x = saw + sq * 0.5f;
                low += fb * band; float high = x - low - 1.1f * band; band += fb * high;
                float o = band * gain;
                for (int c = 0; c < channels; c++) data[i + c] *= o;
            }
        }
    }
}
