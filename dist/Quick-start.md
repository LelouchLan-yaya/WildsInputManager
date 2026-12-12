# Wilds Input Manager · 0.16.1

A community-made controller editor for Monster Hunter Wilds and Ascendance on Windows x64 with .NET Framework 4.8. The two games keep separate settings. The editor does not need to stay open during play.

Upgrading from 0.16.0? Close the editor and replace the EXE. Keep your scripts, framework and profiles.

1. Extract the archive to a writable folder. Start **WildsInputManager.exe** and choose your controller. Match the numbered icon style in the game. Clear external button swaps first.
2. Select **Wilds** or **Ascendance**. Open **Manage game** and check the installation path. If needed, locate the correct MonsterHunterWilds.exe. Close the game before installing anything.
3. If you already have a working REFramework, you can keep it. Otherwise, use **Install or repair REFramework 01240** to install the bundled unofficial build. Check the displayed game and confirm. See [Third-party.md](Third-party.md) for the tested builds, license and checksum.
4. Click **Install or update scripts** if offered. The editor installs its two Lua scripts separately. Pick a preset, review any conflicts and save. Launch the game through Steam.
5. **?** reopens the guide. Try a binding in step 7. Stop after step 9 or continue to the buffer and turn demos in steps 13 and 16. Practice leaves your settings unchanged. **New** uses the shoulder buttons for attacks. Hold **SHARE** on either PlayStation layout for the radial menu. On controllers without a touch pad, hold the right face button instead. The two editable presets are separate from the profile library.
6. Only moves with a measured initial turn of at least 30° appear in the recommended list. They are off by default. Use the advanced filter to see all recorded moves. The training option records further observations for the selected game.

## Change bindings while playing

Update both scripts with the game closed, then launch once. While playing, choose the running game, make a change and save. Return to the game if it pauses in the background. The editor confirms the change after both scripts reply. Startup and scene transitions can delay confirmation.

Saving updates the current layout, weapon overrides and turn settings. Slider changes affect the next move. To restore native input and suspend turn correction, disable the mod in the editor and save. Exporting a profile alone won't change the game. If the game reports an error, correct the layout and save again. The previous file is available as `WildsInputManager.json.bak` in the game's `reframework/data` folder.

## Action tabs and combo input

**Main** shows the most frequently edited bindings. All tabs edit the same layout. **Drawn** covers inputs with your weapon out, with a separate group for drawing and sheathing. Dismount and glide are under **Seikret**. **Mount** covers actions while riding a monster. Use **All** for the complete list.

**Combo input buffer** is off by default. Enable it under **Enable remapping** and save. Start at 40 ms and adjust from 10 to 100 ms in 5 ms steps. This setting is shared by weapons in the selected game and stored in full profiles. Button presets leave it alone.

With your weapon drawn on foot, hold normal attack 1 or 2 and press the other before the wait ends. The pair reaches the game in the same frame, in either order. Simultaneous presses pass through immediately. A single press waits for release or timeout, rounded to a game frame. Lower the value if single attacks feel slow. Raise it if the two attacks still come out separately. A Long Sword Fade Slash was tested at 85 ms in Ascendance.

Only these two controller actions are buffered. Other moves that use either input may also feel different. The feature does not buffer a third button, interrupt moves, or bypass the game's action requirements. It leaves the menu and keyboard tables alone. It pauses while riding a Seikret or holding the radial menu button.

## Shared buttons

Actions that already share an input by default can move together. Hover over an action to check its original pairings. In Ascendance, a newly shared button between a Boost action and a regular action can depend on the game state. These notes are informational. For a new conflict in the same context, you can still choose to keep the bindings.

## Recovery

With the game closed, use **Restore previous framework** if the manager backed up an earlier file. Backups and SHA-256 sidecars are under `reframework/data/WildsInputManager.backups/REFramework-<Steam app ID>/`. If there was no previous framework, move the installed dinput8.dll out of the game folder to remove it. Other mods may require it.

To disable only this mod, move WildsInputManager.lua and WildsDirection.lua out of `reframework/autorun`. Keep your JSON profiles. Do not delete the whole reframework folder.

The program is unsigned. Testing covered specific game builds. Game updates, other plugins and controller drivers can change behavior.
