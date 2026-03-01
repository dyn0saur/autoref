# AGENTS.md

## Project
AutoRef is a Rhino/Grasshopper plugin that assigns selected Rhino objects to selected Grasshopper parameter components using a shortcut.

## Scope of this repository
- Plugin source: `AutoRef/*.cs`
- Project file: `autoref.csproj`
- Assembly metadata: `Properties/AssemblyInfo.cs`

## Required behavior (do not regress)
- Assignment must create live Rhino references, never internalized duplicates.
- Shortcut action replaces existing references on target params.
- Assignment must appear immediately after shortcut execution.
- Avoid forcing full-document recompute; do not call full canvas `NewSolution(...)` for this feature.
- Shortcut is exposed through Grasshopper shortcut preferences via menu aggregation.
- Toolbar toggle state is persisted (`AutoRef.Enabled`) and synchronized with menu state.
- Toolbar icon must load from embedded PNG in the assembly.

## Build assumptions
- Rhino 8 is installed.
- References are resolved from:
  - `C:\Program Files\Rhino 8\Plug-ins\Grasshopper\Grasshopper.dll`
  - `C:\Program Files\Rhino 8\Plug-ins\Grasshopper\GH_IO.dll`
  - `C:\Program Files\Rhino 8\System\RhinoCommon.dll`
- Target framework is `net8.0-windows`.

## Quick verification checklist after code changes
- Point, Curve, Surface, Brep, Mesh, Geometry params all assign references correctly.
- Extrusion-based objects (for example `Rectangle` + `Extrude`) assign to Brep/Geometry params.
- Re-running shortcut on same target replaces old references.
- Result appears immediately without requiring additional user action.
- No full-canvas recompute is forced by AutoRef command.
- Shortcut customization persists after Rhino/Grasshopper restart.
- Toggle icon is visible and toggle state persists.

