using UnityEngine;

namespace BurningTires.World
{
    // One traffic car in the scene. Traffic moves it along its lane as a kinematic body; when the
    // player (or police) hits it hard, it turns into a dynamic rigidbody and tumbles away, then
    // Traffic picks it back up once it has settled. Lamps and paint go through property blocks.
    [RequireComponent(typeof(Rigidbody))]
    public class TrafficCar : MonoBehaviour
    {
        public Renderer[] bodies;
        public int paintIndex, headIndex, tailIndex, indicatorIndex;
        public Transform[] spins, pivots; // FL FR RL RR
        public Color[] paints; // the colours this model comes in
        public float wheelRadius = 0.33f, length = 4.4f, width = 1.8f;

        public Rigidbody Body { get; private set; }
        public bool Loose { get; private set; }     // knocked: physics drives it
        public float LooseTime { get; private set; }
        public System.Action<TrafficCar, Collision> Hit;

        static readonly int BaseColor = Shader.PropertyToID("_BaseColor"), Emission = Shader.PropertyToID("_EmissionColor");
        static readonly Color HeadColor = new Color(1f, 0.93f, 0.82f), TailColor = new Color(1f, 0.04f, 0.02f), IndColor = new Color(1f, 0.45f, 0.04f);
        MaterialPropertyBlock mpb;
        float wheelRot, head = -1, tail = -1, ind = -1;
        Color paint = Color.clear;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            mpb = new MaterialPropertyBlock();
            Body.isKinematic = true;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        public void SetPaint(Color c)
        {
            if (c == paint) return;
            paint = c;
            foreach (var r in bodies)
            {
                if (!r) continue;
                r.GetPropertyBlock(mpb, paintIndex);
                mpb.SetColor(BaseColor, c);
                r.SetPropertyBlock(mpb, paintIndex);
            }
        }

        void SetLamp(int index, Color c, float k, ref float last)
        {
            if (Mathf.Approximately(k, last)) return;
            last = k;
            foreach (var r in bodies)
            {
                if (!r || index >= r.sharedMaterials.Length) continue;
                r.GetPropertyBlock(mpb, index);
                mpb.SetColor(Emission, c * k);
                r.SetPropertyBlock(mpb, index);
            }
        }

        public void SetLights(bool night, bool braking, int indicator)
        {
            SetLamp(headIndex, HeadColor, night ? 4f : 0.1f, ref head);
            SetLamp(tailIndex, TailColor, (night ? 1.4f : 0f) + (braking ? 5f : 0f), ref tail);
            bool blink = indicator != 0 && Mathf.Repeat(Time.time, 0.8f) < 0.4f;
            SetLamp(indicatorIndex, IndColor, blink ? 5f : 0f, ref ind);
        }

        // kinematic drive: pose, wheel spin and steer
        public void Drive(Vector3 pos, Quaternion rot, float speed, float steerDeg, float dt)
        {
            Body.MovePosition(pos);
            Body.MoveRotation(rot);
            wheelRot += speed * dt / wheelRadius * Mathf.Rad2Deg;
            for (int i = 0; i < spins.Length; i++)
            {
                if (spins[i]) spins[i].localRotation = Quaternion.Euler(wheelRot, 0, 0);
                if (i < 2 && pivots[i]) pivots[i].localRotation = Quaternion.Euler(0, steerDeg, 0);
            }
        }

        public void Teleport(Vector3 pos, Quaternion rot)
        {
            Body.isKinematic = true;
            Loose = false;
            transform.SetPositionAndRotation(pos, rot);
            Body.position = pos; Body.rotation = rot;
        }

        public void Knock(Vector3 velocity)
        {
            if (!Loose)
            {
                Loose = true;
                LooseTime = 0f;
                Body.isKinematic = false;
                Body.linearVelocity = velocity;
            }
        }

        public void Settle() { Loose = false; Body.isKinematic = true; }

        void FixedUpdate() { if (Loose) LooseTime += Time.fixedDeltaTime; }

        void OnCollisionEnter(Collision c) => Hit?.Invoke(this, c);
    }
}
