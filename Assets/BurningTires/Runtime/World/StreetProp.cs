using BurningTires.Vehicles;
using UnityEngine;

namespace BurningTires.World
{
    // Light street furniture a car can knock over (bins, benches, news boxes, cones): a trigger
    // until something fast touches it, then a loose body thrown along with the car. It goes back
    // to its place once the player has left.
    public class StreetProp : MonoBehaviour
    {
        public float mass = 20f;
        Rigidbody body;
        BoxCollider box;
        Vector3 homePos; Quaternion homeRot;
        float time;

        void Awake() { box = GetComponent<BoxCollider>(); homePos = transform.localPosition; homeRot = transform.localRotation; enabled = false; }

        void OnTriggerEnter(Collider other)
        {
            if (body) return;
            var rb = other.attachedRigidbody;
            if (!rb || rb.isKinematic && !rb.GetComponent<TrafficCar>()) return;
            var v = rb.GetPointVelocity(transform.position);
            float speed = v.magnitude;
            if (speed < 1.2f) return;
            body = gameObject.AddComponent<Rigidbody>();
            body.mass = mass;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            box.isTrigger = false;
            // the car already pushed through: no second collision that would jolt it
            foreach (var c in rb.GetComponentsInChildren<Collider>()) if (c.enabled) Physics.IgnoreCollision(box, c, true);
            var side = Vector3.Cross(Vector3.up, v.normalized) * Vector3.Dot(transform.position - rb.worldCenterOfMass, Vector3.Cross(Vector3.up, v.normalized));
            body.linearVelocity = v * Random.Range(0.85f, 1.15f) + side.normalized * speed * 0.18f + Vector3.up * Mathf.Min(6f, 0.8f + speed * 0.16f);
            body.angularVelocity = Random.onUnitSphere * Mathf.Min(14f, 2f + speed * 0.5f);
            CarAudio.PlayOneShot(CarAudio.Sfx.Crash, transform.position, Mathf.Clamp(speed * mass * 0.0006f, 0.06f, 0.4f));
            time = 0f; enabled = true;
        }

        void Update()
        {
            time += Time.deltaTime;
            if (time < 12f) return;
            var cam = Camera.main;
            if (cam && (cam.transform.position - transform.position).sqrMagnitude < 70f * 70f && time < 90f) return;
            Home();
        }

        void Home()
        {
            if (body) { Destroy(body); body = null; }
            if (box) box.isTrigger = true;
            transform.localPosition = homePos; transform.localRotation = homeRot;
            enabled = false;
        }

        // its cell was switched off: tidy up out of sight
        void OnDisable() { if (body && !gameObject.activeInHierarchy) Home(); }
    }
}
