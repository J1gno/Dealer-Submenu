# Dealer Submenu for mod authors

Sell your car at Jeremy's dealership without patching his dialogue yourself.

- [Do I need this?](#do-i-need-this)
- [Quick start](#quick-start)
- [Without requiring Dealer Submenu](#without-requiring-dealer-submenu)
- [API](#api)
- [What your car needs](#what-your-car-needs)
- [Co-op](#co-op)
- [When your car does not show up](#when-your-car-does-not-show-up)

## Do I need this?

If your mod already adds a `Jeremy.DealershipListing`, **no**. Your car moves into the menu by itself.

The API is for you if you want one line instead of your own Harmony patch.

## Quick start

1. Download `DealerSubmenu.dll` from the [latest release](https://github.com/J1gno/Dealer-Submenu/releases/latest) and reference it in your project. It is for IL2CPP mods only; Mono is not supported.
   Do not ship it with your mod.

   ```xml
   <Reference Include="DealerSubmenu">
     <HintPath>path/to/DealerSubmenu.dll</HintPath>
     <Private>false</Private>
   </Reference>
   ```

2. Add your car once, when your mod starts:

   ```csharp
   public override void OnInitializeMelon()
   {
       // ... register your car, for example with S1API's VehicleRegistry.RegisterType ...
       DealerSubmenu.DealerApi.AddVehicle("my_car");
   }
   ```

That is all. Players then need Dealer Submenu installed, so list it as a requirement on your mod page.

## Without requiring Dealer Submenu

Keep the call in a method of its own and catch the missing file:

```csharp
using System.IO;
using System.Runtime.CompilerServices;
using MelonLoader;

[assembly: MelonOptionalDependencies("DealerSubmenu")]

public class MyCarMod : MelonMod
{
    public override void OnInitializeMelon()
    {
        // ... register your car ...
        try { SellCar(); }
        catch (FileNotFoundException) { LoggerInstance.Msg("Dealer Submenu is not installed."); }
    }

    // Must stay its own method: .NET looks for DealerSubmenu.dll when this method is first called.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void SellCar() => DealerSubmenu.DealerApi.AddVehicle("my_car");
}
```

Without Dealer Submenu this does not put your car on sale, so keep your own listing code for those players. Doing both is
fine: a car that is added twice is shown once.

## API

### `DealerSubmenu.DealerApi.AddVehicle(string vehicleCode)`

Sells a car at Jeremy's dealership, in the "Modded vehicles" menu.

| | |
|---|---|
| `vehicleCode` | Your car's vehicle code. Upper and lower case do not matter. |
| **When** | Any time. Once is enough: the car stays on sale in every save until the game is closed. |
| **Twice** | Does nothing the second time. |
| **Throws** | `ArgumentException` when the code is empty. |

Cars are sorted by price, cheapest first. There is no call to take a car off the list.

## What your car needs

- **A vehicle prefab** with your code in the game's `VehicleManager.VehiclePrefabs` by the time the player opens the list.
  S1API's `VehicleRegistry.RegisterType` does this for you.
- **A price and a name on that prefab.** The game reads both from the car, not from this API.

> **The name.** With S1API 3.3.0, the `Name` you register did not reach Jeremy's list in our tests: the
> car had the name of the car it was cloned from. The game takes the name from the prefab's localized text, so set
> that. The AE86 does it in
> [`CarType.cs`](https://github.com/J1gno/AE86-Trueno/blob/main/src/CarType.cs) (look for `NameIt`). It has to be done
> again when the player changes the language. The menu itself is already translated into all of the game's languages.

## Co-op

- The menu is only on the player's own screen. The purchase goes through the game's normal code, so the host spawns the car.
- Every player needs **your** mod, as with any new car.
- A player without Dealer Submenu gets the normal list and does not see cars that were only added through this API.

## When your car does not show up

Look in `MelonLoader/Latest.log`:

| Log | Meaning |
|---|---|
| `Left out 'my_car': the game has no car with this vehicle code.` | The code is misspelled, or your car was not registered. |
| No line at all | `AddVehicle` was never called, or the player is on the Mono branch, which is not supported. |

Found a bug, or missing something? [Open an issue](https://github.com/J1gno/Dealer-Submenu/issues).
