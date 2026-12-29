# BO3 RNG Tool

For solo restarts in Black Ops 3 zombies. How to use it is in [GUIDE.txt](GUIDE.txt).

## Build

Run `build.cmd` on Windows 10 or 11. It uses the C# compiler that comes with Windows, so there is nothing to install. The program ends up in `build\BO3 RNG Tool.exe`.

## Files

- `Tool.cs`: the tool itself: the rolls of each map, the seed search and the windows.
- `Program.cs`: starts the tool, and holds the version number.
- `GUIDE.txt`: the user guide that goes in the release zip.

The tool saves its settings and marked games in small text files next to the exe.
