<p align="center">
  <img src="docs/banner.svg" alt="VRAMRun" width="100%">
</p>

<p align="center">
  <a href="https://github.com/ryoha000/VRAMRun/releases/latest"><img src="https://img.shields.io/github/v/release/ryoha000/VRAMRun?style=flat-square&amp;color=89eed2&amp;labelColor=353438" alt="Latest release"></a>
  <a href="https://github.com/ryoha000/VRAMRun/actions/workflows/windows.yml"><img src="https://github.com/ryoha000/VRAMRun/actions/workflows/windows.yml/badge.svg?branch=main" alt="Windows build and tests"></a>
  <img src="https://img.shields.io/badge/Windows_11-x64-89eed2?style=flat-square&amp;labelColor=353438" alt="Windows 11 x64">
  <img src="https://img.shields.io/badge/.NET-10-89eed2?style=flat-square&amp;labelColor=353438" alt=".NET 10">
</p>

<p align="center">
  <strong>Find the process using your VRAM. End it from the keyboard.</strong><br>
  A Windows process picker that runs only when you open it. The interface is in Japanese.
</p>

<p align="center">
  <a href="https://github.com/ryoha000/VRAMRun/releases/latest/download/VRAMRun.exe"><strong>Download VRAMRun.exe</strong></a> ·
  <a href="#setup">Setup</a> · <a href="#shortcuts">Shortcuts</a> · <a href="README.md">日本語</a>
</p>

<p align="center">
  <img src="docs/preview.png" width="690" alt="Six processes ranked by VRAM usage, with python.exe selected">
  <br><sub>Actual app UI with sample data.</sub>
</p>

## Setup

1. On Windows 11 x64, install the [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/10.0).
2. Save [VRAMRun.exe](https://github.com/ryoha000/VRAMRun/releases/latest/download/VRAMRun.exe) and run it directly. The [release notes](https://github.com/ryoha000/VRAMRun/releases/latest) include a SHA-256 checksum.
3. For PowerToys Run, put a shortcut named `VRAMRun` in `%APPDATA%\Microsoft\Windows\Start Menu\Programs`. Search for `VRAMRun` and press Enter.

## Shortcuts

| Key | Action |
| --- | --- |
| <kbd>↑</kbd> <kbd>↓</kbd> or <kbd>W</kbd> <kbd>S</kbd> | Select a process |
| <kbd>Enter</kbd> or <kbd>Delete</kbd> | Open the confirmation dialog. Double-clicking a row also works |
| <kbd>←</kbd> <kbd>→</kbd> | Select Cancel (キャンセル) or Force quit (強制終了) |
| <kbd>Esc</kbd> | Cancel or close the picker |
| <kbd>F5</kbd> | Refresh and keep the selection if the process is still running |
| <kbd>Ctrl</kbd> + <kbd>G</kbd> | Switch GPUs when multiple adapters are available |

> [!WARNING]
> Force quitting discards unsaved work. Cancel is selected by default. Verify the process name and PID before pressing <kbd>→</kbd> and then <kbd>Enter</kbd>. Only the selected process is targeted.

<p align="center">
  <img src="docs/confirm.png" width="552" alt="Force quit confirmation showing name, PID and memory usage">
</p>

## Reading the list

The GPU with the most dedicated video memory is selected on launch. Bars are relative to the largest memory user in the list. VRAMRun reads local-segment `CurrentUsage` from [D3DKMTQueryVideoMemoryInfo](https://learn.microsoft.com/windows-hardware/drivers/ddi/d3dkmthk/ns-d3dkmthk-_d3dkmt_queryvideomemoryinfo) in MiB. On integrated GPUs, local memory can include system RAM.

The list excludes zero allocations, inaccessible processes and VRAMRun itself. Shared allocations and driver memory can make the totals differ from physical VRAM usage. Entries refresh on launch, GPU switch, manual refresh and after a termination attempt.

VRAMRun checks the process creation time and executable path before terminating, excludes critical and out-of-session processes, and never requests elevation.

## Development

Run these commands from the repository root with the .NET 10 SDK on Windows x64.

```powershell
dotnet run --project src
dotnet run --project tests
dotnet run --project tests -- --gpu
dotnet run --project tests -- --screenshots docs
```

The termination test starts its own disposable child process. The optional GPU test prints the top consumers on your system. Screenshots use fixed sample data.

Run `.\install.ps1` to build and install for the current user. To uninstall, close the app and remove `%LOCALAPPDATA%\Programs\VRAMRun\VRAMRun.exe` and `%APPDATA%\Microsoft\Windows\Start Menu\Programs\VRAMRun.lnk`.
