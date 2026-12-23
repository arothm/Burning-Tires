using UnityEngine;

namespace BurningTires.World
{
    // Scrolls the river's ripple maps downstream (two layers would need a custom shader; one layer
    // with a slow drift reads as flowing water).
    [RequireComponent(typeof(Renderer))]
    public class WaterFlow : MonoBehaviour
    {
        public Vector2 speed = new Vector2(0.006f, 0.0015f);
        Material mat;
        static readonly int BaseMap = Shader.PropertyToID("_BaseMap_ST"), Bump = Shader.PropertyToID("_BumpMap_ST");

        void Start() => mat = GetComponent<Renderer>().sharedMaterial;

        void Update()
        {
            if (!mat) return;
            var o = speed * Time.time;
            mat.SetTextureOffset("_BaseMap", new Vector2(o.x % 1f, o.y % 1f));
        }

        void OnDisable() { if (mat) mat.SetTextureOffset("_BaseMap", Vector2.zero); }
    }
}
