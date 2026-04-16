# Rive Asset Inspector

Editor tool for Unity that lets you explore the internal structure of Rive (`.riv`) animation files — artboards, state machines, ViewModel properties, enums, and instances.

## Prerequisites

- **Unity 6** (6000.0 or later)
- **Rive Unity package** (`app.rive.rive-unity`) must be installed separately. Get it from [Rive's Unity integration guide](https://rive.app/docs/runtimes/unity/).

## Installation

### Option A: Git URL (recommended)

In Unity, open **Window > Package Manager > + > Add package from git URL** and enter:

```
https://github.com/Bantarus/rive-asset-inspector.git
```

### Option B: Local / Embedded

Copy the `com.bantarus.rive-asset-inspector` folder into your project's `Packages/` directory.

## Usage

### Inspector Window

Open via **Tools > Rive > Asset Inspector**. Drag any `.riv` asset into the Object field.

The window displays:

- **Artboards** — name, dimensions (width x height), default ViewModel
- **State Machines** — name, all inputs (Bool, Number, Trigger) with default values
- **ViewModels** — properties with types and default values from a default instance
- **Enums** — names and all defined values
- **Instances** — named ViewModel instances

All sections use collapsible foldouts for easy navigation.

### Context Menus (Right-click a .riv asset)

| Menu Item | Action |
|-----------|--------|
| **Rive > Open in Asset Inspector** | Opens the inspector window with the asset pre-loaded |
| **Rive > Dump Structure to JSON** | Exports a `.structure.json` file next to the `.riv` |

### Dump to JSON

Click the **"Dump to JSON"** button in the inspector window, or use the right-click context menu. The output is a clean, formatted JSON file written next to the `.riv`:

```
Assets/Animations/character.riv  →  Assets/Animations/character.structure.json
```

### Batch Mode (CI / Automation)

```bash
Unity -batchmode -executeMethod Bantarus.RiveAssetInspector.RiveAssetInspectorMenus.DumpAsset -assetPath Assets/path/to/file.riv
```

## JSON Output Format

```json
{
  "artboards": [
    {
      "name": "MainArtboard",
      "width": 1920,
      "height": 1080,
      "defaultViewModel": "AppVM",
      "stateMachines": [
        {
          "index": 0,
          "name": "MainStateMachine",
          "inputs": [
            { "name": "isActive", "type": "Bool", "default": false },
            { "name": "progress", "type": "Number", "default": 0.0 },
            { "name": "reset", "type": "Trigger" }
          ]
        }
      ]
    }
  ],
  "viewModels": [
    {
      "name": "AppVM",
      "instanceCount": 1,
      "instanceNames": ["Default"],
      "properties": [
        { "name": "title", "type": "String", "default": "Hello" },
        { "name": "score", "type": "Number", "default": 0.0 },
        { "name": "isVisible", "type": "Boolean", "default": true }
      ]
    }
  ],
  "enums": [
    {
      "name": "GameState",
      "values": ["idle", "playing", "paused", "gameover"]
    }
  ]
}
```

## Mapping to C# Code

| JSON Type | C# Access |
|-----------|-----------|
| `String` property | `vmi.GetStringProperty("name")?.Value` |
| `Number` property | `vmi.GetNumberProperty("name")?.Value` |
| `Boolean` property | `vmi.GetBooleanProperty("name")?.Value` |
| `Color` property | `vmi.GetColorProperty("name")?.Value` |
| `Enum` property | `vmi.GetEnumProperty("name")?.Value` |
| `Trigger` property | `vmi.GetTriggerProperty("name")?.Trigger()` |
| `Bool` SM input | `sm.GetBool("name")?.Value` |
| `Number` SM input | `sm.GetNumber("name")?.Value` |
| `Trigger` SM input | `sm.GetTrigger("name")?.Fire()` |

Where `vmi` = `ViewModelInstance`, `sm` = `StateMachine`.

## License

MIT License. See [LICENSE.md](LICENSE.md).
