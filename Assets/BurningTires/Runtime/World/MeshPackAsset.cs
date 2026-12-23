using UnityEngine;

namespace BurningTires.World
{
    // Holds a tile's meshes in one binary file (text files of meshes are ten times larger).
    [PreferBinarySerialization] public class MeshPackAsset : ScriptableObject { }
}
