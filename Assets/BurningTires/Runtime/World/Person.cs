using UnityEngine;

namespace BurningTires.World
{
    // One pedestrian's body: procedural clips on the rigid skeleton (walk, run, idle, phone, a
    // startled stop, a leap back and a dive with getting up again), blended over 0.3 s; the gait
    // follows the ground speed so feet stay planted.
    public class Person : MonoBehaviour
    {
        public Transform[] bones; // Hips Spine Head ArmR ForearmR ArmL ForearmL ThighR ShinR FootR ThighL ShinL FootL
        public SkinnedMeshRenderer[] bodies; // one per level of detail
        public bool woman, jeans;

        public enum Clip { Walk, Idle, Phone, Run, Jump, Dive, Startle }
        public const float StrideWalk = 1.42f, StrideRun = 2.5f, JumpTime = 0.9f, DiveTime = 2.5f;

        Clip prev = Clip.Walk, cur = Clip.Walk;
        float phPrev, phCur, w = 1f;
        public Vector3 hipsBase;
        readonly Quaternion[] a = new Quaternion[13], b = new Quaternion[13];

        void Awake() { phCur = Random.value; }

        // one material per walker holds all the colours, so each body stays a single draw call
        Material mat;
        static Color C(string[] l) { ColorUtility.TryParseHtmlString(l[Random.Range(0, l.Length)], out var c); return c; }
        static readonly string[] Skins = { "#f0c9a8", "#e3b18a", "#d79c72", "#c08457", "#9a6238", "#74452a", "#50301f", "#eebf9c" };
        static readonly string[] Hairs = { "#17110d", "#241812", "#3a271b", "#59402b", "#80603d", "#a88552", "#777472", "#6b3320", "#120f0e" };
        static readonly string[] Tops = { "#23272e", "#e6e4de", "#5a6470", "#37474f", "#6d2f2f", "#2f4a3c", "#8a8f94", "#27364d", "#b9a98c", "#7a4b2a", "#b4bcc2", "#a33d2c", "#4d5d3c", "#c9a24a", "#15171a" };
        static readonly string[] Soft = { "#e9dfd3", "#c98f8a", "#7f9aa8", "#2c2f38", "#b5533f", "#8d7aa0", "#e3c25f", "#47685c", "#f0eee9", "#6e2d3e" };
        static readonly string[] Denims = { "#2a3a55", "#1d2638", "#46597a", "#5f7391", "#16181d" };
        static readonly string[] Trousers = { "#2d2f33", "#8b7a5e", "#4a4c42", "#5b4a3a", "#1c1e22", "#a39a88", "#39404b" };
        static readonly string[] Shoes = { "#1a1715", "#3b2618", "#e8e6e1", "#2b2e33", "#6b4a30", "#7a1f1f", "#454a50" };
        static readonly string[] Accents = { "#e9e8e4", "#1b1d20", "#d8d4c8", "#31373f", "#6b5a45", "#22304a" };
        static readonly string[] Irises = { "#4a2c17", "#2f1c10", "#5c4a26", "#4b6a7d", "#55704f" };

        public void Dress()
        {
            if (!mat) mat = new Material(bodies[0].sharedMaterial); foreach (var b in bodies) b.sharedMaterial = mat; int skin = Random.Range(0, Skins.Length); ColorUtility.TryParseHtmlString(Skins[skin], out var sk);
            mat.SetColor("_Skin", sk * Random.Range(0.92f, 1.05f)); mat.SetColor("_Hair", skin >= 4 && skin < 7 ? C(new[] { Hairs[0], Hairs[1], Hairs[8] }) : C(Hairs)); mat.SetColor("_Top", C(woman && Random.value < 0.6f ? Soft : Tops)); mat.SetColor("_Second", C(Tops)); mat.SetColor("_Bottom", C(jeans ? Denims : Trousers)); mat.SetColor("_Shoe", C(Shoes)); mat.SetColor("_Accent", C(Accents)); mat.SetColor("_Iris", C(skin >= 3 && skin < 7 ? new[] { Irises[0], Irises[1] } : Irises));
            mat.SetFloat("_Beard", woman ? 0f : Random.value < 0.35f ? Random.Range(0.6f, 1f) : Random.Range(0f, 0.25f)); mat.SetFloat("_Denim", jeans ? 1f : 0f); mat.SetFloat("_Pattern", Random.value < 0.55f ? 0 : Random.Range(1, 5));
        }
        void OnDestroy() { if (mat) Destroy(mat); }

        float Rate(Clip c, float speed, float scale)
        {
            switch (c)
            {
                case Clip.Walk: return speed / (StrideWalk * scale);
                case Clip.Run: return speed / (StrideRun * scale);
                case Clip.Idle: return 1f / 5f;
                case Clip.Phone: return 1f / 6f;
                case Clip.Dive: return 1f / DiveTime;
                case Clip.Startle: return 1f / 1.6f;
                default: return 1f / JumpTime;
            }
        }

        public void Step(Clip target, float dt, float speed, float scale, bool animate)
        {
            if (target != cur)
            {
                bool Gait(Clip c) => c == Clip.Walk || c == Clip.Run;
                prev = cur; phPrev = phCur; cur = target; w = 0f;
                phCur = OneShot(target) ? 0f : Gait(target) && Gait(prev) ? phPrev : Random.value;
            }
            w = Mathf.Min(1f, w + dt / (OneShot(cur) ? 0.09f : prev == Clip.Dive ? 0.2f : 0.3f));
            phPrev += Rate(prev, Mathf.Max(speed, 0.6f), scale) * dt;
            phCur += Rate(cur, speed, scale) * dt;
            if (OneShot(cur)) phCur = Mathf.Min(phCur, 1f);
            if (OneShot(prev)) phPrev = Mathf.Min(phPrev, 1f);
            if (!animate) return;
            float hy0 = Pose(prev, phPrev, a), hy1 = Pose(cur, phCur, b);
            for (int i = 0; i < 13; i++) bones[i].localRotation = Quaternion.Slerp(a[i], b[i], w);
            bones[0].localPosition = hipsBase + Vector3.up * Mathf.Lerp(hy0, hy1, w);
        }

        static bool OneShot(Clip c) => c == Clip.Jump || c == Clip.Dive || c == Clip.Startle;

        // key poses of the dive: time (s), hip drop, then x (and z) rotations. Forward is a negative
        // x for arms and thighs and a positive x for the trunk; the body ends flat on the chest.
        struct Key { public float t, y, pitch, spine, head, armR, elbR, armL, elbL, thR, knR, thL, knL, footR, footL, spread; }
        static readonly Key[] DiveKeys =
        {
            new Key { t = 0f },
            new Key { t = 0.09f, y = -0.3f, pitch = 28, spine = 18, head = -20, armR = 35, elbR = -30, armL = 40, elbL = -30, thR = -78, knR = 95, thL = -50, knL = 80, footR = -10, footL = 20, spread = 6 },
            new Key { t = 0.24f, y = -0.2f, pitch = 66, spine = 4, head = -38, armR = -150, elbR = -18, armL = -160, elbL = -10, thR = 14, knR = 12, thL = 30, knL = 34, footR = 40, footL = 45, spread = 10 },
            new Key { t = 0.42f, y = -0.5f, pitch = 82, spine = -6, head = -44, armR = -158, elbR = -30, armL = -165, elbL = -24, thR = 8, knR = 24, thL = 16, knL = 40, footR = 50, footL = 50, spread = 12 },
            new Key { t = 0.56f, y = -0.8f, pitch = 89, spine = -4, head = -30, armR = -132, elbR = -92, armL = -140, elbL = -80, thR = 4, knR = 16, thL = 8, knL = 30, footR = 55, footL = 55, spread = 16 },
            new Key { t = 0.95f, y = -0.82f, pitch = 88, spine = 0, head = -14, armR = -110, elbR = -118, armL = -120, elbL = -112, thR = 2, knR = 6, thL = 2, knL = 10, footR = 58, footL = 58, spread = 14 },
            new Key { t = 1.4f, y = -0.6f, pitch = 66, spine = -10, head = -30, armR = -76, elbR = -16, armL = -80, elbL = -14, thR = -40, knR = 84, thL = -6, knL = 40, footR = 30, footL = 40, spread = 8 },
            new Key { t = 1.8f, y = -0.44f, pitch = 34, spine = 12, head = -18, armR = -58, elbR = -30, armL = -22, elbL = -24, thR = -112, knR = 100, thL = -26, knL = 96, footR = 0, footL = 40, spread = 6 },
            new Key { t = 2.15f, y = -0.16f, pitch = 14, spine = 12, head = -6, armR = -24, elbR = -34, armL = -8, elbL = -16, thR = -52, knR = 60, thL = -18, knL = 34, footR = -4, footL = 6, spread = 4 },
            new Key { t = 2.5f, pitch = 0, elbR = -10, elbL = -10, spread = 3 },
        };

        static float DivePose(float ph, Quaternion[] q)
        {
            float s = ph * DiveTime;
            int i = 0; while (i < DiveKeys.Length - 2 && s > DiveKeys[i + 1].t) i++;
            var a = DiveKeys[i]; var b = DiveKeys[i + 1];
            float k = Mathf.Clamp01((s - a.t) / (b.t - a.t));
            // the launch and the fall are quick and even; getting up eases between poses
            if (i >= 4) k = k * k * (3f - 2f * k);
            float M(float x, float y) => Mathf.Lerp(x, y, k);
            float sp = M(a.spread, b.spread);
            q[0] = Quaternion.Euler(M(a.pitch, b.pitch), 0, 0);
            q[1] = Quaternion.Euler(M(a.spine, b.spine), 0, 0);
            q[2] = Quaternion.Euler(M(a.head, b.head), 0, 0);
            q[3] = Quaternion.Euler(M(a.armR, b.armR), 0, -sp); q[4] = Quaternion.Euler(M(a.elbR, b.elbR), 0, 0);
            q[5] = Quaternion.Euler(M(a.armL, b.armL), 0, sp); q[6] = Quaternion.Euler(M(a.elbL, b.elbL), 0, 0);
            q[7] = Quaternion.Euler(M(a.thR, b.thR), 0, sp * 0.5f); q[8] = Quaternion.Euler(M(a.knR, b.knR), 0, 0); q[9] = Quaternion.Euler(M(a.footR, b.footR), 0, 0);
            q[10] = Quaternion.Euler(M(a.thL, b.thL), 0, -sp * 0.5f); q[11] = Quaternion.Euler(M(a.knL, b.knL), 0, 0); q[12] = Quaternion.Euler(M(a.footL, b.footL), 0, 0);
            return M(a.y, b.y);
        }

        // fills local rotations; returns the hip height offset. Forward is +z: a leg swings forward with -x rotation.
        static float Pose(Clip c, float ph, Quaternion[] q)
        {
            float t = ph * Mathf.PI * 2f;
            float s = Mathf.Sin(t), co = Mathf.Cos(t);
            for (int i = 0; i < 13; i++) q[i] = Quaternion.identity;
            switch (c)
            {
                case Clip.Walk:
                case Clip.Run:
                {
                    bool run = c == Clip.Run;
                    float thigh = run ? 42f : 24f, knee = run ? 75f : 38f, arm = run ? 38f : 20f;
                    // right leg forward when s > 0
                    q[7] = Quaternion.Euler(-thigh * s, 0, 0);
                    q[10] = Quaternion.Euler(thigh * s, 0, 0);
                    q[8] = Quaternion.Euler(knee * Mathf.Max(0, -Mathf.Sin(t - 0.9f)) + 4f, 0, 0);
                    q[11] = Quaternion.Euler(knee * Mathf.Max(0, Mathf.Sin(t - 0.9f)) + 4f, 0, 0);
                    q[9] = Quaternion.Euler(-12f * s, 0, 0);
                    q[12] = Quaternion.Euler(12f * s, 0, 0);
                    q[3] = Quaternion.Euler(arm * s, 0, run ? -8f : -3f);
                    q[5] = Quaternion.Euler(-arm * s, 0, run ? 8f : 3f);
                    q[4] = Quaternion.Euler(run ? -85f : -18f - 8f * Mathf.Max(0, -s), 0, 0);
                    q[6] = Quaternion.Euler(run ? -85f : -18f - 8f * Mathf.Max(0, s), 0, 0);
                    q[0] = Quaternion.Euler(run ? 8f : 2f, 6f * s, 0);
                    q[1] = Quaternion.Euler(run ? 6f : 1f, -9f * s, 0);
                    q[2] = Quaternion.Euler(-3f, 3f * s, 0);
                    return (run ? 0.045f : 0.025f) * Mathf.Abs(Mathf.Cos(t)) - (run ? 0.06f : 0.02f);
                }
                case Clip.Idle:
                    q[3] = Quaternion.Euler(2f * s, 0, -4f); q[5] = Quaternion.Euler(-2f * s, 0, 4f);
                    q[4] = Quaternion.Euler(-10f, 0, 0); q[6] = Quaternion.Euler(-10f, 0, 0);
                    q[1] = Quaternion.Euler(1.5f * s, 0, 0);
                    q[2] = Quaternion.Euler(4f * co, 35f * Mathf.Sin(t * 0.5f) * Mathf.Sin(t * 0.5f) * Mathf.Sign(Mathf.Sin(t)), 0);
                    q[7] = Quaternion.Euler(0, 0, 2f); q[10] = Quaternion.Euler(0, 0, -2f);
                    return 0.005f * s;
                case Clip.Phone:
                    q[3] = Quaternion.Euler(-28f, -12f, -10f); q[4] = Quaternion.Euler(-105f, 0, 0);
                    q[5] = Quaternion.Euler(0, 0, 4f); q[6] = Quaternion.Euler(-12f, 0, 0);
                    q[2] = Quaternion.Euler(24f + 3f * s, 4f * co, 0);
                    q[1] = Quaternion.Euler(4f, 0, 0);
                    return 0f;
                case Clip.Dive: return DivePose(Mathf.Clamp01(ph), q);
                case Clip.Startle:
                {
                    // hands come up, weight goes back, then the arms sink again
                    float k = Mathf.Clamp01(ph);
                    float up = Mathf.SmoothStep(0, 1, k / 0.12f) * (1f - Mathf.SmoothStep(0, 1, (k - 0.55f) / 0.4f));
                    q[0] = Quaternion.Euler(-6f * up, 0, 0);
                    q[1] = Quaternion.Euler(-8f * up, 0, 0);
                    q[2] = Quaternion.Euler(6f * up, 0, 0);
                    q[3] = Quaternion.Euler(-46f * up, 0, -14f * up - 3f); q[5] = Quaternion.Euler(-40f * up, 0, 16f * up + 3f);
                    q[4] = Quaternion.Euler(-96f * up - 10f, 0, 0); q[6] = Quaternion.Euler(-102f * up - 10f, 0, 0);
                    q[7] = Quaternion.Euler(-16f * up, 0, 3f); q[8] = Quaternion.Euler(20f * up, 0, 0);
                    q[10] = Quaternion.Euler(12f * up, 0, -3f); q[11] = Quaternion.Euler(14f * up, 0, 0);
                    return -0.05f * up;
                }
                default: // the dodge: crouch, spring sideways (toward local +x), land
                {
                    float k = Mathf.Clamp01(ph);
                    float crouch = Mathf.Sin(Mathf.Clamp01(k / 0.25f) * Mathf.PI * 0.5f) * (1f - Mathf.Clamp01((k - 0.25f) / 0.15f));
                    float air = Mathf.Sin(Mathf.Clamp01((k - 0.25f) / 0.55f) * Mathf.PI);
                    q[7] = Quaternion.Euler(-50f * crouch - 30f * air, 0, 10f * air);
                    q[10] = Quaternion.Euler(-50f * crouch - 10f * air, 0, 20f * air);
                    q[8] = q[11] = Quaternion.Euler(90f * crouch + 40f * air, 0, 0);
                    q[1] = Quaternion.Euler(20f * crouch, 0, -15f * air);
                    q[3] = Quaternion.Euler(-60f * air, 0, -50f * air); q[5] = Quaternion.Euler(-40f * air, 0, 70f * air);
                    q[4] = q[6] = Quaternion.Euler(-40f, 0, 0);
                    q[2] = Quaternion.Euler(0, -40f * (1f - k), 0);
                    return -0.3f * crouch + 0.35f * air;
                }
            }
        }
    }
}
