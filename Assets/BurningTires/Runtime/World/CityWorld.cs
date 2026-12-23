using System.Collections.Generic;
using UnityEngine;

namespace BurningTires.World
{
    // The generated city in the scene: references the time of day and the game need (lamp spots
    // and materials, signs, markers), and the shared layout.
    public class CityWorld : MonoBehaviour
    {
        public static CityWorld Instance { get; private set; }

        [Tooltip("Lamp heads in world space; w = yaw in degrees.")]
        public Vector4[] lampSpots;
        public Material lampGlow, lampPool;
        public Material[] facades;
        public Material[] signs;
        public Material water;
        public Material asphalt;
        public Transform markers;
        public Transform raceProps;

        public CityLayout Layout => CityLayout.Get();

        readonly Dictionary<string, Transform> markerById = new Dictionary<string, Transform>();

        void Awake()
        {
            Instance = this;
            if (markers) foreach (Transform t in markers) markerById[t.name] = t;
        }

        public Transform Marker(string id) => markerById.TryGetValue(id, out var t) ? t : null;

        public void SetMarkersVisible(bool v) { if (markers) markers.gameObject.SetActive(v); }
    }
}
