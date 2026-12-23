using System.Collections.Generic;
using UnityEngine;

namespace BurningTires.World
{
    // One of the furnished rooms behind the shops (dealer hall, garage, tuning shop). The rooms
    // stand far below the city and are switched on only while the player is inside; the generator
    // (ShowroomGen) builds them around the stand at the local origin, with the camera at -z.
    public class Showroom : MonoBehaviour
    {
        public string type;             // garage, dealer, tuning
        public Transform stand;         // the car on show; turns with the car
        public Transform[] slots;       // parked cars around the room
        public ReflectionProbe probe;
        public Light[] extraLights;     // left out on phones (four lights per object there)
        public Color ambient = new Color(0.2f, 0.2f, 0.22f);
        public float exposure;          // stops on top of the scene's base exposure

        static readonly List<Showroom> all = new List<Showroom>();
        public static Showroom Active { get; private set; }

        public static Showroom Find(string type)
        {
            if (all.Count == 0) all.AddRange(FindObjectsByType<Showroom>(FindObjectsInactive.Include));
            all.RemoveAll(r => !r);
            return all.Find(r => r.type == type);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            Active = this;
            if (Application.isMobilePlatform && extraLights != null) foreach (var l in extraLights) if (l) l.enabled = false;
            probeTimer = 3;
        }

        public void Close()
        {
            if (Active == this) Active = null;
            gameObject.SetActive(false);
        }

        int probeTimer;
        void LateUpdate()
        {
            // the room's reflections, once its lights and cars are in place
            if (probeTimer > 0 && --probeTimer == 0 && probe) probe.RenderProbe();
        }
        public void RefreshReflections() => probeTimer = 2;
    }
}
