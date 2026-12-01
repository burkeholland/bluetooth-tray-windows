# Bluetooth Tray

A lightweight Windows tray app for viewing paired Bluetooth devices and switching audio outputs.

## Requirements

- Windows 10 version 2004 or later, or Windows 11; x64 or ARM64
- .NET 10 SDK to build, or the .NET 10 Desktop Runtime to run a framework-dependent publish
- Bluetooth devices paired in Windows

## Build, test, and publish

```powershell
dotnet build BluetoothTray.sln
dotnet test BluetoothTray.sln
dotnet publish src\BluetoothTray\BluetoothTray.csproj -c Release -r win-x64 --self-contained false
dotnet publish src\BluetoothTray\BluetoothTray.csproj -c Release -r win-arm64 --self-contained false
```

The published files are under `src\BluetoothTray\bin\Release\net10.0-windows10.0.19041.0\<runtime>\publish`.
Debug builds keep the menu visible for UI testing; Release builds start directly in the tray.

## How it works

- A single-instance WPF application keeps a notification-area icon and opens a compact device menu on left-click. Launching the app again while it runs opens the same menu.
- The menu is placed in physical screen pixels, so it stays on-screen with Windows display scaling.
- Windows device enumeration lists paired classic Bluetooth and Bluetooth LE devices, including mice and keyboards. Dual-mode records are merged by device container, not by name. The menu shows type and Windows-reported connection status and refreshes every five seconds and on demand.
- Core Audio render endpoints are matched by device container, with an unambiguous audio-device name fallback when the endpoint has no container ID. Only devices with a usable audio endpoint have audio controls. Bluetooth connection status and audio-output availability are separate: a connected headset can still have no usable output in the current Windows session.
- Bluetooth connect and disconnect requests use the documented Bluetooth audio Kernel Streaming one-shot properties through `IKsControl`. The audio driver must implement these properties; a successful request is not proof that the headset connected. The app checks endpoint state before switching output.
- `WindowsDefaultAudioEndpointAdapter` contains the small COM adapter used to select the Windows default output. Windows has no supported public API for changing the default endpoint, so this adapter uses the undocumented `IPolicyConfig` COM interface. Windows updates may change or remove it; failures are shown in the menu.
- Enumeration does not open Bluetooth/GATT connections. No device or audio state is changed at startup or during refresh.

## Limitations

Mice, keyboards, and other non-audio Bluetooth devices are status-only: Windows does not provide a general supported connect/disconnect API for these devices. Manage them in Windows Bluetooth settings; this app does not unpair devices or disable drivers. Wired monitors and remote display adapters are not Bluetooth devices and are not listed.

Windows must expose an active or disconnected render endpoint for an audio device before it can be selected. Disabled or absent outputs are not selectable. Remote Desktop can expose only a redirected "Remote Audio" endpoint, so locally paired headphones may appear without usable audio controls. Connection status is Windows-reported, not a live reachability test; missing status is shown as unknown. Hardware connect/disconnect and default-output switching remain unverified.

Windows 11 may hide a new tray icon under the `^` overflow button. Drag it onto the taskbar, or turn it on in **Settings > Personalization > Taskbar > Other system tray icons**.
