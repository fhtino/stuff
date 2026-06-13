# Migrate HttpsCertAlert to .NET 10 + WPF

## Context & Findings

### Current structure
- **`HCALib`** — class library, old-style `.csproj` (non-SDK), targets `net471`. Contains: `Engine.cs`, `Data.cs`, `HttpsCheck.cs`, `Status.cs`. No UI dependencies. One notable issue: `Engine.cs` uses `WebRequestHandler` which is .NET Framework-only. Must be replaced with `HttpClientHandler` + `ServerCertificateCustomValidationCallback`.
- **`HttpsCertAlert`** — WinForms app, old-style `.csproj`, targets `net471`. Contains: `MainForm.cs`, `MainForm.Designer.cs`, `Program.cs`, embedded resources (3 `.ico` files via `Properties/Resources.resx`).

### Migration scope summary
1. Both `.csproj` files → SDK-style, `net10.0-windows`.
2. `HCALib`: replace `WebRequestHandler` with `HttpClientHandler`.
3. `HttpsCertAlert`: replace WinForms shell with a WPF `MainWindow` (XAML + code-behind). Core logic (`Engine`, `Data`, timers) maps 1:1.
4. WPF `NotifyIcon`: use `Hardcodet.NotifyIcon.Wpf` NuGet package for proper WPF tray icon support (avoids `System.Windows.Forms` interop).
5. Status row coloring: implement via WPF `DataTrigger` on `DataGrid` row style — this is the key visual improvement over the old `DataGridView`.
6. `Program.cs` entry point → WPF `App.xaml` / `App.xaml.cs` pattern.
7. `Properties/AssemblyInfo.cs` → can be deleted (SDK-style generates it); or keep with `<GenerateAssemblyInfo>false</GenerateAssemblyInfo>`.
8. `data.xml` → keep `<Content CopyToOutputDirectory="Always">` in new `.csproj`.

### Key mapping: WinForms → WPF
| WinForms | WPF equivalent |
|---|---|
| `DataGridView` | `DataGrid` (XAML) |
| `System.Windows.Forms.Timer` (UI tick) | `DispatcherTimer` |
| `System.Timers.Timer` (background check) | unchanged |
| `NotifyIcon` | `Hardcodet.NotifyIcon.Wpf` `TaskbarIcon` |
| `StatusStrip` + `ToolStripStatusLabel` | `StatusBar` or simple `TextBlock` in footer |
| `LinkLabel` | `Hyperlink` inside `TextBlock` |
| `CheckBox` (auto-refresh) | `CheckBox` (WPF) |
| `Label` (version) | `TextBlock` |
| Row background coloring | `DataGrid` `RowStyle` with `DataTrigger` on `Status` |

### ViewModel
Introduce a lightweight `CheckViewModel` wrapping `HttpsCheck` for WPF binding. `MainViewModel` holds `ObservableCollection<CheckViewModel>`, exposes version string, status bar text, and is updated from the timer callbacks via `Dispatcher.Invoke`.

### Files to create (new)
- `HttpsCertAlert/HttpsCertAlert.csproj` (SDK-style, replaces old one)
- `HCALib/HCALib.csproj` (SDK-style, replaces old one)
- `HttpsCertAlert/App.xaml` + `App.xaml.cs`
- `HttpsCertAlert/MainWindow.xaml` + `MainWindow.xaml.cs`
- `HttpsCertAlert/CheckViewModel.cs`
- `HttpsCertAlert/MainViewModel.cs`

### Files to delete
- `HttpsCertAlert/MainForm.cs`
- `HttpsCertAlert/MainForm.Designer.cs`
- `HttpsCertAlert/MainForm.resx`
- `HttpsCertAlert/Program.cs`
- `HttpsCertAlert/Properties/AssemblyInfo.cs` (SDK auto-generates)
- `HCALib/Properties/AssemblyInfo.cs` (SDK auto-generates)
- `HttpsCertAlert/App.config` (not needed in .NET 10)

### Files to modify
- `HCALib/Engine.cs` — replace `WebRequestHandler` with `HttpClientHandler` + `ServerCertificateCustomValidationCallback`

### Files unchanged
- `HCALib/Data.cs`, `HCALib/HttpsCheck.cs`, `HCALib/Status.cs` — no changes needed
- `HttpsCertAlert/data.xml` — unchanged, keep copy behavior
- All `.ico` resource files — referenced from WPF XAML directly as `Application.Resources`

## Steps
1. Replace `HCALib/HCALib.csproj` with SDK-style `.csproj` targeting `net10.0-windows` — remove old `<Import>` boilerplate, keep `<OutputType>Library</OutputType>`, no `<UseWPF>` needed
2. Replace `HttpsCertAlert/HttpsCertAlert.csproj` with SDK-style `.csproj` targeting `net10.0-windows` — set `<OutputType>WinExe</OutputType>`, `<UseWPF>true</UseWPF>`, add `<PackageReference Include="Hardcodet.NotifyIcon.Wpf" Version="2.0.1" />`, add project reference to HCALib, keep `data.xml` as `Content CopyToOutputDirectory=Always`
3. Modify `HCALib/Engine.cs` — replace `WebRequestHandler` with `HttpClientHandler`; move `ServerCertificateCustomValidationCallback` to `HttpClientHandler.ServerCertificateCustomValidationCallback`; remove `System.Net.Http.WebRequest` using
4. Delete `HttpsCertAlert/MainForm.cs`, `MainForm.Designer.cs`, `MainForm.resx`, `Program.cs`, `Properties/AssemblyInfo.cs`, `App.config` — these are replaced by WPF equivalents
5. Delete `HCALib/Properties/AssemblyInfo.cs` — SDK-style project auto-generates assembly info
6. Create `HttpsCertAlert/App.xaml` — standard WPF App with `StartupUri="MainWindow.xaml"`, declare `.ico` files as `<Image>` resources in `Application.Resources`
7. Create `HttpsCertAlert/App.xaml.cs` — standard code-behind, no changes from template
8. Create `HttpsCertAlert/CheckViewModel.cs` — wraps `HttpsCheck`, exposes all properties as plain getters (no live property change needed since grid is fully replaced on each refresh, matching current behavior)
9. Create `HttpsCertAlert/MainViewModel.cs` — holds `ObservableCollection<CheckViewModel>`, `string StatusText`, `string Version`; exposes `SortCommand`; updated by `MainWindow` timer callbacks via `Dispatcher`
10. Create `HttpsCertAlert/MainWindow.xaml` — WPF window with: `DataGrid` bound to `MainViewModel.Checks` with sortable columns; `RowStyle` using `DataTrigger` on `Status` for color coding (OK=green, EXPIRING=orange, EXPIRED=red, ERROR=red, OLD_DATA=gray); `StatusBar` at bottom; `CheckBox` for auto-refresh; `TextBlock` version label; `Hyperlink` replacing `LinkLabel`; `TaskbarIcon` (Hardcodet) for tray icon with icon swapping logic
11. Create `HttpsCertAlert/MainWindow.xaml.cs` — mirrors `MainForm.cs` logic: load `data.xml`, start `System.Timers.Timer` for `Engine.Exec`, start `DispatcherTimer` for UI refresh and tray icon animation; handle minimize-to-tray via `StateChanged`; handle column header click for sorting
12. Build `HCALib` — run `dotnet build HCALib\HCALib.csproj` and fix any errors
13. Build `HttpsCertAlert` — run `dotnet build HttpsCertAlert\HttpsCertAlert.csproj` and fix any errors
14. Run the application and verify: grid populates from `data.xml`, status colors render correctly, tray icon animates, minimize hides from taskbar, restore on tray click
