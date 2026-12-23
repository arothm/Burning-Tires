using UnityEngine;

namespace BurningTires.World
{
    // On the root of a tile's scene: the meshes only this tile uses, freed when it is dropped.
    public class TileInfo : MonoBehaviour { public Mesh[] own; }
}
