# EnemyMarkers_RE

Rebuilt IL2CPP plugin based on EnemyMarkers, configured for SPT 5.0.1.

- Plugin name: `EnemyMarkers_RE`
- GUID: `com.zombieghost.enemymarkersre`
- Mod version: `1.1.0`
- Builds against the local SPT `BepInEx\interop` and `BepInEx\core` assemblies.
- Uses world-space TextMeshPro markers so they follow the game camera and optic rendering.

## Build and install

```powershell
dotnet build -c Release -p:EftGameDir="D:\Escape From Tarkov SPT 5.0.0"
```

The project installs `EnemyMarkers_RE.dll` into
`<SPT folder>\BepInEx\plugins\EnemyMarkers_RE\`.

The referenced local game directory must contain the SPT 5.0.1 assemblies for an exact 5.0.1 compatibility build.

## Attribution

This project is based on the EnemyMarkers source mod. Its `GameUtils.cs` also contains code inspired by Dynamic Maps.
