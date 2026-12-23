<p align="center">
  <img src="Assets/_Game/Prototype/Resources/BiteBackCredits/WSBMeritoLogo.png" alt="Uniwersytety WSB Merito" width="520">
</p>

# Bite Back - Unity Android Game

This is my Unity game project created as part of my studies at WSB Merito University.

**Bite Back** is a low-poly, isometric zombie survival shooter for Android. Explore a procedurally generated city, survive increasingly difficult hordes and earn money to unlock and upgrade weapons.

The project is still in development. The latest gameplay update is **0.7.4**.

## List of contents

1. [About the game](#about-the-game)
2. [Controls](#controls)
3. [Running the project](#running-the-project)
4. [Repository structure](#repository-structure)
5. [Assets and credits](#assets-and-credits)

## About the game

- Endless, procedurally generated city with streamed districts, residential streets, parks and gardens.
- Narrow streets, bends, dead ends and fenced properties with one, two or three accessible entrances.
- Denser parking on main and residential streets, with up to nine parked cars per district.
- Angled wreck barricades at closed ends and on selected through streets. Through-street blockades have approaches from both sides and an alternative route around them.
- Charred vehicles, flames and smoke on wrecks and selected building roofs. Fire is decorative and does not deal damage.
- Zombies navigate around vehicles, take detours around barricades and use garden entrances.
- Buildings keep consistent proportions; player and zombie silhouettes remain visible behind walls.
- Manual aiming or automatic firing, selected before each run.
- Growing hordes with regular zombies, sprinters and brutes.
- Blaster, shotgun and rifle, with five upgrade levels per weapon.
- Healing, temporary damage boosts and grenade pickups.
- Score based on kills, combos, survival time and maximum distance from the starting point.
- Every 100 points converts into 1 in-game dollar at the end of a run.
- Unity Ads: optional rewarded ads to double the run reward and interstitials between runs.
- Google Play purchases for in-game currency and removal of forced ads; optional rewarded ads remain available.
- English and Polish support, with automatic Polish selection on Polish-language devices and manual language selection in settings.
- Local progression, sound effects, settings and a credits screen.

Further balancing, mobile optimization, bridges and additional environmental variety are planned. Public Google Play release preparation is ongoing.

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

To build an APK, install Android Build Support with the Android SDK, NDK and OpenJDK for this Unity version. Select Android in **File > Build Profiles**, switch to that platform and use **Bite Back > 3 Build Prototype APK**.

Advertising IDs are stored in a local `BiteBackAdsSettings` asset excluded from version control. Ads require that local configuration; gameplay remains available without it.

Car models use the FBX files from Kenney Car Kit in `Assets/Models/Cars`, with their texture at `Assets/Models/Cars/Textures/colormap.png`. The editor configures the shared URP material and vehicle references automatically after import. If needed, use **Bite Back > 20 Configure Cars**. Configuration is stored in `Assets/_Game/Prototype/Resources/BiteBackTrafficSettings.asset`; existing configured values are preserved on subsequent imports. Start a new run to apply changes.

Car dimensions are measured from the uniformly scaled models. Angled cars use rotated collision footprints shared by the rendered colliders and zombie navigation. Zombies only spawn in districts whose obstacles have finished loading, and car placement leaves garden entrances accessible. Vehicles are stationary scenery and obstacles.

Ambient fire uses the existing combat particle material. **Bite Back > 22 Configure City Fire** creates `Assets/_Game/Prototype/Resources/BiteBackFireSettings.asset` and measures roof surfaces in the editor. Roof anchors are saved with their model references; the Android build does not need readable meshes or additional mesh colliders. Repeat this command after adding new building models. Existing effect settings and edited roof anchors are preserved.

Fire and smoke share one particle system, capped at 256 particles. By default, only the twelve nearest fire sites within 42 metres emit particles, with at most two burning roofs per district. These limits are configurable in `BiteBackFireSettings`. There are no additional dynamic lights or fire-damage mechanics. Device frame rate still needs profiling.

For Google Play, build a signed Android App Bundle (AAB) using the existing app identifier and upload key. Every uploaded build needs a higher Android Bundle Version Code. The **0.7.4** editor migration upgrades earlier numeric versions once and preserves later or custom version strings. Real purchases and ads require their respective local/store configuration and device testing.

## Repository structure

| Directory | Contents |
| --- | --- |
| `Assets/_Game/Prototype` | Gameplay scripts, editor setup tools, scenes and configuration assets |
| `Assets/Models` | Character, city, road, weapon and vehicle models |
| `Assets/UI` | Imported interface assets |
| `Packages` | Unity package dependencies |
| `ProjectSettings` | Unity project settings |
| `Tests/EndlessCity` | Generation, navigation, vehicle placement, roof surfaces, fire budgets and streaming checks |
| `Tests/CombatAnimations` | Combat, visibility and version-migration checks |
| `Tests/TrafficSetup` | Car and fire asset registration, roof baking and preservation of existing configuration |

The C# checks run with .NET 8. World and editor integration checks use API test doubles; they do not replace Play Mode, Android builds or device performance checks.

## Assets and credits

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

**Author:** [Bartosz Gmurkowski](https://github.com/bartolono)
