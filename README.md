# 7 Days to Die - DisplayLocation Mod

This mod displays your current in-game coordinates (N/S, E/W, Height) directly below the topmost UI bar in 7 Days to Die, using the same font and style as the vanilla UI. It is designed for Alpha 21+ and uses Harmony for runtime patching.

## Features
- Shows your real-time coordinates in the HUD: `N:123 E:456 H:78`
- Automatically updates as you move
- Seamless integration with the vanilla UI

## Installation

### 1. Download
- Download the latest release ZIP from the [GitHub Releases page](https://github.com/jbaxter91/7dtd-DisplayLocation/releases).

### 2. Extract
- Extract the contents of the ZIP file. You should see a folder named `DisplayLocation` containing:
  - `DisplayLocation.dll`
  - `config.xml`
  - `ModInfo.xml`

### 3. Copy to Mods Folder
- Navigate to your 7 Days to Die installation directory. Example:
  - `C:\Program Files (x86)\Steam\steamapps\common\7 Days To Die\Mods`
- If the `Mods` folder does not exist, create it.
- Copy the entire `DisplayLocation` folder (not just the DLL) into the `Mods` directory.
  - Final path should look like: `...\7 Days To Die\Mods\DisplayLocation\DisplayLocation.dll`

### 4. Requirements
- [Harmony](https://github.com/pardeike/Harmony) must be installed. Most modded servers already include it. If not, download and install the `0Harmony.dll` into your `Mods` folder as per its instructions.

### 5. Launch the Game
- Start 7 Days to Die. The coordinates should now appear below the top UI bar in-game.

## Troubleshooting
- If you do not see the coordinates:
  - Double-check the folder structure (the DLL must be in `Mods/DisplayLocation/`)
  - Ensure Harmony is installed and loaded
  - Check your game log for errors related to the mod
- For multiplayer, all clients must have the mod installed for the UI to appear.

## Building from Source
1. Clone this repository.
2. Open the solution in Visual Studio or build with:
   ```
   dotnet build -c Release
   ```
3. Copy the resulting `DisplayLocation.dll` from `bin/Release/net48/` to your mod folder as above.

## Credits
- Mod by jbaxter91
- Powered by Harmony

## License
MIT

## Console Commands

The mod provides a set of in-game console commands for customizing the coordinate overlay. Open the in-game console (press F1) and use the following commands:

| Command | Description | Example |
|---------|-------------|---------|
| `dl` | Shows current settings and usage help | `dl` |
| `dl show` | Shows current settings | `dl show` |
| `dl set displayxy on|off` | Show/hide the X/Y (N/E/S/W) coordinates | `dl set displayxy on` |
| `dl set displayheight on|off` | Show/hide the height (H) value | `dl set displayheight off` |
| `dl set movex <int>` | Move the overlay horizontally (pixels) | `dl set movex 50` |
| `dl set movey <int>` | Move the overlay vertically (pixels) | `dl set movey -20` |
| `dl set fontcolor #RRGGBB` or `#RRGGBBAA` | Set the font color (hex) | `dl set fontcolor #FFAA00` |
| `dl set fontsize <1-40>` | Set the font size | `dl set fontsize 32` |

- All changes are saved automatically to `config.xml` in the mod folder.
- Use `dl` or `dl show` to review your current settings at any time.
