using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using Rive;

namespace Bantarus.RiveAssetInspector
{
    /// <summary>
    /// Editor window to explore any .riv file's contents:
    /// artboards, state machine inputs, ViewModel properties, enums, and instances.
    /// Open via Tools > Rive > Asset Inspector.
    /// </summary>
    public class RiveAssetInspectorWindow : EditorWindow
    {
        private Rive.Asset _riveAsset;
        private Rive.File _riveFile;

        private Vector2 _scrollPos;
        private Dictionary<string, bool> _foldouts = new Dictionary<string, bool>();

        [MenuItem("Tools/Rive/Asset Inspector")]
        public static void ShowWindow()
        {
            GetWindow<RiveAssetInspectorWindow>("Rive Asset Inspector");
        }

        /// <summary>
        /// Opens the window and loads the given Rive asset for inspection.
        /// Called by context menu "Open in Asset Inspector".
        /// </summary>
        public void InspectAsset(Rive.Asset asset)
        {
            _riveAsset = asset;
            CleanupFile();
            if (_riveAsset != null)
                LoadFile();
            Repaint();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(4);
            EditorGUI.BeginChangeCheck();
            _riveAsset = (Rive.Asset)EditorGUILayout.ObjectField(
                "Rive Asset (.riv)", _riveAsset, typeof(Rive.Asset), false);
            if (EditorGUI.EndChangeCheck())
            {
                CleanupFile();
                if (_riveAsset != null)
                    LoadFile();
            }

            if (_riveFile == null)
            {
                EditorGUILayout.HelpBox("Drag a .riv asset above to inspect it.", MessageType.Info);
                return;
            }

            // Dump button
            EditorGUILayout.Space(4);
            if (GUILayout.Button("Dump to JSON", GUILayout.Height(24)))
            {
                string assetPath = AssetDatabase.GetAssetPath(_riveAsset);
                string jsonPath = System.IO.Path.ChangeExtension(assetPath, ".structure.json");
                string json = RiveStructureSerializer.SerializeToJson(_riveFile);
                System.IO.File.WriteAllText(jsonPath, json);
                AssetDatabase.Refresh();
                Debug.Log($"[RiveAssetInspector] Dumped structure to {jsonPath}");
                EditorUtility.RevealInFinder(jsonPath);
            }

            EditorGUILayout.Space(8);
            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos);

            DrawArtboards();
            EditorGUILayout.Space(4);
            DrawViewModels();
            EditorGUILayout.Space(4);
            DrawEnums();

            EditorGUILayout.EndScrollView();
        }

        private void LoadFile()
        {
            try
            {
                _riveFile = Rive.File.Load(_riveAsset);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[RiveAssetInspector] Failed to load Rive file: {e.Message}");
                _riveFile = null;
            }
        }

        private void CleanupFile()
        {
            _riveFile = null;
            _foldouts.Clear();
        }

        private void OnDestroy()
        {
            CleanupFile();
        }

        // ===== Artboards =====

        private void DrawArtboards()
        {
            uint artboardCount = _riveFile.ArtboardCount;
            if (!DrawSectionHeader($"Artboards ({artboardCount})", "section_artboards"))
                return;

            EditorGUI.indentLevel++;
            for (uint i = 0; i < artboardCount; i++)
            {
                string artboardName = _riveFile.ArtboardName(i);
                string foldKey = $"artboard_{i}";

                if (!DrawFoldout(foldKey, artboardName))
                    continue;

                EditorGUI.indentLevel++;

                Artboard artboard = null;
                try { artboard = _riveFile.Artboard(i); }
                catch { EditorGUILayout.LabelField("(failed to load artboard)"); }

                if (artboard != null)
                {
                    EditorGUILayout.LabelField("Size", $"{artboard.Width} x {artboard.Height}");

                    var defaultVM = artboard.DefaultViewModel;
                    EditorGUILayout.LabelField("Default ViewModel",
                        defaultVM != null ? defaultVM.Name : "(none)");

                    DrawStateMachines(artboard, foldKey);
                }

                EditorGUI.indentLevel--;
            }
            EditorGUI.indentLevel--;
        }

        private void DrawStateMachines(Artboard artboard, string parentKey)
        {
            uint smCount = artboard.StateMachineCount;
            if (smCount == 0)
            {
                EditorGUILayout.LabelField("State Machines", "(none)");
                return;
            }

            string smFoldKey = $"{parentKey}_sms";
            if (!DrawFoldout(smFoldKey, $"State Machines ({smCount})"))
                return;

            EditorGUI.indentLevel++;
            for (uint s = 0; s < smCount; s++)
            {
                StateMachine sm = null;
                try { sm = artboard.StateMachine(s); }
                catch { continue; }
                if (sm == null) continue;

                string smName = artboard.StateMachineName(s);
                string smKey = $"{smFoldKey}_{s}";

                uint inputCount = sm.InputCount();
                string label = string.IsNullOrEmpty(smName)
                    ? $"SM [{s}] — {inputCount} inputs"
                    : $"{smName} — {inputCount} inputs";

                if (!DrawFoldout(smKey, label))
                    continue;

                EditorGUI.indentLevel++;
                DrawInputs(sm);
                EditorGUI.indentLevel--;
            }
            EditorGUI.indentLevel--;
        }

        private void DrawInputs(StateMachine sm)
        {
            var inputs = sm.Inputs();
            if (inputs == null || inputs.Count == 0)
            {
                EditorGUILayout.LabelField("(no inputs)");
                return;
            }

            foreach (var input in inputs)
            {
                string typeName;
                string valueStr;
                if (input is SMIBool boolInput)
                {
                    typeName = "Bool";
                    valueStr = boolInput.Value.ToString();
                }
                else if (input is SMINumber numInput)
                {
                    typeName = "Number";
                    valueStr = numInput.Value.ToString("F2");
                }
                else if (input is SMITrigger)
                {
                    typeName = "Trigger";
                    valueStr = "(fire)";
                }
                else
                {
                    typeName = "Unknown";
                    valueStr = "";
                }

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(input.Name, GUILayout.Width(180));
                EditorGUILayout.LabelField(typeName, EditorStyles.miniLabel, GUILayout.Width(60));
                EditorGUILayout.LabelField(valueStr, EditorStyles.miniLabel);
                EditorGUILayout.EndHorizontal();
            }
        }

        // ===== ViewModels =====

        private void DrawViewModels()
        {
            int vmCount = _riveFile.ViewModelCount;
            if (!DrawSectionHeader($"ViewModels ({vmCount})", "section_viewmodels"))
                return;

            EditorGUI.indentLevel++;
            for (int i = 0; i < vmCount; i++)
            {
                ViewModel vm = _riveFile.GetViewModelAtIndex(i);
                if (vm == null) continue;

                string vmKey = $"vm_{i}";
                if (!DrawFoldout(vmKey, $"{vm.Name} ({vm.Properties.Count} properties, {vm.InstanceCount} instances)"))
                    continue;

                EditorGUI.indentLevel++;

                DrawViewModelProperties(vm, vmKey);

                if (vm.InstanceCount > 0)
                {
                    string instKey = $"{vmKey}_instances";
                    if (DrawFoldout(instKey, $"Instances ({vm.InstanceCount})"))
                    {
                        EditorGUI.indentLevel++;
                        foreach (var name in vm.InstanceNames)
                        {
                            EditorGUILayout.LabelField("  " + name);
                        }
                        EditorGUI.indentLevel--;
                    }
                }

                EditorGUI.indentLevel--;
            }
            EditorGUI.indentLevel--;
        }

        private void DrawViewModelProperties(ViewModel vm, string parentKey)
        {
            var props = vm.Properties;
            if (props.Count == 0)
            {
                EditorGUILayout.LabelField("(no properties)");
                return;
            }

            ViewModelInstance instance = null;
            try { instance = vm.CreateDefaultInstance(); } catch { }

            foreach (var prop in props)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(prop.Name, GUILayout.Width(180));
                EditorGUILayout.LabelField(prop.Type.ToString(), EditorStyles.miniLabel, GUILayout.Width(80));

                if (instance != null)
                {
                    string defaultVal = GetPropertyDefaultValue(instance, prop);
                    EditorGUILayout.LabelField(defaultVal, EditorStyles.miniLabel);
                }

                EditorGUILayout.EndHorizontal();
            }

            instance?.Dispose();
        }

        private string GetPropertyDefaultValue(ViewModelInstance vmi, ViewModelPropertyData prop)
        {
            try
            {
                switch (prop.Type)
                {
                    case ViewModelDataType.String:
                        return $"\"{vmi.GetStringProperty(prop.Name)?.Value ?? ""}\"";
                    case ViewModelDataType.Number:
                        return vmi.GetNumberProperty(prop.Name)?.Value.ToString("F2") ?? "?";
                    case ViewModelDataType.Boolean:
                        return vmi.GetBooleanProperty(prop.Name)?.Value.ToString() ?? "?";
                    case ViewModelDataType.Color:
                        var c = vmi.GetColorProperty(prop.Name)?.Value;
                        return c.HasValue ? $"({c.Value.r:F2}, {c.Value.g:F2}, {c.Value.b:F2}, {c.Value.a:F2})" : "?";
                    case ViewModelDataType.Enum:
                        return vmi.GetEnumProperty(prop.Name)?.Value ?? "?";
                    case ViewModelDataType.Trigger:
                        return "(trigger)";
                    case ViewModelDataType.List:
                        return $"List[{vmi.GetListProperty(prop.Name)?.Count ?? 0}]";
                    case ViewModelDataType.ViewModel:
                        return "(nested VM)";
                    default:
                        return prop.Type.ToString();
                }
            }
            catch
            {
                return "(error)";
            }
        }

        // ===== Enums =====

        private void DrawEnums()
        {
            var enums = _riveFile.ViewModelEnums;
            if (enums == null || enums.Count == 0) return;

            if (!DrawSectionHeader($"Enums ({enums.Count})", "section_enums"))
                return;

            EditorGUI.indentLevel++;
            for (int i = 0; i < enums.Count; i++)
            {
                var e = enums[i];
                string enumKey = $"enum_{i}";
                if (!DrawFoldout(enumKey, $"{e.Name} ({e.Values.Count} values)"))
                    continue;

                EditorGUI.indentLevel++;
                foreach (var val in e.Values)
                {
                    EditorGUILayout.LabelField("  " + val);
                }
                EditorGUI.indentLevel--;
            }
            EditorGUI.indentLevel--;
        }

        // ===== UI Helpers =====

        private bool DrawSectionHeader(string label, string key)
        {
            if (!_foldouts.ContainsKey(key)) _foldouts[key] = true;

            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);
            _foldouts[key] = EditorGUILayout.Foldout(_foldouts[key], label, true, EditorStyles.foldoutHeader);
            EditorGUILayout.EndHorizontal();

            return _foldouts[key];
        }

        private bool DrawFoldout(string key, string label)
        {
            if (!_foldouts.ContainsKey(key)) _foldouts[key] = false;
            _foldouts[key] = EditorGUILayout.Foldout(_foldouts[key], label, true);
            return _foldouts[key];
        }
    }
}
