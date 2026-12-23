using System.Collections.Generic;
using BurningTires.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BurningTires.Vehicles
{
    // Car effects for every driven car near the camera (port of Effects.js): tyre smoke and skid
    // marks from sliding or spinning tyres, sparks from scrapes and hits, nitro flames and
    // backfire pops at the exhausts. Three shared world-space particle systems are fed with
    // Emit(), and the skid marks are one ring-buffer mesh (cheaper than decals, works on phones).
    public class CarFx : MonoBehaviour
    {
        public static CarFx Instance { get; private set; }
        public Material smokeMaterial, sparkMaterial, flameMaterial, skidMaterial;
        public float range = 140f;
        public int skidQuads = 3000;

        ParticleSystem smoke, sparks, flames;
        Mesh skid;
        Vector3[] sv; Vector3[] sn; Vector2[] su; Color32[] sc;
        int skidHead; bool skidDirty;
        float detail = 1f;

        class Track { public bool active; public Vector3 l, r; public float dist; public byte alpha; }
        readonly Dictionary<VehicleController, Track[]> tracks = new Dictionary<VehicleController, Track[]>();
        readonly HashSet<VehicleController> hooked = new HashSet<VehicleController>();

        void Awake()
        {
            Instance = this;
            smoke = MakeSystem("Tyre Smoke", smokeMaterial, 2000, ParticleSystemRenderMode.Billboard);
            var m = smoke.main; m.gravityModifier = -0.03f;
            var sz = smoke.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 0.35f), new Keyframe(1, 1.6f)));
            var col = smoke.colorOverLifetime; col.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.55f, 0.08f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var rot = smoke.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
            var noise = smoke.noise; noise.enabled = true; noise.strength = 0.6f; noise.frequency = 0.35f; noise.quality = ParticleSystemNoiseQuality.Low;

            sparks = MakeSystem("Sparks", sparkMaterial, 1200, ParticleSystemRenderMode.Stretch);
            var sm = sparks.main; sm.gravityModifier = 1.4f;
            var sr = sparks.GetComponent<ParticleSystemRenderer>(); sr.velocityScale = 0.035f; sr.lengthScale = 1.2f;
            var scol = sparks.colorOverLifetime; scol.enabled = true;
            var sg = new Gradient(); sg.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.9f, 0.6f), 0), new GradientColorKey(new Color(1f, 0.35f, 0.05f), 1) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            scol.color = sg;
            var coll = sparks.collision; coll.enabled = true; coll.type = ParticleSystemCollisionType.Planes; coll.bounce = 0.35f; coll.dampen = 0.3f;
            coll.SetPlane(0, MakePlane());

            flames = MakeSystem("Exhaust Flames", flameMaterial, 600, ParticleSystemRenderMode.Billboard);
            var fsz = flames.sizeOverLifetime; fsz.enabled = true; fsz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1f), new Keyframe(1, 0.2f)));
            var fcol = flames.colorOverLifetime; fcol.enabled = true;
            var fg = new Gradient(); fg.SetKeys(new[] { new GradientColorKey(new Color(0.5f, 0.7f, 1f), 0), new GradientColorKey(new Color(1f, 0.5f, 0.15f), 0.5f), new GradientColorKey(new Color(1f, 0.2f, 0.05f), 1) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
            fcol.color = fg;

            // skid marks
            int nv = skidQuads * 4;
            sv = new Vector3[nv]; sn = new Vector3[nv]; su = new Vector2[nv]; sc = new Color32[nv];
            var tri = new int[skidQuads * 6];
            for (int q = 0; q < skidQuads; q++)
            {
                int b = q * 4, t = q * 6;
                tri[t] = b; tri[t + 1] = b + 1; tri[t + 2] = b + 2; tri[t + 3] = b; tri[t + 4] = b + 2; tri[t + 5] = b + 3;
                for (int k = 0; k < 4; k++) sn[b + k] = Vector3.up;
            }
            skid = new Mesh { name = "Skid Marks", indexFormat = IndexFormat.UInt32 };
            skid.MarkDynamic();
            skid.vertices = sv; skid.normals = sn; skid.uv = su; skid.colors32 = sc; skid.triangles = tri;
            skid.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
            var go = new GameObject("Skid Marks");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = skid;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = skidMaterial;
            mr.shadowCastingMode = ShadowCastingMode.Off;
        }

        Transform MakePlane()
        {
            var t = new GameObject("Spark Floor").transform;
            t.SetParent(transform, false);
            return t;
        }

        ParticleSystem MakeSystem(string name, Material mat, int max, ParticleSystemRenderMode mode)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;
            main.playOnAwake = false;
            main.startLifetime = 1f;
            var em = ps.emission; em.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.renderMode = mode;
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.sortMode = ParticleSystemSortMode.None;
            ps.Play();
            return ps;
        }

        void Hook(VehicleController v)
        {
            if (!hooked.Add(v)) return;
            if (v.Damage) v.Damage.Impact += (s, p) => { if (this && v) Sparks(p, v.GetComponent<Rigidbody>().linearVelocity, Mathf.Clamp(Mathf.RoundToInt(s * 2.5f), 4, 60)); };
            v.Backfire += () => { if (this && v) Pop(v); };
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (!cam) return;
            var s = GraphicsOptions.Settings;
            detail = s == null ? 1f : s.preset == GraphicsPreset.Mobile ? 0.4f : s.cityLife <= 0 ? 0.5f : 1f;
            var cp = cam.transform.position;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            var floor = sparks.collision.GetPlane(0);
            foreach (var v in VehicleController.All)
            {
                if (!v || !v.isActiveAndEnabled) continue;
                if ((v.transform.position - cp).sqrMagnitude > range * range) { if (tracks.TryGetValue(v, out var tr0)) foreach (var t in tr0) t.active = false; continue; }
                Hook(v);
                if (!tracks.TryGetValue(v, out var tr)) { tr = new[] { new Track(), new Track(), new Track(), new Track() }; tracks[v] = tr; }
                var rb = v.GetComponent<Rigidbody>();
                Vector3 vel = rb ? rb.linearVelocity : Vector3.zero;
                if (floor && v.isPlayer) floor.position = new Vector3(cp.x, v.transform.position.y - 0.3f, cp.z);
                for (int i = 0; i < v.wheels.Length && i < 4; i++)
                {
                    var w = v.wheels[i];
                    float slip = w.front ? v.FrontSlide * 0.7f : Mathf.Max(v.RearSlide, v.WheelSpin);
                    if (v.Drifting && !w.front) slip = Mathf.Max(slip, 0.6f);
                    bool on = w.grounded && slip > 0.3f && v.SpeedMs > 2.5f || (w.grounded && !w.front && v.WheelSpin > 0.5f);
                    // wet roads: spray behind every tyre, growing with speed; loose ground: dust
                    float wetK = World.Weather.Wet; bool loose = v.SurfaceGrip < 1f; if (w.grounded && v.SpeedMs > 7f && (wetK > 0.25f || loose))
                    {
                        float sr0 = (loose ? 16f : 26f) * Mathf.Clamp01((v.SpeedMs - 6f) / 24f) * detail * dt * (loose ? 1f : wetK); int sn = Mathf.FloorToInt(sr0) + (Random.value < sr0 % 1f ? 1 : 0); var look = World.DayNight.Instance ? World.DayNight.Instance.Current : default; float lum = Mathf.Lerp(0.85f, 0.22f, look.nightK); bool dusty = loose && wetK < 0.3f;
                        for (int e = 0; e < sn; e++) smoke.Emit(new ParticleSystem.EmitParams { position = w.contact + Random.insideUnitSphere * 0.12f + Vector3.up * 0.12f, velocity = vel * (dusty ? 0.3f : 0.55f) + Random.insideUnitSphere * 0.9f + Vector3.up * (dusty ? 0.7f : 1.5f), startSize = dusty ? Random.Range(1f, 2.1f) : Random.Range(0.55f, 1.1f), startLifetime = dusty ? Random.Range(1.2f, 2.6f) : Random.Range(0.35f, 0.75f), startColor = dusty ? new Color(0.62f * lum, 0.52f * lum, 0.4f * lum, 0.34f) : new Color(0.8f * lum, 0.84f * lum, 0.88f * lum, 0.2f), rotation = Random.Range(0f, 360f) }, 1);
                    }
                    if (on && loose) on = false; if (on && wetK > 0.5f && slip < 0.75f) on = false; // water and earth take no rubber
                    if (on)
                    {
                        float k = Mathf.Clamp01((slip - 0.3f) / 0.5f);
                        // smoke: more with speed and slip
                        float rate = (8f + 40f * k) * detail * dt;
                        int n = Mathf.FloorToInt(rate) + (Random.value < rate % 1f ? 1 : 0);
                        for (int e = 0; e < n; e++)
                        {
                            var ep = new ParticleSystem.EmitParams
                            {
                                position = w.contact + Random.insideUnitSphere * 0.15f + Vector3.up * 0.2f,
                                velocity = vel * 0.25f + Random.insideUnitSphere * 0.8f + Vector3.up * 0.6f,
                                startSize = Random.Range(0.9f, 1.5f),
                                startLifetime = Random.Range(1.6f, 3f),
                                startColor = new Color(0.86f, 0.86f, 0.88f, 0.35f + 0.4f * k),
                                rotation = Random.Range(0f, 360f),
                            };
                            smoke.Emit(ep, 1);
                        }
                        Skid(tr[i], v, w, (byte)(90 + 140 * k));
                    }
                    else tr[i].active = false;
                }
                // scraping a wall
                var dmg = v.Damage;
                if (dmg && Time.time - dmg.ScrapeTime < 0.08f && v.SpeedMs > 5f)
                    Sparks(dmg.ScrapePoint, vel, Mathf.CeilToInt(60f * detail * dt * Mathf.Min(3f, v.SpeedMs / 12f)));
                // nitro flames
                if (v.NitroActive)
                {
                    var lights = v.GetComponent<CarLights>();
                    if (lights && lights.exhausts != null)
                        foreach (var ex in lights.exhausts)
                        {
                            if (!ex) continue;
                            for (int e = 0; e < 2; e++)
                                flames.Emit(new ParticleSystem.EmitParams
                                {
                                    position = ex.position, velocity = vel - v.transform.forward * Random.Range(3f, 6f) + Random.insideUnitSphere * 0.4f,
                                    startSize = Random.Range(0.25f, 0.45f), startLifetime = Random.Range(0.08f, 0.16f), startColor = Color.white,
                                }, 1);
                        }
                }
            }
            if (skidDirty)
            {
                skidDirty = false;
                skid.vertices = sv; skid.uv = su; skid.colors32 = sc;
            }
        }

        void Skid(Track t, VehicleController v, VehicleController.Wheel w, byte alpha)
        {
            var side = Vector3.Cross(Vector3.up, Vector3.ProjectOnPlane(v.GetComponent<Rigidbody>().linearVelocity, Vector3.up).normalized);
            if (side.sqrMagnitude < 0.01f) side = v.transform.right;
            float half = 0.12f;
            var c = w.contact + w.normal * 0.025f;
            var l = c - side * half; var r = c + side * half;
            if (!t.active) { t.active = true; t.l = l; t.r = r; t.alpha = alpha; t.dist = 0f; return; }
            float d = Vector3.Distance((t.l + t.r) * 0.5f, c);
            if (d < 0.35f) return;
            if (d > 3f) { t.l = l; t.r = r; return; }
            int b = skidHead * 4;
            sv[b] = t.l; sv[b + 1] = l; sv[b + 2] = r; sv[b + 3] = t.r;
            su[b] = new Vector2(0, t.dist); su[b + 1] = new Vector2(0, t.dist + d); su[b + 2] = new Vector2(1, t.dist + d); su[b + 3] = new Vector2(1, t.dist);
            var c0 = new Color32(255, 255, 255, t.alpha); var c1 = new Color32(255, 255, 255, alpha);
            sc[b] = c0; sc[b + 3] = c0; sc[b + 1] = c1; sc[b + 2] = c1;
            skidHead = (skidHead + 1) % skidQuads;
            t.l = l; t.r = r; t.alpha = alpha; t.dist += d;
            skidDirty = true;
        }

        public void Sparks(Vector3 p, Vector3 vel, int n)
        {
            n = Mathf.CeilToInt(n * detail);
            for (int i = 0; i < n; i++)
                sparks.Emit(new ParticleSystem.EmitParams
                {
                    position = p, velocity = vel * 0.6f + Random.insideUnitSphere * 6f + Vector3.up * 2f,
                    startSize = Random.Range(0.03f, 0.06f), startLifetime = Random.Range(0.3f, 0.8f), startColor = Color.white,
                }, 1);
        }

        void Pop(VehicleController v)
        {
            var lights = v.GetComponent<CarLights>();
            if (!lights || lights.exhausts == null) return;
            var vel = v.GetComponent<Rigidbody>().linearVelocity;
            foreach (var ex in lights.exhausts)
            {
                if (!ex) continue;
                for (int e = 0; e < 6; e++)
                    flames.Emit(new ParticleSystem.EmitParams
                    {
                        position = ex.position, velocity = vel - v.transform.forward * Random.Range(1f, 4f) + Random.insideUnitSphere,
                        startSize = Random.Range(0.3f, 0.55f), startLifetime = Random.Range(0.06f, 0.12f), startColor = new Color(1f, 0.7f, 0.4f),
                    }, 1);
            }
            CarAudio.PlayOneShot(CarAudio.Sfx.Backfire, lights.exhausts.Length > 0 && lights.exhausts[0] ? lights.exhausts[0].position : v.transform.position, v.isPlayer ? 0.8f : 0.5f);
        }
    }
}
