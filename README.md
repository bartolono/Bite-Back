<p align="center">
  <img src="Assets/_Game/Prototype/Resources/BiteBackCredits/WSBMeritoLogo.png" alt="Uniwersytety WSB Merito" width="520">
</p>

# Bite Back - Unity Android Game

This is my Unity game project created as part of my studies at WSB Merito University.

**Bite Back** is a low-poly, isometric zombie survival shooter for Android. Explore a procedurally generated city, survive increasingly difficult hordes and earn money to unlock and upgrade weapons.

The project is still in development. The latest update is **0.10.2**.

## List of contents

1. [About the game](#about-the-game)
2. [Controls](#controls)
3. [Running the project](#running-the-project)
4. [Repository structure](#repository-structure)
5. [Assets and credits](#assets-and-credits)

## About the game

- Endless, procedurally generated city with streamed districts, residential streets, parks and gardens.
- Narrow streets, bends, dead ends and fenced properties with one, two or three accessible entrances.
- Canals with animated water, concrete bridges, bank-side roads and parks. Some bridges have angled wrecks while retaining a continuous passage.
- Chamfered sidewalk corners and gradual transitions between main streets, residential lanes and bridge approaches.
- Denser parking on main and residential streets, with up to nine parked cars per district.
- Angled wreck barricades at closed ends and on selected through streets. Through-street blockades have approaches from both sides and an alternative route around them.
- Charred vehicles, flames and smoke on wrecks and selected building roofs. Fire is decorative and does not deal damage.
- Zombies navigate around vehicles, take detours around barricades and use garden entrances.
- Buildings keep consistent proportions; player and zombie silhouettes remain visible behind walls.
- Manual aiming or automatic firing, selected before each run.
- Health bar with a numeric value, disabled empty-grenade button, animated reload progress and an icon-only pause control.
- A top-edge horde bar fills during the countdown and drains during the horde, using the actual changing phase durations.
- Main menu with the Bite Back logo, a fresh city on each return from a run, a moving camera and eight cosmetic wandering zombies. Play opens the armory before mode selection.
- Imported zombie walking and weapon reload animations. Zombies use the original procedural attack by default; the imported attack remains an optional comparison.
- Growing hordes with regular zombies, sprinters and brutes.
- Increasing pressure in long runs, with offscreen arrivals that gradually favor the direction of travel.
- Blaster, shotgun and rifle, with permanent upgrades that continue beyond level five. Costs rise and later stat gains gradually diminish.
- Healing, temporary damage boosts and grenade pickups.
- Score based on kills, combos, survival time and maximum distance from the starting point.
- Every 100 points converts into 1 in-game dollar at the end of a run.
- Unity Ads: optional rewarded ads to double the run reward and interstitials between runs.
- Google Play purchases for in-game currency and removal of forced ads; optional rewarded ads remain available.
- English and Polish support, with automatic Polish selection on Polish-language devices and manual language selection in settings.
- Cinematic suspense music for menu and gameplay, defeat music, horde warnings and nearby zombie groans.
- Refreshed pistol, shotgun, rifle and grenade sounds; independent master, music and SFX volume controls.
- Barlow Semi Condensed typography with Polish characters, real bold headings and updated credits.
- Local progression, settings and a credits screen.

Further balancing, mobile optimization, animation and interface polish are planned. The project is intended for university assessment and is available to invited testers through Google Play closed testing.

## Controls

| Action | Android | Unity Editor / keyboard and mouse |
| --- | --- | --- |
| Move | Left joystick | WASD |
| Aim and fire manually | Right joystick | Mouse and left mouse button |
| Automatic fire | Select automatic mode before a run | Select automatic mode before a run |
| Reload | Reload button | R |
| Throw a grenade | Grenade button | G |
| Pause / return | Pause or Back button in the interface | Esc |

Automatic mode handles targeting, firing and reloading. The player still controls movement and grenades.

## Running the project

The project uses **Unity 6000.6.7f1**, **C#**, **Universal Render Pipeline**, **Input System**, **Unity Ads** and **Unity IAP**.

1. Clone the repository with **Git LFS** enabled so model and texture files are downloaded correctly.
2. Open the project in Unity **6000.6.7f1** through Unity Hub.
3. Open `Assets/_Game/Prototype/Scenes/Prototype.unity`.
4. Enter Play Mode to test the game in the editor.

To build for Android, install Android Build Support with the Android SDK, NDK and OpenJDK for this Unity version. Use **File > Build Profiles** and the existing Android profile. Choose APK or AAB there; the editor helpers do not change the application identifier, signing key, build format, version or Android Bundle Version Code.

Advertising IDs are stored in a local `BiteBackAdsSettings` asset excluded from version control. **Bite Back > Settings > Ads** opens it, or creates an empty local configuration with test mode enabled if it is missing. Existing IDs and choices are preserved. Gameplay remains available without configured ads.

Car models use the FBX files from Kenney Car Kit in `Assets/Models/Cars`, with their texture at `Assets/Models/Cars/Textures/colormap.png`. **Bite Back > Settings > Traffic** opens the saved configuration. **Bite Back > Assets > Fill Missing Car References** can restore missing model/material references explicitly; it is not run on script reload. Start a new run to apply changes.

Car dimensions are measured from the uniformly scaled models. Angled cars use rotated collision footprints shared by the rendered colliders and zombie navigation. Zombies only spawn in districts whose obstacles have finished loading, and car placement leaves garden entrances accessible. Vehicles are stationary scenery and obstacles.

Ambient fire uses the existing combat particle material. **Bite Back > Settings > Fire** opens the saved settings. **Bite Back > Assets > Bake Missing Roof Anchors** measures newly added building models in the editor and preserves existing anchors and effect settings. Roof anchors are saved with their model references; the Android build does not need readable meshes or additional mesh colliders. The bake only runs when requested.

Fire and smoke share one particle system, capped at 256 particles. By default, only the twelve nearest fire sites within 42 metres emit particles, with at most two burning roofs per district. These limits are configurable in `BiteBackFireSettings`. There are no additional dynamic lights or fire-damage mechanics. Device frame rate still needs profiling.

**Bite Back > Settings > Weapons and Economy** opens `Assets/_Game/Prototype/Resources/BiteBackWeaponUpgradeSettings.asset`. Weapon unlock prices are in **Settings > Gameplay**. These shortcuts select the saved assets; they do not invoke the old economy setup command.

| Weapon | Unlock price | Upgrade 1 | Upgrade 2 | Upgrade 3 | Upgrade 4 | Upgrade 5 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Blaster | Free | 60 | 90 | 135 | 200 | 300 |
| Shotgun | 300 | 90 | 135 | 200 | 300 | 450 |
| Rifle | 750 | 120 | 180 | 270 | 400 | 600 |

All prices above are in-game dollars. Beyond level five, costs grow from the fifth price using configurable linear and quadratic factors, rounded up to five dollars. With the defaults, blaster upgrades to levels 6, 10 and 20 cost 370, 825 and 3,225 dollars. There is no gameplay level cap; integer storage boundaries are guarded against overflow. The first five levels retain their previous bonuses. Further damage gains diminish, while reload time cannot fall below 40% of its base value. Existing wallets, unlocked weapons, upgrade levels, purchase records and rewarded-ad claims remain valid. The conversion of 100 points to one dollar and optional doubled run rewards are unchanged.

**Bite Back > Settings > Run Balance** opens `Assets/_Game/Prototype/Resources/BiteBackRunBalanceSettings.asset`. **Settings > Zombie Types** opens the special-enemy configuration. This editor cleanup retains the existing opening, horde schedule, weapon stats and zombie pool size.

After the final difficulty stage (10 minutes by default, with the existing bounded distance contribution), newly spawned enemies gain additional health and reinforcement intervals gradually shorten. Defaults add 4% of the final-stage base health and 2% of its base reinforcement rate per extra minute. Type and horde modifiers still apply. Existing enemies keep their spawn-time stats.

From minutes 2 to 8, the chance of favoring an arrival ahead of the player's actual movement rises from 0% to 60%. Candidates still require a reachable free location 16–35 units away and outside the camera view. The search has eight bounded attempts and retains a safe fallback when no preferred candidate is available. While this pressure is active, offscreen living zombies more than 40 units behind a moving player can return to the existing pool without awarding kills or loot. Normal distant cleanup remains in place. Standing still or aiming a gun backwards does not create a false movement direction.

**Bite Back > Settings > Bridges** opens `Assets/_Game/Prototype/Resources/BiteBackBridgeSettings.asset`. Canals can be disabled, spaced every 4–10 districts (five, or 300 metres, by default), and configured to have wrecks on 0–100% of bridges (55% by default). Changes apply on the next run. Without configured cars, bridges remain available with empty decks.

A run's seed determines canal orientation, strip offset and crossing positions. Version **0.9.1** removes the forced canal and fixed crossing in the starting district: water may be nearby or several districts away, depending on the new map. The player still starts on dry land. The strip spacing remains configurable; revisiting a streamed district preserves its water and bridge geometry. Each 60-metre canal segment has one crossing in one of three positions, connected to roads along both banks. A 15-metre waterway sits below street level, while the 10-metre bridge deck stays level with the roads. Continuous concrete parapets prevent entry into water. The layout, visible barriers, colliders and zombie navigation share the same dimensions, including at negative-coordinate chunk seams.

In Unity Play Mode, **Bite Back > Diagnostics > Locate Nearest Bridge** frames the nearest loaded bridge in the **Scene** view and logs its world coordinates. It leaves the player in place and reports missing, disabled or unfinished generation instead of displaying a fabricated preview. **Settings > Bridges** exposes the Enabled In Game option.

Barricaded bridges have one or two stationary cars angled 20–26 degrees, placed on the same side with a continuous opposite lane and a 1.5-metre shoulder by the parapet. One wreck can use the existing decorative fire system. Water and bridge surfaces join the district's existing mesh; no reflection cameras, dynamic water simulation or additional per-frame updates are introduced. The nine-district streaming window is unchanged. Zombie routing also avoids repeatedly selecting a point behind an angled obstacle when the actor occupies the free part of an obstructed navigation cell.

Version **0.7.9** replaces square curb protrusions with chamfered corners and uses matching asphalt widths on both sides of each road-tile boundary. Main and residential streets meet gradually, including across negative-coordinate district seams. Each bridge approach tapers from the street width to the wider deck over two metres. These are surface changes; bridge colliders, navigation and wreck clearances retain their existing dimensions.

Canal water uses a shared opaque URP shader with gently moving ripple bands. The pattern uses world coordinates and a common time source, so adjoining or reloaded canal segments do not restart their own animation. Flow follows the canal axis. Water remains below street level and is not walkable. The shader requires no textures, reflection cameras, transparent sorting or CPU animation loop. Missing or unsupported water materials retain the existing static-color fallback.

**Bite Back > Settings > Water** opens `Assets/_Game/Prototype/Resources/BiteBackWater/Water.mat`. Adjust **Flow speed** (default 0.65; zero stops the motion), **Ripple density** (0.75), **Ripple strength** (0.55), **Water color** and **Ripple color**, then start a new run. The world clones this material once, shares it among districts and releases the clone on teardown. The asset references its shader directly so the Android build includes it. Device frame rate and shader compilation still need verification in Unity/Android.

For Google Play closed tests, build a signed Android App Bundle (AAB) using the existing app identifier and upload key. Every uploaded build needs a higher Android Bundle Version Code. Manage Version and Android Bundle Version Code through **Bite Back > Settings > Player Settings**. This cleanup leaves both values unchanged and removes the historical automatic version migrations. Real purchases and ads require their respective local/store configuration and device testing.

Version **0.8.1** uses the in-place `Zombie@Walk01` clip for zombie movement and restores the original procedural attack by default. Only the zombie moving state is replaced: the standing pose, player locomotion and gameplay movement remain unchanged. Playback follows actual horizontal movement, with a 0.5–3x visual cap and compensation for the existing runner/brute Animator speed. **Zombie Walk Reference Speed** adjusts step cadence without altering pursuit speed. Use **Bite Back > Settings > Imported Animations** for preferences. If source animation assets change, rebuild their local copies through **Assets > Rebuild Imported Animations**, then restart Play Mode.

Version **0.8.0** can use locally imported **Human Soldier Animations FREE** and **Zombie Monster Animations FREE** by Kevin Iglesias. Import the original packages, including their model/avatar dependencies, and run **Bite Back > Assets > Rebuild Imported Animations** outside Play Mode. Start a new run afterward. The command creates local copies of the character controller and selected clips; it preserves the original locomotion controller and imported assets. Repeat it after repairing the character rig or changing the base controller.

The selected settings asset has independent **Player Reload** and **Zombie Attack** switches. Disable either to compare with the existing procedural pose. Pistol, shotgun and rifle use different reload clips. Movement remains on the base animation layer, and the gun follows the animated right hand during reload. The clip follows the weapon's actual reload timer, including upgrades. A configurable **Zombie Contact Time** marker maps the visible swing to the existing damage moment; changing it does not change hit timing, range or damage. Pause, death, end of run and pooled reuse retain their existing gameplay behavior.

The packages and generated animation assets are excluded from Git. A fresh clone runs with procedural animations until they are imported and configured locally. This integration is a visual trial: .NET checks cover timing and adapter behavior, but Humanoid retargeting and blending must still be checked in Unity and on Android. See [the installation and comparison guide](Delivery/ImportedAnimations/INSTALL_PL.md).

## Repository structure

| Directory | Contents |
| --- | --- |
| `Assets/_Game/Prototype` | Gameplay scripts, editor setup tools, scenes and configuration assets |
| `Assets/Models` | Character, city, road, weapon and vehicle models |
| `Assets/UI` | Imported interface assets |
| `Packages` | Unity package dependencies |
| `ProjectSettings` | Unity project settings |
| `Tests/Economy` | Unlimited progression, prices, old saves, file persistence, economy migration and version checks |
| `Tests/Shop` | Purchase delivery, receipt replay, save failures and billing adapter regression checks |
| `Tests/Balance` | Long-run progression, pool budgets, directional arrivals, migration and version checks |
| `Tests/Bridges` | Canal continuity, two-way pursuit, wreck clearances, existing-city navigation, mesh/collider alignment, streaming, sidewalk geometry, water material lifecycle and editor setup checks |
| `Tests/HudMenu` | HUD state, real player reload timers, horde schedule oracle, fresh-menu world lifecycle, cosmetic walker placement, blocked menu updates, animation regression and version checks using Unity API doubles |
| `Tests/ImportedAnimations` | Reload and attack timing, cancellation, pause, pooled reuse, weapon attachment, procedural fallback, editor setup and version checks |

The C# checks run with .NET 8. Editor and billing integration checks use API test doubles; they do not replace Play Mode, Android builds or device performance checks.

## Assets and credits

Version **0.8.2** expands the in-game credits with Kevin Iglesias, the names of the two animation packs and a link to the creator’s website. The new heading and button are localized in Polish and English. Existing author, repository, university and Kenney credits remain available.

Game assets by [Kenney](https://kenney.nl/assets):

- [Animated Characters Survivors](https://kenney.nl/assets/animated-characters-survivors)
- [City Kit Suburban](https://kenney.nl/assets/city-kit-suburban)
- [City Kit Commercial](https://kenney.nl/assets/city-kit-commercial)
- [City Kit Industrial](https://kenney.nl/assets/city-kit-industrial)
- [City Kit Roads](https://kenney.nl/assets/city-kit-roads)
- [Car Kit](https://kenney-assets.itch.io/car-kit)
- [Blaster Kit](https://kenney.nl/assets/blaster-kit)
- [Mobile Controls](https://kenney.nl/assets/mobile-controls)
- [Fantasy UI Borders](https://kenney.nl/assets/fantasy-ui-borders)

The listed Kenney asset packs use the CC0 license. The WSB Merito logo comes from the university's [official press centre](https://centrumprasowe.merito.pl/presskits/logo).

Optional animations by **Kevin Iglesias**: [Human Soldier Animations FREE](https://kevdev.itch.io/human-soldier-animations-free) and [Zombie Monster Animations FREE](https://assetstore.unity.com/packages/3d/characters/humanoids/fantasy/zombie-monster-animations-free-259680). Obtain and import these packages separately under their applicable license. The repository and update ZIP contain integration code, not the author's animation source files. See the [publisher's license information](https://www.keviniglesias.com/#license).

**Author:** [Bartosz Gmurkowski](https://github.com/bartolono)

## HUD and menu (0.9.2)

The HUD uses the existing player health and reload timer. The grenade control grays out and stops accepting presses at zero, then becomes available immediately after a pickup. The reload button fills from gray to teal and displays the remaining seconds. The health bar includes its numeric value and turns amber/red at half/quarter health. The pause control uses two vertical bars.

The thin top bar fills towards the next horde, turns red on arrival and drains for the duration of that horde. The director supplies the actual interval for each wave, including the first countdown and the minimum gap. Opening pause does not advance either gameplay timer. PL/EN text, manual/automatic aiming and screen safe areas remain supported.

The main menu displays the existing transparent Bite Back logo from `Resources/BiteBackMenu/BiteBackLogo.png`. A translucent action panel leaves the generated map visible. `BiteBackMenuBackdrop` uses a fresh preview map when the game opens or returns from a run. Its 40-second camera loop is three times faster than in 0.9.0. Eight pooled, non-combat walkers are placed before the menu is shown; missing safe spots do not cause delayed visible spawns. Walkers select reachable nearby points, check clear paths and constrain movement using the city navigation. They use the existing zombie walk setup. No extra scene, video, audio or vendor animation package is required by this update.

The two decorative slogans next to the logo have been removed. In 0.9.2, the version number is centered immediately below the logo, using larger bold white text on a dark badge for contrast over the moving map. The main menu has a single Play entry: Play → Armory → Continue → mode selection → run. Canceling mode selection returns to the armory. Returning from the armory or settings keeps the current menu preview; ending/leaving a run creates a new one. The dedicated retry action on the results screen retains its existing flow.

The backdrop is hidden before each run, keeps gameplay pickups and the player out of the menu, and pauses its camera/walkers during ads, checkout and loss of focus. It does not award kills, rewards or run progress. Parameters such as walker count, movement radius and camera loop are in `BiteBackMenuBackdrop.cs`. A nonzero `fixedSeed` still pins gameplay for deliberate debugging, but menu visits always get a new seed. Normal gameplay uses the existing default `fixedSeed = 0`. Existing animation assets and local ad settings are not included in the overlay.

Run the standalone checks with `dotnet run --project Tests/HudMenu/HudMenuTests.csproj -c Release` (.NET 8). These execute production HUD update methods, player reload code, run-director timing and cosmetic-walker/world transition logic with Unity service/graphics doubles. Run `dotnet run --project Tests/Bridges/BridgeTests.csproj -c Release` for canal placement, geometry, navigation and streaming checks. They are not a Unity build, FBX render, physics test or Android performance measurement. Verify the layout and navigation in Unity and on a phone before producing the next AAB. See `Delivery/HudMenu/INSTALL_PL.md` for the HUD/menu update and `Delivery/MenuVersion/INSTALL_PL.md` for the small 0.9.2 version-label overlay.


## Audio and typography (0.10.0)

The menu and combat use original instrumental cinematic suspense cues generated with OpenAI Sound. New defeat music, a horde warning and infrequent nearby-zombie groans accompany refreshed pistol, shotgun, rifle and explosion clips. Existing reload, hit, pickup and interface sounds remain connected. The original source recordings are not taken from commercial songs or film scores. Loop endpoints and levels were edited for this game.

`BiteBackAudioDirector` owns four fixed sources: menu score, gameplay score, a round cue and one nearby-zombie voice. Music fades between menu and gameplay, ducks while paused and gives the defeat sting space before the quiet results score. It suspends playback during ads, checkout, transitions and loss of focus. Zombie ambience uses its own random generator and only living enemies within 14 metres; preview walkers remain silent. The existing bounded combat-voice pool remains in use. Long music clips import as streaming Vorbis, short effects as PCM.

Settings have separate music and sound-effect sliders beneath the existing master volume. The old master value is preserved; first-use master, music and effects now default to 100%. The old 65% music default migrates to 100% once; other saved choices are retained. Values persist locally. The UI now uses unmodified Barlow Semi Condensed Medium and Bold by Jeremy Tribby / The Barlow Project Authors. Fonts are from the [official Google Fonts repository](https://github.com/google/fonts/tree/main/ofl/barlowsemicondensed); the bundled `Resources/BiteBackFonts/OFL.txt` contains the SIL Open Font License 1.1 and copyright notice. The font has all Polish characters used by the game. Upgrade comparisons use a supported chevron, and missing font assets fall back to Unity's built-in font. The mode-selection Back label and previous HUD/menu flow remain in place.

The audio/font assets are part of the current project. Historical overlay instructions are in `Delivery/AudioTypography/INSTALL_PL.md`; their version-setting command was retired by the editor cleanup. No ad identifiers or ad-test settings are changed.

`dotnet run --project Tests/Audio/AudioTests.csproj -c Release` checks production audio lifecycle, volume persistence and font-selection code using Unity doubles. The checks are not a Unity build, audible review or phone performance measurement. Font glyphs, audio decoding, levels and loop boundaries are also checked separately. Listen to the final mix and inspect the UI in Unity/on the target device before the next AAB. This update does not include the planned engineering thesis.


## Clearer alerts and progress reset (0.10.1)

Large horde / new-enemy banners have a dark background, a bold 44-point headline, colored accents and smooth opacity fades (0.3 seconds in, 0.65 seconds out). Horde text holds for 2.8 seconds and new-enemy text for 3.8 seconds. A bounded FIFO keeps simultaneous first-enemy announcements; pickup notices use their own label. Alerts update every frame, pause with gameplay and clear between runs. They do not intercept touch controls and support PL/EN.

Open **Settings > Game Progress** from the main menu to reset progression. The confirmation shows what will be cleared and the purchased dollars that will be recoverable. Reset clears the wallet, record, unlocked weapons, upgrade levels and run-reward state. It preserves current ad-removal ownership, the fulfilled-purchase ledger and ordinary settings. No real player save is reset merely by importing this update.

After an in-game reset, **Recover Purchased Dollars** credits the saved reserve once. The reserve contains all fulfilled cash purchases recorded locally, including cash spent before reset; earned dollars are excluded. New purchases after reset are awarded normally and are not also added to the existing reserve. Another reset replaces the reserve from the ledger rather than adding to it. Recovery retains any amount that does not fit in the integer wallet limit. Legacy transaction records are supported; new records also retain the amount originally delivered. Purchase IDs stay recorded so replayed store callbacks do not grant them again.

Reset and recovery commit the complete profile atomically before switching the runtime profile. A failed write leaves the previous in-memory profile in place. Actions are unavailable during a run/pause, ads, checkout, purchase fetching/confirmation, scene transitions or unavailable storage. This is local recovery after the game's reset, not cloud restoration: removing app data also removes the local purchase history. The store does not return already fulfilled consumables; see [Unity IAP purchases](https://docs.unity.com/en-us/iap/purchases).

`Tests/Progress` exercises production rules, real file persistence, game action guards and UI callback/announcement behavior with graphics doubles. `Tests/Shop` covers the billing adapter with store doubles; `Tests/Audio` covers audio defaults, migration and the audio lifecycle. These are not Unity builds or Google Play device tests. Check the actual layout, fades and a reset on a test save before creating the next AAB. See `Delivery/ProgressAlerts/INSTALL_PL.md`; combined 0.10.0–0.10.1 release text is included there. The engineering thesis remains deferred.


## Pickup messages (0.10.2)

Medkits, damage boosts and grenades now have their own animated message below the important-alert banner. The two lanes share top-relative layout constants: horde/enemy alerts occupy y=162–282, pickups occupy y=296–380, leaving a 14-unit gap at every supported width. Pickup cards use a dark backing, a 34-point bold title and a smaller effect description with distinct colors. Neither lane intercepts touch controls.

Pickup feedback has an independent bounded queue. Quick repetitions are counted under “Collected”, and pending entries of the same type merge. Different pickups keep their order and are not held indefinitely behind a stream of repeated items. Fade-in is 0.2 s, hold 1.7 s, fade-out 0.5 s. This counter describes collected items, not an extra gameplay multiplier. Health, damage-boost and grenade rules remain unchanged. Pausing/ads suspend animation; returning to menu/results or starting a new round clears old messages. Both lanes refresh in PL/EN without clearing their queues on language changes.

The current game version remains **0.10.2**. The editor cleanup does not set or increment it. `Delivery/PickupNotices/INSTALL_PL.md` describes the earlier pickup overlay; use the current editor instructions below after cleanup. The progress test harness checks independent queues, burst aggregation, fades, pause/ad behavior, language changes and the fixed gap across four safe-area widths. It uses UI doubles, not an actual Unity render. Audio and purchase behavior from 0.10.0–0.10.1 are unchanged.


## Editor tools

The editor-only cleanup keeps the game at **0.10.2**. Historical numbered setup commands, version migrations, the initial scene generator and the prototype Android/APK configuration have been removed from the source. Importing or recompiling these helpers does not change project settings, generate assets or open scenes automatically.

| Menu | Purpose |
| --- | --- |
| **Bite Back > Open Game Scene** | Open the existing Prototype scene, respecting the save/cancel dialog for unsaved scene changes. |
| **Bite Back > Settings** | Select current gameplay, balance, weapon, city, visual, audio, animation and local ad settings. Player Settings opens Unity's own settings panel. |
| **Bite Back > Diagnostics** | Measure actor model sizes and frame the nearest loaded bridge during Play Mode. |
| **Bite Back > Assets** | Explicit maintenance: repair the character rig, rebuild imported animation copies, bake missing roof anchors or fill missing car references. |

Asset maintenance is disabled during Play Mode, compilation, import and builds. Existing configuration assets, generated animation controllers, scene, audio, fonts, save data and gameplay logic are retained. The only runtime-file edits are an Inspector heading and a missing-asset warning that referred to retired commands.

To apply the cleanup overlay, close Unity, move only `Assets/_Game/Prototype/Editor` outside the project as a backup, then copy the supplied `Assets` folder into the project with its `.meta` files. **Replace the Editor directory; merging it would leave deleted setup scripts active.** Leave the adjacent `Editor.meta` in place. Copy the updated README and `Delivery/EditorCleanup` instructions as well. If you have added your own Editor scripts, copy those separately from the backup after checking that they are not historical setup commands. See `Delivery/EditorCleanup/INSTALL_PL.md`.

Archived Delivery notes describe the menus available when each original overlay was made. This section documents the current menu. The engineering-thesis document remains deferred.
