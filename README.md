# Windscribe Pulse

**Windscribe Pulse** is a lightweight Windows utility built around `windscribe-cli` that probes server endpoints in parallel, discovers your ISP's real Path MTU, calibrates the active VPN interface automatically, and benchmarks bidirectional throughput.

## Features
- **Parallel Multi-Protocol Probing**: Simultaneously tests `IKEv2`, `WireGuard`, `WStunnel`, `Stealth`, `TCP`, and `UDP` endpoints across Windscribe locations.
- **Auto Path-MTU Discovery & Calibration**: Detects direct ISP Path MTU and applies the optimal tunnel MTU (`1420` for WireGuard, `1300` for IKEv2 on `1500`-byte links) to prevent upload fragmentation.
- **Bidirectional Throughput Benchmark**: Measures multi-stream download and upload speeds plus tunnel RTT.
- **Encrypted Local Vault**: Stores pinned and top-performing nodes locally using Windows **DPAPI (`CurrentUser`)** + **SHA-256** integrity verification.
- **Official Windows Installer**: Standalone `WindscribePulse-Setup.exe` with native Windows Installed Apps integration and clean `Uninstall.exe`.

## Download & Install
1. Install the official **Windscribe** desktop client on Windows 10/11 (x64) and sign in.
2. Download **`WindscribePulse-Setup.exe`** from the [Releases](../../releases) page.
3. Run the installer and click **INSTALL**.

## Build from Source
Requires Windows 10/11 with built-in .NET Framework 4.x (`csc.exe`):

    powershell -ExecutionPolicy Bypass -File .\build.ps1
