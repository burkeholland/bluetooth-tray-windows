# Bluetooth Tray

A lightweight Windows tray app for switching between paired Bluetooth headphones and speakers.

## Requirements

- Windows 10 or 11, x64 or ARM64
- .NET 10 SDK to build, or the .NET 10 Desktop Runtime to run a framework-dependent publish
- Bluetooth audio devices paired in Windows

## Build, test, and publish

```powershell
dotnet build BluetoothTray.sln
dotnet test BluetoothTray.sln
dotnet publish src\BluetoothTray\BluetoothTray.csproj -c Release -r win-x64 --self-contained false
dotnet publish src\BluetoothTray\BluetoothTray.csproj -c Release -r win-arm64 --self-contained false
```

The published files are under `src\BluetoothTray\bin\Release\net10.0-windows\<runtime>\publish`.
Debug builds keep the menu visible for UI testing; Release builds start directly in the tray.

## How it works

- A single-instance WPF application keeps a notification-area icon and opens a compact device menu on left-click. Launching the app again while it runs opens the same menu.
- The menu is placed in physical screen pixels, so it stays on-screen with Windows display scaling.
- The Windows Bluetooth API lists remembered audio/video devices; Core Audio lists render endpoints and their state. The menu refreshes every five seconds and on demand.
- Bluetooth connect and disconnect requests use the documented Bluetooth audio Kernel Streaming one-shot properties through `IKsControl`. The audio driver must implement these properties; a successful request is not proof that the headset connected. The app checks endpoint state before switching output.
- `WindowsDefaultAudioEndpointAdapter` contains the small COM adapter used to select the Windows default output. Windows has no supported public API for changing the default endpoint, so this adapter uses the undocumented `IPolicyConfig` COM interface. Windows updates may change or remove it; failures are shown in the menu.
- No device or audio state is changed at startup.

## Limitations

Only paired devices identified by Windows as audio/video devices are listed. Windows must expose a render endpoint for a device before it can be selected. A headset that is out of range, off, or not supported by its driver may remain unavailable or fail to connect. Hardware connect/disconnect and audio switching must be verified on a machine with paired devices.

Windows 11 may hide a new tray icon under the `^` overflow button. Drag it onto the taskbar, or turn it on in **Settings > Personalization > Taskbar > Other system tray icons**.
