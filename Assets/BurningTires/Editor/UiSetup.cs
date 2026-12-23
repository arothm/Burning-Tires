using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BurningTires.EditorTools
{
    // The UI Toolkit panel the HUD and menus share: scaled from a 1920x1080 layout by the
    // screen height, with Unity's default runtime theme (for the scroll views) under our own
    // style sheet (Assets/BurningTires/UI/Game.uss).
    public static class UiSetup
    {
        const string PanelPath = "Assets/BurningTires/Generated/UI/GamePanel.asset";

        public static PanelSettings Panel()
        {
            if (!AssetDatabase.IsValidFolder("Assets/BurningTires/Generated/UI")) AssetDatabase.CreateFolder("Assets/BurningTires/Generated", "UI");
            var p = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelPath);
            if (!p) { p = ScriptableObject.CreateInstance<PanelSettings>(); AssetDatabase.CreateAsset(p, PanelPath); }
            p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Assets/BurningTires/UI/GameTheme.tss");
            p.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            p.referenceResolution = new Vector2Int(1920, 1080);
            p.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            p.match = 1f;
            p.clearColor = false;
            EditorUtility.SetDirty(p);
            AssetDatabase.SaveAssets();
            return p;
        }

        // a UIDocument on the object, on the shared panel
        public static void Document(GameObject go, PanelSettings panel, int order)
        {
            var d = go.GetComponent<UIDocument>() ?? go.AddComponent<UIDocument>();
            d.panelSettings = panel;
            d.sortingOrder = order;
        }
    }
}
