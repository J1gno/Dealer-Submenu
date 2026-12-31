# Dealer Submenu

[![License: GPL v3](https://img.shields.io/badge/License-GPLv3-blue.svg)](LICENSE)
![Game: Schedule I](https://img.shields.io/badge/Game-Schedule%20I%20(IL2CPP)-2fc4b2)
![Loader: MelonLoader](https://img.shields.io/badge/Loader-MelonLoader%200.7.5+-79e2b6)

Puts modded cars in their own **Modded vehicles** menu at Jeremy's dealership in Schedule I.

Jeremy's list has room for 10 choices. The game itself sells 7 cars, so with four or more modded cars the most
expensive ones disappear from the list and cannot be bought. With this mod, any number of them fits.

| Jeremy's list | Modded vehicles |
|---|---|
| ![Jeremy's list with "Modded vehicles (3)" at the top](assets/list.png) | ![The menu with three modded cars and Back](assets/submenu.png) |

With 50 modded cars and a broken one (47 of them made up for the demo):

| Jeremy's list | Page 5 of 13 |
|---|---|
| ![Jeremy's list with "Modded vehicles (50)" at the top](assets/many-list.png) | ![Four modded cars, More (5/13) and Back](assets/many-page-5.png) |

- **Works with car mods as they are.** Every car a mod adds to Jeremy's list moves into the menu by itself.
- **The game's own cars stay together** on the normal list.
- **No scrolling in the menu.** From six modded cars on it has pages, and the number keys reach every row. "More" and
  "Back" go one page forward and back.
- **A held number key cannot buy a car.** In the plain game, holding `1` answers every question up to "Yes". Now "Yes" waits
  until you let go.
- **One broken car mod does not break the list.** A car that failed to load is left out and named in the log.
- **Nothing is saved.** Remove the mod at any time.
- Without modded cars, Jeremy's list is exactly the game's own.

## Install

1. Install [MelonLoader](https://melonwiki.xyz/) 0.7.5 or newer for Schedule I.
2. Download `DealerSubmenu.dll` from the [latest release](https://github.com/J1gno/Dealer-Submenu/releases/latest) and put it in the game's `Mods` folder.

It is for the normal version of the game (IL2CPP); the alternate Mono branch is not supported. No other mods are needed. In co-op, each player who wants the menu installs it.

The menu follows the game's language: English, German, Spanish, French, Italian, Japanese, Brazilian Portuguese and
Simplified Chinese. Corrections from native speakers are welcome; all texts are in [`src/Texts.cs`](src/Texts.cs).

## For car mod authors

Selling your car is one line:

```csharp
DealerSubmenu.DealerApi.AddVehicle("my_car");
```

See **[Docs for mod authors](docs/for-mod-authors.md)**. If your car is already on Jeremy's list, you do not have to change anything.

## Build

You need the .NET SDK and the game with MelonLoader, started once.

```
dotnet build -c Release -p:GameDir="C:/path/to/Schedule I"
```

`tests/InGame` is a test mod that plays through the list by itself in a copy of the game. The top of `InGame.cs` says how to run it.

## License

[GPL-3.0](LICENSE), with this additional permission under section 7: a mod that only uses the public API
(`DealerSubmenu.DealerApi`) may be released under any license, open or closed source.
