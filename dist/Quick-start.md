# Wilds Input Manager · 0.17.1

A community-made controller editor for Monster Hunter Wilds and Ascendance on Windows x64 with .NET Framework 4.8. The two games keep separate settings. The editor does not need to stay open during play.

**Upgrading**　Close the game and editor. Extract the new ZIP and run the new EXE. Select Wilds or Ascendance, click **Update scripts…** at the bottom of the main screen, check the game folder and click **Update scripts**. Repeat for the other game if needed. Skip this step if you see **Scripts installed**. Version 0.17.1 includes the same two scripts and optional framework as 0.17.0. Both are bundled in the EXE for offline setup.

1. Extract the archive to a writable folder. Start **WildsInputManager.exe** and choose your controller. Match the numbered icon style in the game. Clear external button swaps first.
2. Select **Wilds** or **Ascendance**. Open **Manage game** and check the installation path. If needed, locate the correct MonsterHunterWilds.exe. Close the game before installing anything.
3. If you already have a working REFramework, you can keep it. If it is missing, click **Install framework**. Leave the scripts option checked to install the bundled unofficial 01240 build and the scripts together. Verify the game folder before confirming. See [Third-party.md](Third-party.md) for the tested builds, license and checksum.
4. Click **Install scripts** or **Update scripts** if offered. The editor installs missing files and backs up changed scripts before replacing them. It keeps your framework, saved profiles and unsaved edits. Pick a preset, review any conflicts and save. Launch the game through Steam.
5. **?** reopens the guide. The first five steps cover the game, controller, installation, presets and saving. Continue for hands-on practice and advanced options. Practice leaves your settings unchanged. **New** uses the shoulder buttons for attacks. Hold **SHARE** on either PlayStation layout for the radial menu. On controllers without a touch pad, hold the right face button instead. The two editable presets are separate from the profile library.
6. The full list opens first. The 30° filter uses the displayed stage or combo parameter. Neither predicts the maximum initial turn. In Ascendance, use Boost to see all 204 stages. Experimental rows request one native stick turn on entry. Some stages may reject or override it.
7. **Dive grace** is off by default. With your weapon sheathed, sprint away from the monster. Keep the stick in that direction while sliding from Sprint to Evade. Sprint stays held briefly after release even without an evade. Start with 120 ms and adjust between 30 and 250 ms. The game checks whether a dive is possible. Dive grace and the extra turn stages have offline tests only.

## Change bindings while playing

Once the scripts are installed, launch the game. While playing, choose the running game, make a change and save. Return to the game if it pauses in the background. The editor confirms the change after both scripts reply. Startup and scene transitions can delay confirmation.

Saving updates the current layout, weapon overrides and turn settings. Slider changes affect the next move. To restore native input and suspend turn correction, disable the mod in the editor and save. Exporting a profile alone won't change the game. If the game reports an error, correct the layout and save again. The previous file is available as `WildsInputManager.json.bak` in the game's `reframework/data` folder.

## Controller shortcuts and diagnostics

**Pad editor** opens by default. Switch to **Action list** at the top to browse by action. Both views edit the same layout and the app remembers your last view. Bumpers and triggers sit above the diagram in left and right pairs.

By default, press a button or hover over it to inspect its actions. Click it to pin the selection and edit its bindings on the right. Click **Unpin** to resume following input. You can also press up to three buttons together and add a mapping with those triggers. Mouse editing works offline. System controls are decorative. Some drivers combine or hide inputs.

Open **Input assists** for turn correction, the combo input buffer and dive grace.

1. Under the controller diagram, click **Set shortcut** next to **Combo Attack**. The suggested shortcut uses a left stick click to send both normal attacks. The normal attack bindings remain independent. No shortcuts are added until you apply one.
2. Choose a weapon or all weapons, then drawn, sheathed or both. Change the trigger with the selectors or toggle diagram buttons. **Keep original input** also sends the original gameplay action. Otherwise the shortcut suppresses eligible source actions while it matches.
3. Click **Apply**, then save the configuration. Open **Manage shortcuts** to rename, disable or delete rules. Full profiles include shortcuts. Switching button presets preserves them.
4. Select R1 and click **Map a combo to R1**. Pick one to three triggers and up to five simultaneous outputs. Apply and save. On Xbox 360, for example, bind LSB to the physical outputs RB, Y and B. Add RT and LT for five outputs. Update the game scripts first. Earlier preview scripts accept only three outputs. The game decides which actions can execute. Physical outputs include eligible actions currently bound to each button. Named outputs follow the actions across remaps.

Up to 64 rules are supported. Longer triggers take priority, then weapon, state and list order. Only one rule matches at once. Previously pressed buttons can register before a chord completes. Shortcuts never cancel an existing move or run sequences. The game keeps its own action prompts. Test in training first. The new routing has offline coverage only.

Use **Diagnostics** in the guide or game management. Check the selected directory, framework, scripts, saved configuration, game response and conflicts. The report is read-only. After saving, return to the running game before checking for a fresh response. A detected button may have no usable game action. Reassign it or try another button outside menus, mounts and the radial menu.

## Action tabs and combo input

**Main** shows the most frequently edited bindings. All tabs edit the same layout. **Drawn** covers inputs with your weapon out, with a separate group for drawing and sheathing. Dismount and glide are under **Seikret**. **Mount** covers actions while riding a monster. Use **All** for the complete list.

**Combo input buffer** is off by default. Enable it in **Input assists** and save. Start at 40 ms and adjust from 10 to 100 ms in 5 ms steps. This setting is shared by weapons in the selected game and stored in full profiles. Button presets leave it alone.

With your weapon drawn on foot, hold normal attack 1 or 2 and press the other before the wait ends. The pair reaches the game in the same frame, in either order. Simultaneous presses pass through immediately. A single press waits for release or timeout, rounded to a game frame. Lower the value if single attacks feel slow. Raise it if the two attacks still come out separately. A Long Sword Fade Slash was tested at 85 ms in Ascendance.

Only these two controller actions are buffered. Other moves that use either input may also feel different. The feature does not buffer a third button, interrupt moves, or bypass the game's action requirements. It leaves the menu and keyboard tables alone. It pauses while riding a Seikret or holding the radial menu button.

## Shared buttons

Actions that already share an input by default can move together. Hover over an action to check its original pairings. In Ascendance, a newly shared button between a Boost action and a regular action can depend on the game state. These notes are informational. For a new conflict in the same context, you can still choose to keep the bindings.

## Recovery

With the game closed, use **Restore previous framework** if the manager backed up an earlier file. Backups and SHA-256 sidecars are under `reframework/data/WildsInputManager.backups/REFramework-<Steam app ID>/`. If there was no previous framework, move the installed dinput8.dll out of the game folder to remove it. Other mods may require it.

To disable only this mod, move WildsInputManager.lua and WildsDirection.lua out of `reframework/autorun`. Keep your JSON profiles. Do not delete the whole reframework folder.

The program is unsigned. Testing covered specific game builds. Game updates, other plugins and controller drivers can change behavior.
