# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - 2026-04-15

### Added

- Editor window (`Tools > Rive > Asset Inspector`) for inspecting `.riv` file structure
- Artboard inspection: name, dimensions, default ViewModel
- State machine inspection: name, inputs (Bool, Number, Trigger) with default values
- ViewModel inspection: properties with types and default values from a default instance
- Enum inspection: names and all defined values
- ViewModel instance listing
- "Dump to JSON" button exports `.structure.json` next to the `.riv` file
- Right-click context menu: `Assets > Rive > Open in Asset Inspector`
- Right-click context menu: `Assets > Rive > Dump Structure to JSON`
- Batch CLI: `-executeMethod Bantarus.RiveAssetInspector.RiveAssetInspectorMenus.DumpAsset -assetPath <path>`
- Clean formatted JSON output with no external dependencies
- Collapsible foldout sections for all categories
