# BO4 Dead of the Night Tool

Finds the dirt pile that holds the Alistair's Annihilator part on Dead of the Night, for solo restarts in Black Ops 4 zombies. How to use it is in [GUIDE.txt](GUIDE.txt).

The restart key only starts the tool's timer, you restart the game yourself. The default timing was measured with restarts that an earlier version sent to the game through a practice mod, so the tool has to learn your own timing first. The guide says how.

## Build

Run `build.cmd` on Windows 10 or 11. It uses the C# compiler that comes with Windows, so there is nothing to install. The program ends up in `build\BO4 Dead of the Night Tool.exe`.

## Files

- `Tool.cs`: the tool itself: the seed search and the window.
- `rolls.txt`: which random roll decides what, and the default timing. It is built into the exe. A `rolls.txt` next to the exe is used instead.
- `Program.cs`: starts the tool, and holds the version number.
- `GUIDE.txt`: the user guide that goes in the release zip.

The tool saves its settings and marked games in small `dotn_*.txt` files next to the exe. It doesn't read the game's memory or send it anything.
