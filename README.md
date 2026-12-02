# Underwater Auto-Drink (The Planet Crafter)

A lightweight BepInEx 5 Quality-of-Life mod for **The Planet Crafter** that automatically drinks water while you are submerged underwater (with the **Water Filter** microchip equipped).

## Features
- **Smart Underwater Hydration:** Automatically takes a sip when fully submerged and water drops below `80%` (configurable).
- **Balanced Progression:** Requires the **Water Filter** microchip equipped by default (can be toggled off in config).
- **Co-op / Multiplayer Safe:** Uses the game's native server RPC drinking logic and plays the standard drinking sound.
- **Lightweight:** Checks status once per second via a coroutine instead of running every frame.

## Configuration
After launching the game once with the mod installed, edit `BepInEx\config\com.yourname.planetcrafter.underwaterautodrink.cfg`:
- `Enabled` (`true`) — Enable or disable automatic drinking while underwater.
- `RequireWaterFilterChip` (`true`) — Require the Water Filter microchip to be equipped.
- `ThirstThresholdPercent` (`80`) — Drink automatically when water drops below this percentage.
- `DrinkRestoreAmount` (`25`) — Amount of thirst restored per automatic sip.
- `CheckIntervalSeconds` (`1.0`) — How often (in seconds) to check underwater status.

## Installation
1. Install [BepInEx 5 (x64)](https://github.com) for *The Planet Crafter*.
2. Download `UnderwaterAutoDrink_v1.0.0.zip` from [Releases](../../releases) and extract it into your game's root folder (`...\SteamLibrary\steamapps\common\The Planet Crafter\`).

## Credits
Inspired by `u/theSniperDevil`'s suggestion on Reddit.
