# Contributing to White Crow

Thank you for helping. Bug reports, ideas and pull requests are all welcome.

## What helps most

- Bug reports, above all from **Windows 10**: so far he has only been tested on Windows 11.
- Apps whose own pointer he doesn't recognise. Say which app and which pointer.
- Ideas for new things he could do while the mouse rests.

## Report a problem or share an idea

[Open an issue](https://github.com/mhrshadfm/crow-cursor/issues/new/choose) and say what you did, what you expected and what happened instead. A screenshot often helps.

For questions, use [Discussions](https://github.com/mhrshadfm/crow-cursor/discussions).

## Run it from source

```powershell
git clone https://github.com/mhrshadfm/crow-cursor.git
cd crow-cursor
powershell -ExecutionPolicy Bypass -File source\build.ps1
```

You need no extra tools: it uses the C# compiler that comes with 64-bit Windows. To redraw the crow, install Python with `numpy`, `scipy` and `Pillow`, and add `-Art` to the last command.

## Test your change

```powershell
powershell -ExecutionPolicy Bypass -File source\build.ps1 -Test CrowTest.exe
'turning','walking','wings','clicking','carrying','text','plus','ideas','zooming','pointers','acts','idle','menu','signs' | ForEach-Object { .\CrowTest.exe $_ }
```

Each group ends with `PASS` or `FAIL`. The tests use a pretend mouse, but `signs` turns your real pointer into the crow for a moment, and `signs` and `menu` put the normal pointers back when they finish. If your own White Crow is running, close it first.

## Please keep

- The tip of the beak must stay the exact click point.
- The normal pointers must come back when the program closes.

## Send a pull request

1. Fork the repository and make a branch.
2. Keep it to one topic. For something big, open an issue first.
3. Say what changed and how you tested it.

By contributing, you agree that your work is shared under the [MIT License](LICENSE).
