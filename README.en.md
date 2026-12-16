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
  <strong>Find VRAM-heavy processes and close them with one confirmation.</strong><br>
  A Windows process picker that runs only when you open it. The interface is in Japanese.
</p>

<p align="center">
  <a href="https://github.com/ryoha000/VRAMRun/releases/latest/download/VRAMRun.exe"><strong>Download VRAMRun.exe</strong></a> ·
  <a href="#setup">Setup</a> · <a href="#shortcuts">Shortcuts</a> · <a href="README.md">日本語</a>
</p>

<p align="center">
  <img src="docs/preview.png" width="690" alt="Six processes ranked by VRAM usage, with three checked for a combined 7.0 GiB">
  <br><sub>Actual app UI with sample data.</sub>
</p>

## Setup

1. On Windows 11 x64, install the [.NET 10 Desktop Runtime (x64)](https://dotnet.microsoft.com/download/dotnet/10.0).
2. Save [VRAMRun.exe](https://github.com/ryoha000/VRAMRun/releases/latest/download/VRAMRun.exe) and run it directly. The [release notes](https://github.com/ryoha000/VRAMRun/releases/latest) include a SHA-256 checksum.
3. For PowerToys Run, put a shortcut named `VRAMRun` in `%APPDATA%\Microsoft\Windows\Start Menu\Programs`. Search for `VRAMRun` and press Enter.

## End multiple processes

Press <kbd>Space</kbd> to check a row and advance. The footer shows the count and combined usage. Press <kbd>Enter</kbd> to review all checked processes in one dialog. With no checks, only the current row is targeted. Use <kbd>↑</kbd> or <kbd>↓</kbd> to scroll through long lists. If a process cannot be terminated, VRAMRun continues with the others and reports errors at the end.

## Shortcuts

| Key | Action |
| --- | --- |
| <kbd>↑</kbd> <kbd>↓</kbd> or <kbd>W</kbd> <kbd>S</kbd> | Move the cursor |
| <kbd>Space</kbd> | Toggle the check and advance. You can also click a checkbox |
| <kbd>Enter</kbd> or <kbd>Delete</kbd> | Open the confirmation dialog. Double-clicking a row also works |
| <kbd>←</kbd> <kbd>→</kbd> | Select Cancel (キャンセル) or Force quit (強制終了) |
| <kbd>Esc</kbd> | Cancel the dialog, clear all checks, or close the picker when nothing is checked |
| <kbd>F5</kbd> | Refresh while keeping checks on the same running processes |
| <kbd>Ctrl</kbd> + <kbd>G</kbd> | Switch GPUs and clear checks when multiple adapters are available |

> [!WARNING]
> Force quitting discards unsaved work. Cancel is selected by default. Verify every process name and PID before pressing <kbd>→</kbd> and then <kbd>Enter</kbd>. Only the processes shown in the confirmation are targeted.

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

The termination test starts two disposable child processes. The optional GPU test prints the top consumers on your system. Screenshots use fixed sample data.

Run `.\install.ps1` to build and install for the current user. To uninstall, close the app and remove `%LOCALAPPDATA%\Programs\VRAMRun\VRAMRun.exe` and `%APPDATA%\Microsoft\Windows\Start Menu\Programs\VRAMRun.lnk`.
