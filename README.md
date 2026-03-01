# AutoRef

AutoRef is a Grasshopper plugin for fast geometry assignment from Rhino selection to selected Grasshopper parameter components.

## Workflow
1. Select objects in Rhino.
2. Select one or more target parameter components in Grasshopper.
3. Press the shortcut (default: `Ctrl + Shift + R`).
4. AutoRef replaces existing references on those params with the new selection.

## Supported target parameter types
- Point
- Curve
- Surface
- Brep
- Mesh
- Geometry

## Notes
- AutoRef assigns live references to Rhino document objects.
- Assignment is applied immediately after the shortcut.
- Full document recompute is not forced by AutoRef command flow.
- Shortcut can be changed in Grasshopper Preferences.

## Build
Requirements:
- Rhino 8 installed
- .NET SDK installed

Build command:

```powershell
dotnet build "d:\김건주\dev\autoref\autoref.csproj" -c Release
```

## Output
Main build output:
- `bin\Release\net8.0-windows\AutoRef.dll`

Grasshopper plugin package:
- Copy/rename to `AutoRef.gha`

## Install
Copy plugin to Grasshopper Libraries:

```powershell
$out = "d:\김건주\dev\autoref\bin\Release\net8.0-windows"
Copy-Item "$out\AutoRef.dll" "$out\AutoRef.gha" -Force
Copy-Item "$out\AutoRef.gha" "$env:APPDATA\Grasshopper\Libraries\AutoRef.gha" -Force
```

Restart Rhino and Grasshopper after replacing the plugin file.

