using System;
using System.Collections.Generic;
using UnityEngine;

namespace BurningTires.Vehicles
{
    // Damage, ported from archive/threejs/src/vehicles/Damage.js:
    //  - dents: body vertices near the hit are pushed into the car (each body LOD has its own copy
    //    of the mesh once it is first dented)
    //  - wear: paint loses gloss and clear coat and darkens as health drops
    //  - lamps: a hard front hit breaks the headlamps, a rear hit the tail lamps
    //  - health 0 (or one very hard hit) wrecks the car; health also costs engine power
    [RequireComponent(typeof(VehicleController))]
    public class CarDamage : MonoBehaviour
    {
        public const float FatalSpeed = 38f; // m/s straight into something: wrecked outright

        public MeshFilter[] bodies;
        public int paintIndex = 0;
        [Tooltip("1 for the player, less for AI and traffic (they take less damage).")]
        public float damageScale = 1f;
        public bool invulnerable;

        public float Health { get; private set; } = 1f;
        public static bool LogHits; // test runs write down what the car runs into
        public bool Wrecked { get; private set; }
        public bool HeadBroken { get; private set; }
        public bool TailBroken { get; private set; }

        public event Action<float, Vector3> Impact;   // strength (m/s), world point
        public event Action Wrecks;
        public Vector3 ScrapePoint { get; private set; }
        public float ScrapeTime { get; private set; } = -1f;

        [Serializable] public struct Dent { public Vector3 c; public float amount, radius; }
        readonly List<Dent> dents = new List<Dent>();
        public IReadOnlyList<Dent> Dents => dents;

        VehicleController vc;
        Rigidbody rb;
        Mesh[] originals;
        Vector3[][] verts;
        Mesh[] working;
        MaterialPropertyBlock mpb;
        Color paint0;
        float smooth0 = 1f, coat0 = 1f;
        float halfLength;
        float lastHit;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor"), SmoothId = Shader.PropertyToID("_Smoothness"),
                            CoatId = Shader.PropertyToID("_ClearCoatMask"), CoatSmoothId = Shader.PropertyToID("_ClearCoatSmoothness");

        public static float ImpactDamage(float speed) => speed < 3f ? 0f : Mathf.Pow(speed - 3f, 1.35f) * 0.006f;

        void Awake()
        {
            vc = GetComponent<VehicleController>();
            rb = GetComponent<Rigidbody>();
            mpb = new MaterialPropertyBlock();
            halfLength = vc.spec ? vc.spec.body.length * 0.5f : 2.2f;
            originals = new Mesh[bodies.Length];
            verts = new Vector3[bodies.Length][];
            working = new Mesh[bodies.Length];
            for (int i = 0; i < bodies.Length; i++) originals[i] = bodies[i] ? bodies[i].sharedMesh : null;
            var r = bodies.Length > 0 && bodies[0] ? bodies[0].GetComponent<Renderer>() : null;
            if (r && r.sharedMaterials.Length > paintIndex)
            {
                var m = r.sharedMaterials[paintIndex];
                paint0 = m.HasProperty(BaseColorId) ? m.GetColor(BaseColorId) : Color.white;
                smooth0 = m.HasProperty(SmoothId) ? m.GetFloat(SmoothId) : 1f;
                coat0 = m.HasProperty(CoatId) ? m.GetFloat(CoatId) : 1f;
            }
        }

        // the base colour changes when the player repaints the car
        public void SetPaint(Color c) { paint0 = c; Apply(); }

        public void SetHealth(float h)
        {
            Health = Mathf.Clamp01(h);
            Apply();
        }

        void Apply()
        {
            float w = 1f - Health;
            foreach (var f in bodies)
            {
                if (!f) continue;
                var r = f.GetComponent<Renderer>();
                r.GetPropertyBlock(mpb, paintIndex);
                mpb.SetColor(BaseColorId, paint0 * (1f - w * 0.35f));
                mpb.SetFloat(SmoothId, smooth0 * (1f - w * 0.55f));
                mpb.SetFloat(CoatId, coat0 * (1f - w * 0.85f));
                r.SetPropertyBlock(mpb, paintIndex);
            }
        }

        public void TakeDamage(float strength, Vector3 point)
        {
            if (Wrecked || invulnerable) return;
            float loss = ImpactDamage(strength) * damageScale;
            if (loss <= 0f) return;
            Health = Mathf.Max(0f, Health - loss);
            if (strength > 4f) HitWorld(point, strength);
            Apply();
            if (Health <= 0f || (strength > FatalSpeed && damageScale >= 1f)) Wreck();
        }

        public void Wreck()
        {
            if (Wrecked) return;
            Wrecked = true;
            Health = 0f;
            Apply();
            Wrecks?.Invoke();
        }

        // scraping along a wall: a slow loss
        public void Scrape(float speed, float dt)
        {
            if (Wrecked || invulnerable || speed < 8f) return;
            Health = Mathf.Max(0.02f, Health - dt * 0.004f * damageScale);
            Apply();
        }

        void OnCollisionEnter(Collision c) => Collide(c, true);
        void OnCollisionStay(Collision c) => Collide(c, false);

        void Collide(Collision c, bool enter)
        {
            if (c.contactCount == 0) return;
            var cp = c.GetContact(0);
            float vn = Mathf.Abs(Vector3.Dot(c.relativeVelocity, cp.normal));
            // ground contact under the wheels is not damage
            if (Vector3.Dot(cp.normal, transform.up) > 0.75f) return;
            if (enter && vn > 1.5f && Time.time - lastHit > 0.15f)
            {
                lastHit = Time.time;
                if (vn > 6f && LogHits && TryGetComponent<VehicleController>(out var me) && me.isPlayer) Debug.Log($"[BurningTires] hit {c.collider.name} ({(c.collider.transform.root ? c.collider.transform.root.name : "")}) at {cp.point:F1} normal {cp.normal:F1} {vn * 3.6f:F0} km/h");
                Impact?.Invoke(vn, cp.point);
                TakeDamage(vn, cp.point);
            }
            else if (!enter)
            {
                float sp = rb ? rb.linearVelocity.magnitude : 0f;
                if (sp > 4f) { ScrapePoint = cp.point; ScrapeTime = Time.time; }
                Scrape(sp, Time.fixedDeltaTime);
            }
        }

        public void HitWorld(Vector3 point, float strength)
        {
            var local = transform.InverseTransformPoint(point);
            local.y = Mathf.Clamp(local.y, 0.25f, 1f);
            AddDent(local, strength);
        }

        void AddDent(Vector3 local, float strength)
        {
            var d = new Dent
            {
                c = local,
                amount = Mathf.Clamp(strength * 0.0065f, 0.01f, 0.16f),
                radius = Mathf.Clamp(0.45f + strength * 0.025f, 0.45f, 1.25f),
            };
            dents.Add(d);
            if (dents.Count > 24) dents.RemoveAt(0);
            ApplyDent(d);
            if (strength > 9f && local.z > halfLength * 0.64f) HeadBroken = true;
            if (strength > 9f && local.z < -halfLength * 0.64f) TailBroken = true;
        }

        // The body meshes are in car space; doors and lids are in car space less their hinge point.
        void ApplyDent(Dent dent)
        {
            for (int m = 0; m < bodies.Length; m++) if (bodies[m]) { var d = dent; d.c -= transform.InverseTransformPoint(bodies[m].transform.position); ApplyDent(d, dent.c, m); }
        }

        void ApplyDent(Dent d, Vector3 car, int m)
        {
            float ix = -car.x, iz = -car.z * 0.35f, il = Mathf.Sqrt(ix * ix + iz * iz);
            if (il < 1e-4f) il = 1f;
            ix /= il; iz /= il;
            var pn = new Vector3(ix, 0, iz).normalized;
            var push = new Vector3(ix, -0.25f, iz);
            var t1 = Vector3.Cross(pn, Vector3.up).normalized;
            var t2 = Vector3.Cross(pn, t1);
            float r2 = d.radius * d.radius;
            {
                var f = bodies[m];
                if (!f || !originals[m] || !originals[m].isReadable) return;
                var b = originals[m].bounds;
                if (b.SqrDistance(d.c) > r2) return;
                if (verts[m] == null) verts[m] = originals[m].vertices;
                var a = verts[m];
                bool changed = false;
                for (int i = 0; i < a.Length; i++)
                {
                    var dv = a[i] - d.c;
                    float along = Vector3.Dot(dv, pn);
                    float u = Vector3.Dot(dv, t1), v = Vector3.Dot(dv, t2);
                    float q = u * u + v * v * 1.5f;
                    if (q > r2 || along < -0.25f) continue;
                    float depth = along > 0f ? Mathf.Exp(-(along / 0.45f) * (along / 0.45f)) : 1f;
                    if (depth < 0.02f) continue;
                    float k = 1f - Mathf.Sqrt(q) / d.radius;
                    float fall = k * k * d.amount * depth;
                    float jitter = 0.75f + 0.5f * Mathf.Sin(u * 37f + v * 23f);
                    a[i] += push * (fall * jitter);
                    changed = true;
                }
                if (!changed) return;
                if (!working[m])
                {
                    working[m] = Instantiate(originals[m]);
                    working[m].name = originals[m].name + " (dented)";
                    working[m].MarkDynamic();
                    f.sharedMesh = working[m];
                }
                working[m].vertices = a;
                working[m].RecalculateNormals();
                working[m].RecalculateBounds();
            }
        }

        public void Repair()
        {
            for (int m = 0; m < bodies.Length; m++)
            {
                if (working[m]) { Destroy(working[m]); working[m] = null; }
                verts[m] = null;
                if (bodies[m]) bodies[m].sharedMesh = originals[m];
            }
            dents.Clear();
            HeadBroken = TailBroken = false;
            Wrecked = false;
            SetHealth(1f);
        }

        // saves keep the dents: x, y, z, amount, radius
        public float[] Serialize()
        {
            var l = new float[dents.Count * 5];
            for (int i = 0; i < dents.Count; i++)
            {
                var d = dents[i];
                l[i * 5] = d.c.x; l[i * 5 + 1] = d.c.y; l[i * 5 + 2] = d.c.z; l[i * 5 + 3] = d.amount; l[i * 5 + 4] = d.radius;
            }
            return l;
        }

        public void Restore(float[] list, float health)
        {
            if (list != null)
                for (int i = 0; i + 4 < list.Length; i += 5)
                {
                    var d = new Dent { c = new Vector3(list[i], list[i + 1], list[i + 2]), amount = list[i + 3], radius = list[i + 4] };
                    dents.Add(d);
                    ApplyDent(d);
                    if (d.amount > 0.06f && d.c.z > halfLength * 0.64f) HeadBroken = true;
                    if (d.amount > 0.06f && d.c.z < -halfLength * 0.64f) TailBroken = true;
                }
            SetHealth(health);
        }

        void OnDestroy()
        {
            if (working == null) return;
            foreach (var w in working) if (w) Destroy(w);
        }
    }
}
