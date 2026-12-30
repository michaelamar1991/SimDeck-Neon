# SimDeck Neon

Turn a tablet into a SimHub button box for **Assetto Corsa**, **Assetto Corsa EVO** and **Automobilista 2**. Both layouts follow the game selected in SimHub. Tap a game tab to preview its controls until the next game switch.

| Landscape ? 1280 ? 800 | Portrait ? 800 ? 1280 |
| --- | --- |
| [Download landscape](https://github.com/michaelamar1991/SimDeck-Neon/raw/refs/heads/main/SimDeckNeonEN.simhubdash) | [Download portrait](https://github.com/michaelamar1991/SimDeck-Neon/raw/refs/heads/main/SimDeckNeonENVertical.simhubdash) |
| <img src="SimDeckNeonEN/SimDeckNeonEN.djson.png" width="460" alt="Landscape layout"> | <img src="SimDeckNeonENVertical/SimDeckNeonENVertical.djson.png" width="190" alt="Portrait layout"> |

## Set up the button box

1. Back up your SimHub templates, extensions, keyboard mappings and game controls. Import either or both `.simhubdash` files with SimHub on Windows. To install manually, copy the corresponding source folder into SimHub's `DashTemplates` folder.
2. Copy [SimDeckState.js](SimDeckNeonEN/JavascriptExtensions/SimDeckState.js) into the global `JavascriptExtensions` folder in your SimHub installation. Both layouts use the same script.
3. Set up the keyboard mappings. [Bindings.md](Bindings.md) lists every control, including three optional EVO actions that use the helper below. The dashboard import alone does not configure these mappings.
4. Restart SimHub. In Dash Studio, open **SimDeck Neon (EN)** or **SimDeck Neon (EN) Vertical** on your tablet using the address SimHub displays. Select the matching game and test in a practice session.

### Keyboard mappings

Use a US English keyboard layout with Num Lock on. Assign the keys in the [control tables](Bindings.md) inside each game. Check existing shortcuts before binding. Keep your wheel and pedal assignments.

In SimHub Keyboard Emulation, tap the corresponding tablet button as the input and assign the listed key. Both layouts share the same events. The [SimDeck mapping file](mappings/KeyboardEmulatorPluginSettings.json) contains the 94 keyboard entries in SimHub's JSON format.

For a file-based setup, exit SimHub and back up `PluginsData/Common/KeyboardEmulatorPluginSettings.json`. Merge the entries from the supplied `Mappings` array into the local array, keeping unrelated mappings and replacing any matching SimDeck triggers only once. Check the JSON before restarting. Replacing the entire file would remove other controls.

### Optional EVO helper

The two FOV buttons and Return Pits use SimHub ShellMacros. The helper targets **English EVO menus at 3440 ? 1440**. This is the PC game window size, independent of the tablet resolution.

1. Review [EvoControl.cs](EVO%20Controls/EvoControl.cs) and [Build.ps1](EVO%20Controls/Build.ps1). The build uses 64-bit Windows, the .NET Framework compiler and Windows OCR with English language support.
2. From the repository root, run `powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File '.\EVO Controls\Build.ps1'` in PowerShell. The build tests menu recognition and the FOV slider.
3. Copy the three generated `.exe` files from `EVO Controls\Build` into SimHub's `ShellMacros` folder and restart SimHub. Keep the filenames unchanged. The dashboard already references each action.

Stop the car or pause before tapping. The helper checks the foreground game and reads small sections of the paused menu locally. It sends keyboard and mouse input to navigate the menu. Select **Apply** in EVO after adjusting FOV. The last result is in `%LOCALAPPDATA%\SimDeckEvoLastAction.txt`.

## Telemetry and customization

TC, ABS and brake bias depend on telemetry available from the car. FOV counts tablet taps locally. A long press, missed input or change outside the dashboard can cause the estimate to drift. Set `DEFAULT_FOV` in the global script to your usual camera values. Reset Seat resets the counter for the active game.

Each template folder contains the Dash Studio definition, metadata, preview, JavaScript and a `.djson.ressources` ZIP archive with 91 PNGs. Open the template in Dash Studio to edit it. To repack manually, ZIP the entire template folder with its folder name at the archive root and use the `.simhubdash` extension.
