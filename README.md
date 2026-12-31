# FelixAutoClicker v2

A lightweight Windows desktop auto-clicker built in C# with Windows Forms. Clicks follow the mouse cursor.

## Features

- Adjustable click speed and press duration
- Left, right and middle mouse buttons
- Configurable global start/stop hotkey (default: **F8**)
- Emergency stop (**F9**, or Ctrl+Shift+F9 if F9 is unavailable)
- Optional pause while hovering over the tool's own window
- Session click counter

## Installation

### Option 1: Download the portable executable (recommended)

1. Sign in to GitHub with an account that has access to this private repository.
2. Open [`FelixAutoClicker-v2.exe`](./FelixAutoClicker-v2.exe) and click **Download raw file**.
3. Save the executable to a folder on your Windows PC. No installer is required.
4. Double-click `FelixAutoClicker-v2.exe` to launch the application.

### Option 2: Download the complete project

1. Click the green **Code** button at the top of the repository.
2. Select **Download ZIP** and extract the archive.
3. Open the extracted folder and launch `FelixAutoClicker-v2.exe`, or follow the build instructions in the Source section below.

**Requirements:** Windows with a compatible .NET Framework runtime. If Windows reports a missing runtime, install the required version from Microsoft before launching the app.

## Run

On Windows, open `FelixAutoClicker-v2.exe`. Configure the click settings, choose a hotkey and toggle the tool on or off. Use it only in applications where input automation is permitted. Some games and services block or prohibit automated clicks; do not use it on CubeCraft or other servers that forbid autoclickers.

## Source

`FelixAutoClicker-v2.cs` is the original v2 C# source. It uses Windows Forms and Windows input APIs. The included EXE is the existing v2 build, not a new build from this repository.

If the .NET Framework C# compiler is available on Windows, the source can be compiled from the project directory with:

```bat
csc /target:winexe /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:FelixAutoClicker-v2.exe FelixAutoClicker-v2.cs
```

This repository does not imply compatibility with every application or game.
