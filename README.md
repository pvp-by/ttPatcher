# ttPatcher — TerraTech globalgamemanagers patcher

Disables the pre-launch resolution and display settings window (“TerraTech Configuration”).

**Useful** if you use multiple monitors and all graphics settings are already configured.

## What the program does

1. Opens a file dialog → select `globalgamemanagers` from the TerraTech folder
2. Creates a backup: `globalgamemanagers.bck`
3. Finds the `PlayerSettings` section
4. Sets `displayResolutionDialog = 0`
5. Saves the modified file as `globalgamemanagers.tmp`, then replaces the original
6. After patching, the configuration window no longer appears

**Restore original state**
Delete the patched `globalgamemanagers` and rename `globalgamemanagers.bck` back to `globalgamemanagers`.

## Usage

* Run `ttPatcher.exe`
* Select the `globalgamemanagers` file (usually inside the TerraTech folder)
* Wait for the success message
* Launch the game — the configuration window will no longer appear (Tested on the Steam version of TerraTech on Windows 11)

## Technologies used

* C#
* .NET 10.0-windows
* WinForms (OpenFileDialog, MessageBox)
* AssetsTools.NET (NuGet)
* single-file, self-contained publish
* embedded `classdata.tpk` resource

## Repository contents

* `Program.cs`
* `ttPatcher.csproj`
* `classdata.tpk` (embedded)

## Build

From the repository root run:

```bat
dotnet publish -c Release
```

Output file:

```
bin\Release\net10.0-windows\win-x64\publish\ttPatcher.exe
```
