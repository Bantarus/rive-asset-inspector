using System.Collections.Generic;
using Rive;

namespace Bantarus.RiveAssetInspector
{
    /// <summary>
    /// Serializes a Rive.File's structure (artboards, state machines, ViewModels, enums)
    /// to clean, formatted JSON with no external dependencies.
    /// </summary>
    public static class RiveStructureSerializer
    {
        public static string SerializeToJson(Rive.File file)
        {
            var root = new JsonObject();

            root["artboards"] = SerializeArtboards(file);
            root["viewModels"] = SerializeViewModels(file);
            root["enums"] = SerializeEnums(file);

            return root.ToFormattedString();
        }

        private static List<object> SerializeArtboards(Rive.File file)
        {
            var artboards = new List<object>();
            for (uint i = 0; i < file.ArtboardCount; i++)
            {
                var abObj = new JsonObject();
                abObj["name"] = file.ArtboardName(i);

                Artboard ab = null;
                try { ab = file.Artboard(i); } catch { }
                if (ab != null)
                {
                    abObj["width"] = ab.Width;
                    abObj["height"] = ab.Height;
                    abObj["defaultViewModel"] = ab.DefaultViewModel?.Name;

                    var sms = new List<object>();
                    uint smCount = ab.StateMachineCount;
                    for (uint s = 0; s < smCount; s++)
                    {
                        StateMachine sm;
                        try { sm = ab.StateMachine(s); if (sm == null) continue; }
                        catch { continue; }

                        var smObj = new JsonObject();
                        smObj["index"] = (int)s;

                        string smName = ab.StateMachineName(s);
                        if (!string.IsNullOrEmpty(smName))
                            smObj["name"] = smName;

                        var inputs = new List<object>();
                        foreach (var input in sm.Inputs())
                        {
                            var inp = new JsonObject();
                            inp["name"] = input.Name;
                            if (input is SMIBool b) { inp["type"] = "Bool"; inp["default"] = b.Value; }
                            else if (input is SMINumber n) { inp["type"] = "Number"; inp["default"] = n.Value; }
                            else if (input is SMITrigger) { inp["type"] = "Trigger"; }
                            else { inp["type"] = "Unknown"; }
                            inputs.Add(inp);
                        }
                        smObj["inputs"] = inputs;
                        sms.Add(smObj);
                    }
                    abObj["stateMachines"] = sms;
                }
                artboards.Add(abObj);
            }
            return artboards;
        }

        private static List<object> SerializeViewModels(Rive.File file)
        {
            var viewModels = new List<object>();
            for (int i = 0; i < file.ViewModelCount; i++)
            {
                var vm = file.GetViewModelAtIndex(i);
                if (vm == null) continue;

                var vmObj = new JsonObject();
                vmObj["name"] = vm.Name;
                vmObj["instanceCount"] = vm.InstanceCount;
                vmObj["instanceNames"] = new List<object>(vm.InstanceNames);

                ViewModelInstance vmi = null;
                try { vmi = vm.CreateDefaultInstance(); } catch { }

                var props = new List<object>();
                foreach (var prop in vm.Properties)
                {
                    var pObj = new JsonObject();
                    pObj["name"] = prop.Name;
                    pObj["type"] = prop.Type.ToString();
                    if (vmi != null)
                        pObj["default"] = GetDefaultValue(vmi, prop);
                    props.Add(pObj);
                }
                vmObj["properties"] = props;

                vmi?.Dispose();
                viewModels.Add(vmObj);
            }
            return viewModels;
        }

        private static List<object> SerializeEnums(Rive.File file)
        {
            var enums = new List<object>();
            if (file.ViewModelEnums != null)
            {
                foreach (var e in file.ViewModelEnums)
                {
                    var eObj = new JsonObject();
                    eObj["name"] = e.Name;
                    var vals = new List<object>();
                    foreach (var v in e.Values) vals.Add(v);
                    eObj["values"] = vals;
                    enums.Add(eObj);
                }
            }
            return enums;
        }

        private static object GetDefaultValue(ViewModelInstance vmi, ViewModelPropertyData prop)
        {
            try
            {
                switch (prop.Type)
                {
                    case ViewModelDataType.String: return vmi.GetStringProperty(prop.Name)?.Value;
                    case ViewModelDataType.Number: return vmi.GetNumberProperty(prop.Name)?.Value;
                    case ViewModelDataType.Boolean: return vmi.GetBooleanProperty(prop.Name)?.Value;
                    case ViewModelDataType.Enum: return vmi.GetEnumProperty(prop.Name)?.Value;
                    case ViewModelDataType.Trigger: return "(trigger)";
                    case ViewModelDataType.List:
                        return $"List[{vmi.GetListProperty(prop.Name)?.Count ?? 0}]";
                    case ViewModelDataType.ViewModel: return "(nested VM)";
                    default: return prop.Type.ToString();
                }
            }
            catch { return null; }
        }

        // ===== Minimal JSON builder (no external dependencies) =====

        internal class JsonObject : Dictionary<string, object>
        {
            public string ToFormattedString(int indent = 0)
            {
                var sb = new System.Text.StringBuilder();
                string pad = new string(' ', indent * 2);
                string padInner = new string(' ', (indent + 1) * 2);

                sb.AppendLine("{");
                bool first = true;
                foreach (var kvp in this)
                {
                    if (!first) sb.AppendLine(",");
                    first = false;
                    sb.Append($"{padInner}\"{kvp.Key}\": ");
                    sb.Append(SerializeValue(kvp.Value, indent + 1));
                }
                sb.AppendLine();
                sb.Append($"{pad}}}");
                return sb.ToString();
            }

            internal static string SerializeValue(object val, int indent)
            {
                if (val == null) return "null";
                if (val is string s) return $"\"{EscapeJson(s)}\"";
                if (val is bool b) return b ? "true" : "false";
                if (val is int i) return i.ToString();
                if (val is uint u) return u.ToString();
                if (val is float f) return f.ToString("F4");
                if (val is double d) return d.ToString("F4");
                if (val is List<object> list)
                {
                    if (list.Count == 0) return "[]";

                    // Use compact format for simple lists (strings, numbers)
                    bool allSimple = true;
                    foreach (var item in list)
                    {
                        if (item is JsonObject || item is List<object>) { allSimple = false; break; }
                    }

                    if (allSimple)
                    {
                        var sb = new System.Text.StringBuilder("[");
                        for (int idx = 0; idx < list.Count; idx++)
                        {
                            if (idx > 0) sb.Append(", ");
                            sb.Append(SerializeValue(list[idx], indent));
                        }
                        sb.Append("]");
                        return sb.ToString();
                    }
                    else
                    {
                        string pad = new string(' ', indent * 2);
                        string padInner = new string(' ', (indent + 1) * 2);
                        var sb = new System.Text.StringBuilder();
                        sb.AppendLine("[");
                        for (int idx = 0; idx < list.Count; idx++)
                        {
                            if (idx > 0) sb.AppendLine(",");
                            sb.Append(padInner);
                            sb.Append(SerializeValue(list[idx], indent + 1));
                        }
                        sb.AppendLine();
                        sb.Append($"{pad}]");
                        return sb.ToString();
                    }
                }
                if (val is JsonObject obj) return obj.ToFormattedString(indent);
                return $"\"{EscapeJson(val.ToString())}\"";
            }

            private static string EscapeJson(string s)
            {
                return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t");
            }
        }
    }
}
