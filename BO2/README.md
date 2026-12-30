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

Both next to the .exe. They hold your own runs, so keep them out of commits and zips.

| File | Holds |
|---|---|
| `buried_rng_delay.txt` | restart key, marking keys, map, saved runs, restart rules |
| `buried_rng_timer.txt` | what the restart timer aims for, timed presses |

The names are from the time when Buried was the only map.

## Where things are

| Folder | Holds |
|---|---|
| `Program.cs` | the start of the program |
| `Rolls` | the game's random generator |
| `Maps` | the data of each map and the order of its rolls |
| `Search` | finding the seeds that fit, saved runs, the restart delay |
| `Timer` | the restart timer: goals, planning, countdown, beeps |
| `Window` | the window and the page of each map |

## Where the roll positions come from

Each map draws its random numbers in a fixed order while it loads. That order comes from the map's scripts.

| Map | Status |
|---|---|
| Buried | confirmed in the real game, except where the box goes after a teddy |
| Die Rise | confirmed in the real game |
| Origins, Mob of the Dead, TranZit | **not checked in the game yet**, from the scripts only |

Everything about the last three is in the text block of their file in `Maps`: places, names and the order of the rolls. `MapDef.cs` explains the lines. Once a map is confirmed, change the `0` at the end of its `map` line to `1`, and the page stops calling it unchecked. Keep the order of the places, because saved runs point to them by number.
