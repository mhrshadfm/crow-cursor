<div align="center">

<img src="docs/images/icon.png" alt="White Crow Logo" width="110" height="110" />

# White Crow

**Turns Your Windows Mouse Pointer Into a Living White Crow**  
Created & Owned by **[@mhrshadfm](https://www.instagram.com/mhrshadfm/)**

[![Windows](https://img.shields.io/badge/Windows-10_%26_11-4285F4?style=for-the-badge)](#installation)
[![Creator](https://img.shields.io/badge/Created_by-%40mhrshadfm-E4405F?style=for-the-badge&logo=instagram&logoColor=white)](https://www.instagram.com/mhrshadfm/)
[![Install](https://img.shields.io/badge/Install-Not_needed-0F9D58?style=for-the-badge)](#installation)
[![License: MIT](https://img.shields.io/badge/License-MIT-f59e0b?style=for-the-badge)](LICENSE)

<br />

<img src="docs/images/social-preview.png" alt="White Crow by @mhrshadfm Banner" width="100%" />

</div>

---

## Overview

**White Crow** (by **[@mhrshadfm](https://www.instagram.com/mhrshadfm/)**) replaces the Windows mouse pointer with a smooth white crow. He is about the size of a normal pointer, and **the tip of his beak is the exact point you click with**.

He flies where you go, walks when you move slowly, pecks when you click and picks things up when you drag. Leave the mouse alone and he wanders about, stops, looks around, and now and then finds something to do.

It is one small program. It doesn't replace any Windows files, and your normal pointer comes back when you close it.

---

## Key Features

- **Moves like a bird:** he turns towards where you are going, and his wings beat about as often as a real crow's.
- **Walks or flies:** slow movements make him walk, normal ones make him fly.
- **Pecks to click:** on the ground he bows and pecks. In the air he pecks without landing.
- **Sits still while you type:** over text he lands and stays put, so he doesn't distract you.
- **Carries what you drag:** in his beak or in his feet, as you prefer.
- **Lives his own life when the mouse rests:** mostly he strolls about, and sometimes he does one of 23 things, such as eating a worm, napping, taking a bath or reading the newspaper. The pauses are random, from 2 seconds to half a minute, and you choose which of the 23 he may do.
- **Every pointer has its own drawing:** busy, resize, move, help, not allowed, zoom and the rest, including the ones Chrome and Office bring along.
- **Sharp at every size:** he is drawn for five pointer sizes and follows the size set in Windows.

<img src="docs/images/carrying.gif" alt="The crow carries a file to a folder, once in his feet and once in his beak" width="100%" />

---

## How It Works

| What you do | What he does |
| :--- | :--- |
| Move slowly | Walks there |
| Move normally | Flies there, body turned the way you are going |
| Click | Pecks at that spot with his beak |
| Drag a file | Grabs it, flies off with it, and holds up a sign for copy or not allowed |
| Resize a window | Pulls its edge, and holds the top edge with his feet |
| Point at text | Lands and sits still, then pecks the ground when you click to type |
| Zoom in or out | Holds a magnifying glass with **+** or **−** in it |
| Leave the mouse alone | Walks about at random, sometimes does one of his 23 actions, and always returns to the same point |

### When the mouse rests

<img src="docs/images/resting.gif" alt="The crow strolls about, digs up a worm and strolls on while the mouse is not moving" width="100%" />

### His 23 actions

<img src="docs/images/idle-actions.gif" alt="All 23 idle actions, from eating a worm to rolling on his back" width="100%" />

One of them is smoking a cigarette. If you don't want to see it, untick it under **When the mouse rests**.

### Every pointer, sitting and flying

The red dot marks the click point.

<img src="docs/images/all-pointers.png" alt="28 pointers, each drawn sitting and flying" width="100%" />

### Window edges, signs and magnifying glass

<img src="docs/images/signs.gif" alt="The crow pulls a window edge, holds up signs and uses a magnifying glass" width="100%" />

---

## Installation

### Option A: Download (easiest)

1. Download **`White-Crow-v7.3.0.zip`** from [Releases](https://github.com/mhrshadfm/crow-cursor/releases/latest).
2. Unzip it into a folder you want to keep, such as `Documents\White Crow`.
3. Double-click **`WhiteCrow.exe`**.

There is nothing else to install. The program isn't code-signed, so Windows may show **Windows protected your PC**. Choose **More info**, then **Run anyway**.

To have him there every day, right-click the crow near the clock and tick **Start with Windows**.

### Option B: Build it yourself

You don't need any extra tools: it uses the C# compiler that comes with 64-bit Windows.

```powershell
git clone https://github.com/mhrshadfm/crow-cursor.git
cd crow-cursor
powershell -ExecutionPolicy Bypass -File source\build.ps1
```

The program is saved as `White Crow\WhiteCrow.exe`. To redraw the crow as well, install Python with `numpy`, `scipy` and `Pillow`, and add `-Art` to the last command.

### Remove it

Untick **Start with Windows** if you turned it on, choose **Exit**, then delete the folder.

---

## Usage

Right-click the crow near the clock. He may be behind the **^** arrow.

| Menu | What it's for |
| :--- | :--- |
| **When the mouse rests** | Tick the actions you like. **Show me all of these now** plays them one after another. |
| **Carry things with** | His feet or his beak |
| **Little extras** | Signs, a happy hop after a drop, pulling window edges, getting tired, losing a feather, the magnifying glass |
| **Pause (normal pointer)** | Brings the normal pointer back until you untick it |
| **Start with Windows** | Starts him when you sign in |
| **Exit** | Closes him and restores the normal pointers |

---

## Privacy

- He never goes online and doesn't read the keyboard.
- He looks at where the mouse is, its buttons and which pointer Windows is showing.
- While you drag a file, he also checks a patch of about 17 × 17 pixels next to the pointer to tell **Copy** from **Move**. It isn't saved.
- Your menu choices are saved in `crow settings.txt`, next to the program.

---

## Good to know

- **Some apps draw their own pointer.** Games and drawing tools often do. He leaves pointers he doesn't recognise alone, because a brush pointer may show you the brush size. You can change that under **Little extras**.
- **If a crow is ever left on screen after a crash,** start `WhiteCrow.exe` again and choose **Exit**. Signing out of Windows also brings the normal pointers back.
- **It uses a little processor time while the mouse moves:** about 4–5% of one core, and about 35 MB of memory, on the PC it was made on.
- **It has only been tested on Windows 11.** It should also work on Windows 10. If something looks wrong, please [open an issue](https://github.com/mhrshadfm/crow-cursor/issues).

---

## Project Structure

```text
crow-cursor/
├── source/
│   ├── WhiteCrow.cs              The program
│   ├── CrowTest.cs               Automatic tests
│   ├── build.ps1                 Builds the program, the tests and the ZIP
│   ├── crow_art.py               How the crow is drawn
│   ├── acts.py                   What he does while the mouse rests
│   ├── build_sprites.py          Draws every pose at every size
│   ├── make_*.py                 Make the pictures on this page
│   ├── sprites/                  The finished drawings
│   └── tools/                    Helpers for recognising apps' own pointers
└── docs/
    ├── images/                   Pictures for this page
    └── READ ME.txt               Short guide that comes with the download
```

## Testing

The tests use a pretend mouse and pretend time. Only two groups touch your real pointer: `signs` turns it into the crow for a moment, and both `signs` and `menu` put the normal pointers back when they finish. If your own White Crow is running, close it first.

```powershell
powershell -ExecutionPolicy Bypass -File source\build.ps1 -Test CrowTest.exe
'turning','walking','wings','clicking','carrying','text','plus','ideas','zooming','pointers','acts','idle','menu','signs' | ForEach-Object { .\CrowTest.exe $_ }
```

Each group ends with `PASS` or `FAIL`.

## Contributing

Found a bug or have an idea? [CONTRIBUTING.md](CONTRIBUTING.md) explains how to report it, run the project from source and send a change.

## Author & License

- **Creator & Owner:** [@mhrshadfm](https://www.instagram.com/mhrshadfm/)
- **License:** Distributed under the [MIT License](LICENSE).
