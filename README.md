# Luma Timer

A compact, native Windows 11 countdown widget. Built in C# with WPF and the Windows Desktop Window Manager, with a distinct frosted, monochrome glass design matching the FreeBoard palette. No browser, Electron, NuGet packages, or web runtime.

## Preview

![Light theme](docs/light.png) ![Dark theme](docs/dark.png) ![Duration editor](docs/editor.png)

These WPF render previews show the solid fallback, with the antialiased rounded corner and controls. A separate native backdrop window uses Windows.UI.Composition HostBackdropBrush and a C++/WinRT 32px Gaussian effect beneath the per-pixel-alpha WPF interface. Live desktop blur cannot be captured by WPF rendering.

## Usage

Launch LumaTimer.exe. Click the countdown to change minutes and seconds or use one of seven presets. Start/Pause preserves fractional elapsed time; Restart restores the chosen duration and stops. Drag the glass beside the countdown to reposition the 260 x 136 widget. Right-click the widget (or use Shift+F10) to toggle pinning, bell and the strong acrylic blur mode, hide to tray, or exit. Turn off Heavy frosted blur to try the clearer 12px Gaussian blur mode. The tiny dash at the upper right minimizes to the taskbar while the countdown continues. The tray menu also offers these settings; click the tray icon to restore. Alt+F4 hides to tray when available. Enter confirms editing; Escape cancels.

Windows notification settings govern the native shell notification. The app requests native Acrylic using a low-opacity accent tint with DWM fallback, and draws no external rim. The Windows OS/compositor may suppress blur when Transparency effects are disabled; enable Settings > Personalization > Colors > Transparency effects for best results. High contrast and unsupported compositors use an opaque fallback. Animations respect the Windows reduced-motion preference. Inter is used when installed, otherwise Segoe UI. The timer uses tabular numerals and system theme. The last duration, topmost selection, bell setting and position are saved under LocalAppData/LumaTimer/settings.json.

## Build and test

Requires Windows 11, the .NET 10 SDK, Visual Studio C++ desktop build tools, and Windows SDK C++/WinRT headers.

```powershell
./NativeGlass/build.ps1
dotnet run --project LumaTimer.Tests
dotnet run --project LumaTimer
dotnet publish LumaTimer -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o artifacts/win-x64
```

GitHub Actions runs the tests and uploads a self-contained x64 executable on push, pull request or manual run. For local use, the framework-dependent build requires .NET 10 Desktop Runtime.

## Structure

- CountdownTimer: monotonic countdown logic, independently testable.
- MainWindow: WPF UI and presentation orchestration.
- NativeGlassHost: separate compositor surface synchronized underneath the transparent WPF control layer.
- NativeGlass: C++/WinRT host-backdrop brush and Gaussian effect graph, with native preset fallback.
- WindowMaterial: theme colors and transparency preferences.
- WindowShape: antialiased rounded per-pixel-alpha overlay, no native window-region clipping.
- WindowIconService: DPI-specific small and large window icons; embedded 10-frame, 32-bit ICO (16–256px).
- MotionButton: animated hover and press states, with reduced-motion support.
- SettingsStore: validated local JSON persistence.
- NotificationService: system tray, native Windows notification and synthesized bell.
- LumaTimer.Tests: deterministic timer behavior tests.

## Local portable build

The supplied portable build uses the installed .NET 10 Desktop Runtime plus LumaGlass.dll; keep the DLL beside the executable. For a runtime-free standalone distribution, download the self-contained artifact from the GitHub Actions workflow. The app also supports a development smoke test: LumaTimer.exe --smoke-test <output-folder>.
