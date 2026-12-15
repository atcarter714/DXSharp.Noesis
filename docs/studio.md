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

Orbital Command uses CommunityToolkit.Mvvm through central package management. ObservableObject, generated partial properties, and generated relay commands replace the sample's handwritten infrastructure. Existing XAML binding paths remain unchanged. Simulation state is still owned by Simulation; the view model projects it into UI-facing properties.

Run `./eng/build.ps1` to restore, compile and execute the binding verification suite. Package lockfiles must be refreshed and committed after a successful restore before using locked mode.

Design-time schema export, sample data, hot reload and embedded Studio hosting are separate follow-up milestones. The standalone descriptors do not yet provide a populated design-time view model.
