# Rive Asset Inspector — Documentation

## Overview

Rive Asset Inspector is an editor-only Unity package that provides a visual inspector and JSON export tool for Rive (`.riv`) animation files. Since `.riv` files are binary, this tool bridges the gap between the Rive Editor and Unity by making file structure visible and exportable.

## Typical Workflow

1. Import a `.riv` file into your Unity project
2. Right-click it in the Project window and select **Rive > Open in Asset Inspector**
3. Browse artboards, state machines, ViewModels, and enums
4. Use the property names and types to write your C# data binding code
5. Optionally click **Dump to JSON** to export the structure for documentation or CI

## Features in Detail

### Artboard Section

Displays each artboard in the file with:
- **Name** — the artboard identifier as set in Rive Editor
- **Size** — width and height in Rive units
- **Default ViewModel** — the ViewModel automatically bound to this artboard

### State Machine Section

For each artboard, lists all state machines with:
- **Name** — the state machine name
- **Inputs** — each input's name, type (Bool / Number / Trigger), and default value

### ViewModel Section

Lists all ViewModels defined in the file with:
- **Name** — the ViewModel identifier
- **Property count** and **instance count**
- **Properties** — each property's name, type, and default value (read from a default instance)
- **Instances** — named ViewModel instances defined in the file

Supported property types:
- String, Number, Boolean, Color, Enum, Trigger, List, ViewModel (nested)

### Enum Section

Lists all enum types with their defined values.

## Batch Mode / CI Integration

For automated pipelines, invoke the JSON dump without opening the Unity editor UI:

```bash
Unity -batchmode -quit \
  -executeMethod Bantarus.RiveAssetInspector.RiveAssetInspectorMenus.DumpAsset \
  -assetPath Assets/Animations/myfile.riv
```

This writes `Assets/Animations/myfile.structure.json` and exits. Useful for:
- CI pipelines that validate `.riv` file structure
- Documentation generation
- Automated testing of expected properties

## Troubleshooting

### "Rive.Asset" type not found

The Rive Unity package (`app.rive.rive-unity`) is not installed. Install it from [rive.app](https://rive.app/docs/runtimes/unity/).

### ViewModel section is empty

The `.riv` file may not contain any ViewModels. ViewModels are a Rive Editor feature — ensure your file was exported from a version of Rive that supports data binding.

### JSON output appears empty

Ensure the `.riv` file loads correctly in the inspector window first. Check the Unity console for error messages.

## Package Structure

```
com.bantarus.rive-asset-inspector/
├── package.json                              — UPM package manifest
├── README.md                                 — Quick start guide
├── LICENSE.md                                — MIT license
├── CHANGELOG.md                              — Version history
├── Editor/
│   ├── Bantarus.RiveAssetInspector.Editor.asmdef — Assembly definition (editor-only)
│   ├── RiveAssetInspectorWindow.cs           — Main EditorWindow
│   ├── RiveAssetInspectorMenus.cs            — Context menus and CLI entry points
│   └── RiveStructureSerializer.cs            — JSON serializer (no dependencies)
└── Documentation~/
    └── rive-asset-inspector.md               — This file
```
