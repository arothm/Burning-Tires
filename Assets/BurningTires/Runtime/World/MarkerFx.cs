using UnityEngine;

namespace BurningTires.World
{
    // A location marker: the icon faces the camera and bobs; the beam fades as you approach.
    public class MarkerFx : MonoBehaviour
    {
        public Transform icon, beam;
        public Color color;
        Renderer beamR;
        MaterialPropertyBlock mpb;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        void Awake()
        {
            if (beam) beamR = beam.GetComponent<Renderer>();
            mpb = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            var cam = Camera.main;
            if (!cam) return;
            var cp = cam.transform.position;
            float d = Vector3.Distance(cp, transform.position);
            if (icon)
            {
                icon.localPosition = new Vector3(0, 4.2f + Mathf.Sin(Time.time * 2f) * 0.25f, 0);
                var to = icon.position - cp; to.y = 0;
                if (to.sqrMagnitude > 0.01f) icon.rotation = Quaternion.LookRotation(to.normalized);
                // grow with distance so it stays readable
                icon.localScale = Vector3.one * Mathf.Lerp(2.6f, 14f, Mathf.InverseLerp(40f, 600f, d));
            }
            if (beamR)
            {
                float k = Mathf.InverseLerp(15f, 70f, d);
                beamR.GetPropertyBlock(mpb);
                mpb.SetColor(BaseColor, color * (0.15f + 0.85f * k));
                beamR.SetPropertyBlock(mpb);
            }
        }
    }
}
