# BO2 RNG Tool

A small Windows program for solo Black Ops 2 Zombies on Plutonium. It works out the random seed of a restart from the moment you press your restart key and from what you see, and tells you what that seed brings. Maps: Buried, Die Rise, Origins, Mob of the Dead and TranZit.

It never touches the game: no memory reading, no log reading, no key presses sent, no internet.

How to use it: [GUIDE.txt](GUIDE.txt).

## Build

You need Windows 10 or 11 and nothing else. The C# compiler of the .NET Framework is part of Windows.

1. Double-click `build.cmd`, or run it in a terminal.
2. The program is then in `build\BO2 RNG Tool.exe`.

The code is plain C# 5, because that is what this compiler understands. The .exe is not signed, packed or obfuscated.

To share it, zip the .exe together with `GUIDE.txt` (as `README.txt`).

## Files it saves

All next to the .exe. The first one holds your own runs, so keep them out of commits and zips.

| File | Holds |
|---|---|
| `buried_rng_delay.txt` | restart key, marking keys, map, saved runs, spawn groups, own place names, assumptions |
| `bo2_tool_window.txt` | size, transparency and place of the window |

Keys are saved by name. Keys that no version before 1.1 could use are saved as `#` and their Windows key number, such as `#160` for left Shift.

The name is from the time when Buried was the only map. A `buried_rng_timer.txt` from a version before 1.9.0 is not read and not changed: the restart timer it belonged to was taken out.

## Where things are

| Folder | Holds |
|---|---|
| `Program.cs` | the start of the program |
| `Rolls` | the game's random generator |
| `Maps` | the data of each map and the order of its rolls |
| `Search` | finding the seeds that fit, saved runs, the restart delay |
| `Window` | the window, the page of each map, and setting keys (`KeyButtons.cs`, `KeyNames.cs`) |

Every page is laid out in plain pixels at its normal size. `Scaling.cs` shows it at any other size, `WindowFrame.cs` is everything around the page: moving, resizing, transparency, the remembered place. A control that draws itself derives from `Sheet` and draws in plain pixels with `Look.DrawText`. To move a control after the page is built, use `Look.Put`.

## Where the roll positions come from

Each map draws its random numbers in a fixed order while it loads. That order comes from the map's scripts.

| Map | Status |
|---|---|
| Buried | confirmed in the real game (Maxis's signs come from the same shuffle as Richtofen's, which set is whose comes from the script), except where the box goes after a teddy |
| Die Rise | confirmed in the real game |
| Mob of the Dead | 80 real loads: spawn, box, drops and parts right in all. Master key side and Nixie code depend on the first door: opening it takes 2 rolls, and the key is picked 1.05 s after you get control. Opened 0.4 to 0.95 s after control, once the body is there, 15 of 16 loads at spawns 4, 7 and 8 fit with those rolls (one at spawn 7 fits none of the cases). Opened before the body appears, the body takes another number of rolls (the `first` line): 31 at spawn 4 and 30 at spawn 8, the same in all 6 logged loads, not measured at spawn 7. The `main` line says which case the large answer counts on, per spawn: before the body at 4 and 8, after it at 5 and 7. It is a choice and easy to change. At spawn 5 the logs say otherwise: the door was still shut in every load with a logged door, and 19 of 20 loads fit without it, so 0 in that line would match them. The other cases are shown smaller. No load yet with spawn 10 |
| TranZit | 11 real restarts: spawn, character, parts and drops right in all. The first load of the map from the menu has other timing and does not fit |
| Origins | 16 real restarts, everything right in all: spawn, character, box, drops, records, torches, shovels, Wunderfizz, drone and shield parts, weather. The Wunderfizz, drone and shield rolls were moved by one to fit the first 11, and the 5 after that were right without another change. The hits for the Wind Staff rings were compared in 4 of those 5. The first load of the map from the menu has other timing |

Everything about Mob of the Dead, TranZit and Origins is in the text block of their file in `Maps`: places, names and the order of the rolls. `MapDef.cs` explains the lines. Once a map is confirmed, change the `0` in its `map` line to `1`, and the page stops calling it unchecked. A text after the `0` replaces that label. Keep the order of the places, because saved runs point to them by number.
