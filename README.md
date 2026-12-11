<p align="center">
  <img src="Assets/_Game/Prototype/Resources/BiteBackCredits/WSBMeritoLogo.png" alt="Uniwersytety WSB Merito" width="520">
</p>

# Bite Back - Unity Android Game

This is my Unity game project created as part of my studies at WSB Merito University.

**Bite Back** is a low-poly, isometric zombie survival shooter for Android. Explore a procedurally generated city, survive increasingly difficult hordes and earn money to unlock and upgrade weapons.

The game interface is currently in Polish. The project is still in development.

## List of contents

1. [About the game](#about-the-game)
2. [Controls](#controls)
3. [Running the project](#running-the-project)
4. [Repository structure](#repository-structure)
5. [Assets and credits](#assets-and-credits)

## About the game

- Procedurally generated city with roads and different types of buildings.
- Manual aiming or automatic firing, selected before each run.
- Growing hordes with regular zombies, sprinters and brutes.
- Blaster, shotgun and rifle, with five upgrade levels per weapon.
- Healing, temporary damage boosts and grenade pickups.
- Score based on kills, combos, survival time and maximum distance from the starting point.
- Every 100 points converts into 1 in-game dollar at the end of a run.
- Unity Ads: optional rewarded ads to double the run reward and interstitials between runs.
- Local progression, sound effects, settings and a credits screen.

Further balancing, mobile optimization, in-app purchases and a Google Play release are planned.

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

The project uses **Unity 6000.6.7f1**, **C#**, **Universal Render Pipeline**, **Input System** and **Unity Ads**.

1. Clone the repository with **Git LFS** enabled so model and texture files are downloaded correctly.
2. Open the project in Unity **6000.6.7f1** through Unity Hub.
3. Open `Assets/_Game/Prototype/Scenes/Prototype.unity`.
4. Enter Play Mode to test the game in the editor.

To build an APK, install Android Build Support with the Android SDK, NDK and OpenJDK for this Unity version. Select Android in **File > Build Profiles**, switch to that platform and use **Bite Back > 3 Build Prototype APK**.

Advertising IDs are stored in a local `BiteBackAdsSettings` asset excluded from version control. Ads require that local configuration; gameplay remains available without it.

## Repository structure

| Directory | Contents |
| --- | --- |
| `Assets/_Game/Prototype` | Gameplay scripts, editor setup tools, scenes and configuration assets |
| `Assets/Models` | Character, city, road and weapon models |
| `Assets/UI` | Imported interface assets |
| `Packages` | Unity package dependencies |
| `ProjectSettings` | Unity project settings |

## Assets and credits

Game assets by [Kenney](https://kenney.nl/assets):

- [Animated Characters Survivors](https://kenney.nl/assets/animated-characters-survivors)
- [City Kit Suburban](https://kenney.nl/assets/city-kit-suburban)
- [City Kit Commercial](https://kenney.nl/assets/city-kit-commercial)
- [City Kit Industrial](https://kenney.nl/assets/city-kit-industrial)
- [City Kit Roads](https://kenney.nl/assets/city-kit-roads)
- [Blaster Kit](https://kenney.nl/assets/blaster-kit)
- [Mobile Controls](https://kenney.nl/assets/mobile-controls)
- [Fantasy UI Borders](https://kenney.nl/assets/fantasy-ui-borders)

The listed Kenney asset packs use the CC0 license. The WSB Merito logo comes from the university's [official press centre](https://centrumprasowe.merito.pl/presskits/logo).

**Author:** [Bartosz Gmurkowski](https://github.com/bartolono)
