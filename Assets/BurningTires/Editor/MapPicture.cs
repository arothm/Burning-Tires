using BurningTires.UI;
using BurningTires.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BurningTires.EditorTools
{
    // The map's pictures (land, blocks and water; the roads are drawn as lines), one for the day and
    // one for the night. Always made from the current plan, also with -bt-keeptex: a picture kept from
    // an older plan showed the old city under the new roads.
    public static class MapPicture
    {
        public static Texture2D Make(bool night)
        {
            var px = System.Array.ConvertAll(Minimap.Pixels(CityLayout.Get(), night ? MapStyle.Dark : MapStyle.Day), c => (Color)c);
            var t = TextureGen.WriteRect(night ? "MinimapNight" : "Minimap", px, Minimap.Size, Minimap.Size, true, true, true);
            // full size whatever the texture-quality option
            var imp = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)); imp.ignoreMipmapLimit = true; imp.mipmapEnabled = false; imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(imp.assetPath);
        }

        // brings the map, the water and the renderers up to date without generating the world again
        public static void Refresh()
        {
            RenderSetup.Apply(); GenAssets.Water("River", false); GenAssets.Water("Sea", true);
            var scene = EditorSceneManager.OpenScene(SceneBuilder.ScenePath); var hud = Object.FindAnyObjectByType<Hud>(FindObjectsInactive.Include); hud.minimap = Make(false); hud.minimapNight = Make(true); EditorUtility.SetDirty(hud);
            EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); Debug.Log("[BurningTires] map, water and renderers refreshed");
        }
    }
}
