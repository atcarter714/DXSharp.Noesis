# Noesis Studio 4.0.1

The bundled SDK documentation `Doc/Gui.Core.StudioIntegration.html` describes `.noesis` descriptors, provider factories, native `Noesis::Studio::Create`, editor lifecycle callbacks and metadata for custom components. The native SDK reference implementation is under `Src/Packages/App/StudioTool`. The project root determines XAML resource paths.

The two sample descriptors are an initial standalone Studio authoring entry point, not an embedded editor implementation. Runtime theme/font setup, programmatic DataContext and custom types may not be visible in standalone Studio; validate both files visually and add shared resource dictionaries and design data where needed. Keep runtime and Studio global resources synchronized. No separate XAML export step is required for files shared by both.

Next: inspect managed SDK exposure of Studio creation/options, verify editor binary licensing and exact build compatibility, then implement provider and type-registration bridges in a separate optional host. If the necessary API is native-only, use a minimal native shim with explicit ownership rather than assuming a managed wrapper exists. Support editor file notifications and save/discard lifecycle only after the standalone projects load correctly.

References: https://www.noesisengine.com/docs/Gui.Core.StudioIntegration.html and https://www.noesisengine.com/docs/Gui.Studio.Documentation_NoesisProject.html

## Launching the sample projects

From the repository root, using PowerShell 7:

```powershell
./eng/studio.ps1 -Sample OrbitalCommand -StudioPath 'C:\path\to\NoesisStudio.exe'
./eng/studio.ps1 -Sample Starfighter
```

Set `NOESIS_STUDIO_EXE` to the installed executable to avoid specifying the path each time. The launcher also checks PATH. The launcher passes the existing descriptor as a positional argument; verify this invocation against your installed Studio build.

## MVVM Toolkit

Orbital Command uses CommunityToolkit.Mvvm through central package management. The combined branch retains the world-space branch's narrow native reflection boundary: shared ActionCommand wraps Toolkit RelayCommand, and the observable base classes expose INotifyPropertyChanged. Direct exposure of generated Toolkit types is deferred pending native runtime compatibility testing. Existing XAML binding paths remain unchanged. Simulation state is still owned by Simulation; the view model projects it into UI-facing properties.

Run `./eng/build.ps1` to restore, compile and execute the binding verification suite. Package lockfiles must be refreshed and committed after a successful restore before using locked mode.

Both projects now include design-time structures and three selectable datasets each. Open the project, select the root element and choose a dataset in Studio's data context UI. Embedded hosting remains a separate milestone.

## Edit the running game

```powershell
dotnet run --project samples/OrbitalCommand -c Release -- --root ./samples/OrbitalCommand/Ui
dotnet run --project samples/Starfighter -c Release -- --root ./samples/Starfighter/Ui
```

The source root is opt-in; normal execution still reads copied assets. Noesis local providers supply the resource-change mechanism when the installed managed SDK and native Profile binary support it. Verify live editing on the target workstation; the GPU smoke tests do not simulate Studio saves.

## Design-time contracts

The optional `DXSharp.Noesis.Studio` library exports selected compiled CLR properties without constructing simulation objects. It is independent of the runtime renderer, Noesis native libraries and CommunityToolkit.Mvvm. The sample adapter currently takes its property allowlist from the committed structure XML; extend the allowlist explicitly when adding a new presentation property. Commands are excluded and enums are represented as strings. The sample datasets are authored preview values, not snapshots of live game state.

```powershell
./eng/studio-sync.ps1 -Check
./eng/studio-sync.ps1
```

The first command detects missing or changed property types and invalid dataset member names. The second rewrites the selected structures deterministically; it does not rewrite datasets. Neither command validates Studio rendering or invokes the editor. Generated files should be reviewed before committing. For new engine integrations call `StudioSchema.Export` directly with a dictionary of types and property names.

Studio themes are specified in each descriptor's GlobalResources dictionary. The runtime continues using its existing managed theme provider to preserve working resource resolution. Designer changes to that global dictionary are not yet consumed by the runtime.

## Remaining integration validation

- Confirm Studio's executable launch arguments, dataset selection, boolean and enum conversion, and nested object display on Windows.
- Verify hot reload with the installed Noesis Profile distribution.
- Inspect the managed Studio hosting API and native SDK sample before implementing an in-process host.
- Add native custom controls and GPU-backed previews after the standalone workflow is verified.

## Branch reconciliation

The world-space branch is the runtime baseline (DXSharp.Core preview 4, calibrated cockpit and astronomical simulation). Studio schemas cover its new solar controls and nested contracts; native image properties remain excluded from scalar schema export. Both original histories are retained in the merge commit.
