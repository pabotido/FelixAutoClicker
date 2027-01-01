# FelixAutoClicker v2

<img src="app-icon.png" alt="FelixAutoClicker icon" width="96" />

A lightweight Windows desktop auto-clicker built in C# with Windows Forms. Clicks follow the mouse cursor.

[![Download EXE](https://img.shields.io/badge/Download-Windows%20EXE-43de9d?style=for-the-badge&logo=windows&logoColor=white)](https://github.com/pabotido/FelixAutoClicker/raw/refs/heads/main/FelixAutoClicker-v2.exe)

## Features

- Adjustable click speed and press duration
- Left, right and middle mouse buttons
- Configurable global start/stop hotkey (default: **F8**)
- Emergency stop (**F9**, or Ctrl+Shift+F9 if F9 is unavailable)
- Optional pause while hovering over the tool's own window
- Session click counter

## Installation

### Option 1: Download the portable executable (recommended)

1. [Download FelixAutoClicker-v2.exe](https://github.com/pabotido/FelixAutoClicker/raw/refs/heads/main/FelixAutoClicker-v2.exe) using the button above or this link.
2. Save the executable to your Windows PC. No installer or ZIP archive is required.
3. Double-click the EXE. Windows will request Administrator privileges via User Account Control (UAC); approve the prompt only if you trust the application. If you cancel, the app will not start.

### Option 2: Download the complete project

1. Click **Code** → **Download ZIP**.
2. Extract the archive and launch the EXE, or build it using the instructions below.

**Requirements:** Windows with a compatible .NET Framework runtime. If Windows reports a missing runtime, install it from Microsoft before launching the app.

## Run

Configure the click settings, choose a hotkey and toggle the tool on or off. Use it only in applications where input automation is permitted. Some games and services block or prohibit automated clicks; do not use it on CubeCraft or other servers that forbid autoclickers.

The administrator request does not bypass UAC, game protections, or server rules.

## Source

`FelixAutoClicker-v2.cs` is the original C# source. The executable includes a Windows application manifest requesting Administrator privileges and a custom icon. To reproduce these resources using the .NET Framework C# compiler on Windows, run this from the project directory:

```bat
csc /target:winexe /win32manifest:app.manifest /win32icon:app.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:FelixAutoClicker-v2.exe FelixAutoClicker-v2.cs
```

This repository does not imply compatibility with every application or game.
