# Wilds Input Manager · 0.23.0 preview

A community-made controller editor for Monster Hunter Wilds and Ascendance on Windows x64 with .NET Framework 4.8. The two games keep separate settings. The editor can close during play unless you use direct Edge or HID paddle input.

**Upgrading** — Close the game and old manager. Extract and launch the new EXE. Check the game folder and update scripts for each game separately. Item bar controls require the 0.23.0 main script. The framework and direction script are unchanged.

## Sprinting scrolls the item bar

1. Open **Input assists → Radial menu controls → Item bar & radial pages**, or select the dash button on the controller diagram.
2. If Circle / B scrolls right, click **Unbind next item**. To keep scrolling right, set **Next item** to a spare button instead. Check for conflicts with sprinting, the wheel trigger and page selection.
3. Apply and save. Try both orders, opening the wheel while running and starting a sprint with the wheel open. Close the wheel and check menu cancel.
4. Select **Game default** to revert a single action. **Defaults** on this page clears only these eight overrides. Apply and save again.

The two item directions, two ammo/coating directions and four radial pages are shared across weapons in this game profile. Direct controls outside the wheel stay native. Your in-game control type matters. Type 1 hints are examples. In-game prompts may still show the original button. A Wilds test confirmed blocking right scroll while retaining left scroll and menu cancel. Other bindings, layouts and Ascendance still need live testing.

## Controller works in the game but the editor shows no input

Open **Input source** in the controller editor or diagnostics. Leave it on Automatic and press a face button. If several controllers are connected, pick a source and check the displayed button, then apply. This local preference only affects the editor. It is separate from the icon layout and shared profiles.

For Steam Controller (2026), use Xbox icons (Type 1). Keep Steam running with Steam Input enabled and a plain Gamepad layout for the game. Try the direct Steam Controller source or XInput. If a receiver is detected without input, wake the controller or try USB. You can still edit and save using the mouse. Native Steam hardware is awaiting confirmation. Touch surfaces, grip buttons and gyro are outside this preview.

## 0.22.0 preview controls

**Radial menu chord** — Open **Input assists → Radial menu controls → Radial menu chord**. Choose two or three triggers, apply and save. Hold all triggers to open, release any to close. This defaults to both weapon states. Keep the original wheel key out of the chord and use Radial Menu as the only output. The original single-button mode remains available. Keep original input sends both actions. Even with this option off, the first button can act before the chord is complete.

**Unbound** — Use the action list to clear or restore individual bindings such as Call Seikret and Reset Camera. Other actions on the same button remain intact. Confirm, cancel, radial menu, map and the paired skip binding keep their inputs. Common and weapon-specific bindings remain independent.

**Hold to dash** — Off by default. Open **Input assists → Hold to dash**. Choose a button such as B or Circle to bind evade, crouch and dash together in the selected scope. Check the three changes before applying. Leave the selector at “—” to use existing shared bindings. The switch and threshold apply to this game's layout, only where dash and evade share a button. Release before 180 ms (adjustable from 100 to 400 ms) to evade or, if crouch shares the button, crouch at rest. The game decides which is available. Holding starts a dash without an evade on release. Dive grace pauses while shared-button timing is active. Switching off keeps the assignments. Rebind dash separately to split them again. No forced or double-tap dive.

**Paddles** — Choose **Manage shortcuts → Learn paddle**. With the manager in focus, press just one paddle, review the trigger and choose an output, weapon and stance. Apply and save. New mappings default to weapon drawn. A paddle can stand alone or join a chord.

- DualSense Edge exposes Edge ◀ and Edge ▶ when full USB or enhanced Bluetooth reports are available. Try USB first. Remove duplicate face-button outputs in your hardware profile if possible.
- Other pads can expose separate HID buttons 13–128. Learned bindings identify a vendor, model and button number. Identical models share them. Learn again after changing models. For direct Edge and HID input, leave the manager running with the correct game selected. You may minimize it. Only the foreground game receives the signal.
- A paddle that only duplicates A or B is indistinguishable from that button. If the device utility supports keyboard output, map it to an unused key from F13 to F24. Select that key manually as the trigger. This option works with the editor closed. Avoid assigning an in-game keyboard action to the same key.

These preview features have been tested offline. Try the training area first. Hardware, drivers, icons and in-game behavior still need verification.

1. Extract the archive to a writable folder. Start **WildsInputManager.exe** and choose your controller. Match the numbered icon style in the game. Clear external button swaps first.
2. Select **Wilds** or **Ascendance**. Open **Manage game** and check the installation path. If needed, locate the correct MonsterHunterWilds.exe. Close the game before installing anything.
3. If you already have a working REFramework, you can keep it. If it is missing, click **Install framework**. Leave the scripts option checked to install the bundled unofficial 01240 build and the scripts together. Verify the game folder before confirming. See [Third-party.md](Third-party.md) for the tested builds, license and checksum.
4. Click **Install scripts** or **Update scripts** if offered. The editor installs missing files and backs up changed scripts before replacing them. It keeps your framework, saved profiles and unsaved edits. Pick a preset, review any conflicts and save. Launch the game through Steam.
5. **?** reopens the guide. The first five steps cover game selection, controller choice, installation status, a hands-on binding and conflict check, and saving. Try the button used by your second attack in step 4. Practice never changes your layout. Exit the guide to make and save real edits. The first screen links to unbinding, paddles, radial menu chords and an interactive hold-to-dash demo. Back returns to the first screen after a jump. **Original** and **Example** are editable button presets. Common presets also set the radial menu mode. They retain your hold threshold, dive grace, combo buffer, shortcuts and turn settings.

   In **Example**, the right bumper and top face button are your standard attacks. Use the left bumper to sprint and **D-pad Up** to call your Seikret. On PlayStation, press **SHARE** once to open the wheel and again to close it. Press the touch pad for the map. On Xbox and Switch Pro, tap **View**, **Back** or **−** to toggle the wheel. Hold for one second to open the map. Existing profiles and saved presets keep their mode. To change just the mode, use **Input assists → Radial menu controls**.

6. **Recommended** opens first. Choose moves yourself or check **More moves**. Recommendations use game parameters and any comparable training records. Nothing is selected by default. Each edition uses its own actions. Hidden transitions stay inactive even with an old profile.
7. **Dive grace** is off by default. With your weapon sheathed, sprint away from the monster. Keep the stick in that direction while sliding from Sprint to Evade. Evading no longer ends the hold early. Releasing Sprint without evading can still delay stopping. Start with 120 ms and adjust between 30 and 500 ms in 10 ms steps. At 500 ms, stopping may take an extra half second. Older scripts reject values above 250 ms. The game checks whether a dive is possible. Dive grace has been observed in Ascendance. The extra turn stages have offline tests only.

## Hold to repeat and mouse controls

Open **Input assists**, choose individual actions, leave **Enable remapping** on and click **Save layout**. All three options start off, including on existing layouts.

- **Standard attack** — With your weapon drawn, hold either normal attack to keep trying as the game allows. Holding special attack or guard suspends this. Try it in training first, as it may affect charged moves and follow-ups.
- **Use item** — If pressing the item button sheathes your weapon, keep holding it to use the selected item once sheathed. Release when use starts to avoid consuming more items.
- **Gather / carve** — With your weapon sheathed, hold gather as you approach materials. This does not repeat dialogue confirmation or facility actions.

Release to stop retrying. Retries pause while riding a Seikret, using the radial menu or when inputs are sealed. The game decides when actions are available. No animation cancels. Inspired by Better Input Detection for World, implemented independently. No World plugin needed. Tested in offline simulations for both games. In-game timing still needs confirmation.

**Playing with mouse and keyboard?** Keep your in-game bindings. Open **Directional Control**, select moves and save. Aim with the mouse in Focus Mode and hold WASD as you start a selected move to steer it. Release movement or reach your chosen handoff point to return control to the reticle. If you rebound movement, use those keys instead. Pad remapping and shortcuts are controller-only. Hold to repeat uses merged action inputs and can also be tried with mouse and keyboard.

## Optional training diagnostics

For optional troubleshooting, open **? → Diagnostics**, check **Record training turns locally**, close Diagnostics and save. In training, keep a weapon equipped for a few seconds to read known fields without performing each move. In the training area, use the same starting pose and stick direction for normal play, Focus without correction and Focus with correction. Keep the camera steady. Foresight Slash uses reverse displacement and an estimated change of travel direction to separate the backstep and return. The two phases need in-game validation.

The script stores reached angles locally in WildsInputManager.moves.json and the latest 24 attempts per action from this session in WildsInputManager.turn-samples.json under reframework/data. Incomplete attempts help identify possible limits. A turn can also come from animation or camera movement. Stop recording and save before comparing files. Names for stages without an official Chinese label are descriptive translations.

## Compare attack pairs

Enable **Log attack pairs locally** in **Input assists** and save with attack buffering off. In training, draw your weapon and center the stick. Press each standard attack separately once, then press both together three to five times by hand. Alternate which button leads. Wait for the character to return to idle between attempts.

Keep logging on and repeat after saving at 40 ms and 85 ms. Wait for the game to confirm each change. After the last attack, wait two seconds, disable logging and save. Leave buffering at your preferred setting.

The local file reframework/data/WildsInputManager.combo.json keeps up to 48 attack-pair trials from this session. Ascendance also keeps up to 56 training samples with weapon inputs, guide data including the separate Boost prompt when available, and subsequent actions. Different attack buttons pressed within 200 ms are grouped for analysis. The recorder follows action changes for up to 850 ms unless another trial or context change interrupts it. Those limits do not change the input window. A new recording session replaces the file once it observes an attack. Exported profiles leave logging disabled.

The recorder distinguishes sampled button spacing, buffer delay, merged commands and observed moves. Native timers are read only when available. Same-frame input alone cannot confirm a move. This build also corrects rounding at the exact buffer deadline to avoid waiting one extra frame.

## Compare dive inputs

Under **Input assists**, enable **Log dive tests locally**. Start with dive grace off and save. With the weapon sheathed, run away from a monster. Evade once while holding Sprint to establish a reference. Then release Sprint about 300 ms before Evade. Enable grace, set it to 500 ms, save and repeat the release test. Leave logging on throughout. Wait two seconds, turn logging off and save.

The game keeps the last 96 events of the current recording session in `reframework/data/WildsInputManager.dive.json`. A new session with recorded input replaces the file. Each game has its own local log. Switching grace off preserves the comparison. Logged input, command and action signals help distinguish a simulated hold from the resulting move. Missing fields are unknown. Results may vary by scene and timing.

## Radial menu controls

Open **Input assists → Radial menu controls**. The trigger follows the selected weapon or common layout. The mode and threshold apply to all weapons.

- **Hold** opens the wheel until you release the button. Profiles without a saved mode use this setting.
- **Toggle** opens on one press and closes on the next. Use a separate map button.
- **Tap / hold** opens the map when you release a short tap. Hold for 180 ms to open the wheel and release to close. Adjust from 100 to 500 ms in 10 ms steps. This is the previous Xbox and Switch Pro example.
- **Tap for wheel, hold for map** toggles the wheel on a short tap. Release before the threshold to open the wheel. Press again to close. Holding from a closed wheel opens the map without opening the wheel first. Holding from an open wheel closes it first. The default is 1000 ms, adjustable from 500 to 1500 ms in 50 ms steps. Each timed mode remembers its own threshold.

The panel explains what the selected button does. When it offers **Use suggested buttons**, review each change from left to right. The button disappears when the bindings match. It keeps your hold threshold. Choose **Cancel** to discard the preview or **Apply** and save to keep it. Weapon overrides still take precedence. Test right-stick selection, face buttons and the D-pad in your preferred in-game layout. The new modes have only been tested offline.

## Change bindings while playing

Once the scripts are installed, launch the game. While playing, choose the running game, make a change and save. Return to the game if it pauses in the background. The editor confirms the change after both scripts reply. Startup and scene transitions can delay confirmation.

Saving updates the current layout, weapon overrides and turn settings. In Focus, attacks normally follow the reticle. For a checked move, tilt the left stick at the start to choose a direction. Neutral input keeps reticle control. Choose Start only, First half, Most of it or Whole move for the duration. The next move uses its own setting. To restore native input and suspend turn correction, disable the mod in the editor and save. Exporting a profile alone won't change the game. If the game reports an error, correct the layout and save again. The previous file is available as `WildsInputManager.json.bak` in the game's `reframework/data` folder.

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

With your weapon drawn on foot, hold normal attack 1 or 2 and press the other before the wait ends. The script submits both presses together in either order. Simultaneous presses pass through immediately. A single press waits for release or timeout, rounded to a game frame. Lower the value if single attacks feel slow. Raise it if the two attacks still come out separately. An earlier build was tested with Long Sword Fade Slash at 85 ms in Ascendance.

Holding Special Attack / Guard or Focus Strike skips the wait. If the first press disappears during input merging, the script can temporarily restore it while the game evaluates commands that frame. This requires both physical buttons to remain down, a new second press within the window and no release of the first button. Logging is optional. These changes have offline coverage only.

Only these two controller actions are buffered. Other moves that use either input may also feel different. The feature does not buffer a third button, interrupt moves, or bypass the game's action requirements. It leaves the menu and keyboard tables alone. It pauses while riding a Seikret or holding the radial menu button.

## Shared buttons

Actions that already share an input by default can move together. Hover over an action to check its original pairings. In Ascendance, a newly shared button between a Boost action and a regular action can depend on the game state. The Charge Blade guard warning flags a shared Attack 1 and Boost action button. Other conditional notes are informational. For a new conflict in the same context, you can still choose to keep the bindings.

**Actions with the same default button**　The controller view shows the original button under each action. After a change, review the suggestion at the bottom. Sprint, Focus Strike and Boost action are suggested together if still on their default button. Other contexts and customized bindings start unchecked. Review new conflicts before confirming or dismiss the suggestion to keep just your edit. Common edits preserve weapon overrides.

**Ascendance Boost controls**　The original R1 input is **Boost action** (keyboard Z). Press L3 + R3 together to **Activate Boost** (keyboard G). Edit the two stick buttons on the same row. The built-in example moves Boost action to L1 (Xbox LB, Switch L), keeps Attack 1 on R1 (RB, R) and preserves the two stick buttons.

**Keep your existing layout**　Under **Boost**, if Attack 1 and Boost action share R1 while Sprint and Focus Strike share L1, choose **Set Boost action to L1** and save. Select Charge Blade first to limit this edit to one weapon. In training, hold R2 in sword mode and compare the two prompts with the moves on R1 and L1. The in-game icons still need verification.

## Recovery

With the game closed, use **Restore previous framework** if the manager backed up an earlier file. Backups and SHA-256 sidecars are under `reframework/data/WildsInputManager.backups/REFramework-<Steam app ID>/`. If there was no previous framework, move the installed dinput8.dll out of the game folder to remove it. Other mods may require it.

To disable only this mod, move WildsInputManager.lua and WildsDirection.lua out of `reframework/autorun`. Keep your JSON profiles. Do not delete the whole reframework folder.

The program is unsigned. Testing covered specific game builds. Game updates, other plugins and controller drivers can change behavior.
