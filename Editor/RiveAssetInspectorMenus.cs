using UnityEngine;
using UnityEditor;

namespace Bantarus.RiveAssetInspector
{
    /// <summary>
    /// Context menus and batch CLI entry points for the Rive Asset Inspector.
    /// </summary>
    public static class RiveAssetInspectorMenus
    {
        // ===== Context Menu: Open in Asset Inspector =====

        [MenuItem("Assets/Rive/Open in Asset Inspector", false, 99)]
        private static void OpenSelectedInInspector()
        {
            var asset = Selection.activeObject as Rive.Asset;
            if (asset == null) return;

            var window = EditorWindow.GetWindow<RiveAssetInspectorWindow>("Rive Asset Inspector");
            window.InspectAsset(asset);
        }

        [MenuItem("Assets/Rive/Open in Asset Inspector", true)]
        private static bool OpenSelectedInInspectorValidate()
        {
            return Selection.activeObject is Rive.Asset;
        }

        // ===== Context Menu: Dump Structure to JSON =====

        [MenuItem("Assets/Rive/Dump Structure to JSON", false, 100)]
        private static void DumpSelectedAsset()
        {
            var selected = Selection.activeObject as Rive.Asset;
            if (selected == null)
            {
                Debug.LogWarning("[RiveAssetInspector] Select a .riv asset first.");
                return;
            }

            var file = Rive.File.Load(selected);
            if (file == null) return;

            string assetPath = AssetDatabase.GetAssetPath(selected);
            string jsonPath = System.IO.Path.ChangeExtension(assetPath, ".structure.json");
            string json = RiveStructureSerializer.SerializeToJson(file);
            System.IO.File.WriteAllText(jsonPath, json);
            AssetDatabase.Refresh();
            Debug.Log($"[RiveAssetInspector] Dumped to {jsonPath}");
        }

        [MenuItem("Assets/Rive/Dump Structure to JSON", true)]
        private static bool DumpSelectedAssetValidate()
        {
            return Selection.activeObject is Rive.Asset;
        }

        // ===== Batch CLI Entry Point =====

        /// <summary>
        /// Batch-mode entry point. Call from CLI:
        ///   Unity -batchmode -executeMethod Bantarus.RiveAssetInspector.RiveAssetInspectorMenus.DumpAsset -assetPath Assets/path/to/file.riv
        /// Output: writes a .structure.json next to the .riv file.
        /// </summary>
        public static void DumpAsset()
        {
            string assetPath = null;
            var args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-assetPath") { assetPath = args[i + 1]; break; }
            }

            if (string.IsNullOrEmpty(assetPath))
            {
                Debug.LogError("[RiveAssetInspector] Usage: -executeMethod Bantarus.RiveAssetInspector.RiveAssetInspectorMenus.DumpAsset -assetPath Assets/path/to.riv");
                return;
            }

            var asset = AssetDatabase.LoadAssetAtPath<Rive.Asset>(assetPath);
            if (asset == null)
            {
                Debug.LogError($"[RiveAssetInspector] Could not load Rive asset at: {assetPath}");
                return;
            }

            var file = Rive.File.Load(asset);
            if (file == null)
            {
                Debug.LogError($"[RiveAssetInspector] Could not load Rive file from asset: {assetPath}");
                return;
            }

            string jsonPath = System.IO.Path.ChangeExtension(assetPath, ".structure.json");
            string json = RiveStructureSerializer.SerializeToJson(file);
            System.IO.File.WriteAllText(jsonPath, json);
            Debug.Log($"[RiveAssetInspector] Dumped structure to {jsonPath}");
        }
    }
}
