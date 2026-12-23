using UnityEngine;

namespace BurningTires.Vehicles
{
    // A second set of wheels a modelled car can be fitted with. The tuning shop lists it with the
    // rim colours; the owned car keeps its label as the name of its rims.
    public class CarWheelSet : MonoBehaviour
    {
        public string label;
        public Color color = Color.black;
        public MeshFilter[] filters = new MeshFilter[0];
        public Mesh[] stock = new Mesh[0], second = new Mesh[0];

        public void Show(bool fitted)
        {
            for (int i = 0; i < filters.Length; i++) if (filters[i]) filters[i].sharedMesh = fitted ? second[i] : stock[i];
        }
    }
}
