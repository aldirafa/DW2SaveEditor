<p align="center">
  <img src="./assets/readme/hero.svg" width="100%" alt="DW2 Save Editor: edit your Digimon, items, Digi-Beetle and story flags in a Digimon World 2 save, straight on the PS1 memory card. Runs on macOS, Windows and Linux.">
</p>

<p align="center">
  <a href="https://github.com/aldirafa/DW2SaveEditor/releases/latest"><img alt="Latest release" src="https://img.shields.io/github/v/release/aldirafa/DW2SaveEditor?style=flat-square&color=2FC9A2&label=download"></a>
  <a href="https://github.com/aldirafa/DW2SaveEditor/actions/workflows/ci.yml"><img alt="CI" src="https://img.shields.io/github/actions/workflow/status/aldirafa/DW2SaveEditor/ci.yml?branch=main&style=flat-square&label=CI"></a>
  <a href="./LICENSE"><img alt="License: GPL-3.0" src="https://img.shields.io/github/license/aldirafa/DW2SaveEditor?style=flat-square&color=3A5157"></a>
  <a href="https://github.com/aldirafa/DW2SaveEditor/wiki"><img alt="Wiki" src="https://img.shields.io/badge/docs-wiki-3A5157?style=flat-square"></a>
</p>

<p align="center">
  <img src="./docs/screenshots/digimon.webp" width="100%" alt="The Digimon page: a list of the slot's 36 Digimon on the left, and the selected Digimon's species, nickname, level, stats and techs on the right.">
</p>

<details>
<summary><b>More screenshots</b>: General, Items, Server, Digi-Beetle, Story</summary>
<br>

<table>
  <tr>
    <td align="center" width="50%"><img src="./docs/screenshots/general.webp" alt="General page: hero name, bits, rank, save point and the party"><br><b>General</b>: hero, bits, rank, save point</td>
    <td align="center" width="50%"><img src="./docs/screenshots/items.webp" alt="Items page: important items and the 48-slot inventory"><br><b>Items</b>: important items and inventory</td>
  </tr>
  <tr>
    <td align="center" width="50%"><img src="./docs/screenshots/server.webp" alt="Server page: item storage counts with search"><br><b>Server</b>: all 236 storage items, searchable</td>
    <td align="center" width="50%"><img src="./docs/screenshots/digi-beetle.webp" alt="Digi-Beetle page: the 19 part slots"><br><b>Digi-Beetle</b>: all 19 part slots</td>
  </tr>
  <tr>
    <td align="center" width="50%"><img src="./docs/screenshots/story.webp" alt="Story page: mission presets and raw story flags"><br><b>Story</b>: mission presets and raw flags</td>
    <td align="center" width="50%"><img src="./docs/screenshots/welcome.webp" alt="Start screen: drop a memory card or browse for one"><br>Drop a memory card to start</td>
  </tr>
</table>

</details>

## What it is

A desktop save editor for **Digimon World 2** (PlayStation, USA release `SLUS-01193`). Point it at the memory card file of your emulator, pick a slot, change what you want, and save. The game loads the edited save as usual.

It is a cross-platform rewrite of the save editor in [DW2-TT](https://github.com/acemon33/DW2-TT), which only runs on Windows.

## What you can edit

| Page | What is on it |
| --- | --- |
| **General** | Hero name, bits, rank, last save point, Digi-Beetle name, party overview |
| **Digimon** | All 36 Digimon: species, nickname, Digi-Line position, level, max level, DP, EXP, HP/MP, attack, defense, speed, 12 techs, 22 inherited techs |
| **Items** | The 28 important (story) items and the 48-slot inventory |
| **Server** | The count of each of the 236 items in server storage, with search and an "owned only" filter |
| **Digi-Beetle** | Body, engine, memory, battery, tool box, legs, arm, hand, 5 cannons, 6 devices |
| **Story** | Jump to the start of a mission with a preset, or edit the story flag bytes directly |

## Your save stays intact

- **Only what you change is written.** The editor copies the original 16 KB save and writes the fields it knows over that copy. Every byte it does not understand is kept exactly as it was.
- **The checksum is recomputed** on every save, so the game accepts the file. A save with a wrong checksum still opens, and you get a warning.
- **A backup on every save.** Before overwriting, the editor copies the old file next to it as `<name>.<date-time>.bak`.
- **Tested round trip.** Loading and saving without edits gives back the same bytes. The checksum code is checked against a line-by-line port of the original.

Close the game (or at least don't save in it) while you edit, and reload the memory card in your emulator afterwards.

## Download

Get the file for your system from the [latest release](https://github.com/aldirafa/DW2SaveEditor/releases/latest). Nothing else needs to be installed.

| System | File | First launch |
| --- | --- | --- |
| macOS, Apple Silicon | `DW2SaveEditor-<version>-osx-arm64.zip` | Unzip, move *DW2 Save Editor* to Applications, then see below |
| macOS, Intel | `DW2SaveEditor-<version>-osx-x64.zip` | Same as above |
| Windows 10/11 (64-bit) | `DW2SaveEditor-<version>-win-x64.zip` | Unzip and run `DW2SaveEditor.exe`. If SmartScreen appears, choose *More info* → *Run anyway* |
| Linux (x64) | `DW2SaveEditor-<version>-linux-x64.tar.gz` | Extract and run `./DW2SaveEditor` |

The macOS app is not notarized by Apple, so the first launch is blocked. Open **System Settings → Privacy & Security** and click **Open Anyway**, or run:

```bash
xattr -dr com.apple.quarantine "/Applications/DW2 Save Editor.app"
```

More detail per system: [Installation](https://github.com/aldirafa/DW2SaveEditor/wiki/Installation).

## Use it

1. Find your memory card file. DuckStation saves `.mcd` files in its `memcards` folder, ePSXe uses `.mcr`, RetroArch (Beetle PSX) uses `.srm`.
2. Drag the file into the window, or click **Browse…**.
3. Pick a slot on the left, then a page under **Sections**, and edit.
4. Click **Save** to write back to the same file, or **Save as…** to write a copy.

Supported files: raw 128 KB memory card images (`.mcd`, `.mcr`, `.mc`, `.srm`, …) and raw 16 KB save images. Cards with an extra header (`.gme`, `.vgs`, `.psv`, …) are not read yet. The step-by-step guide is in the [User guide](https://github.com/aldirafa/DW2SaveEditor/wiki/User-Guide).

## Build from source

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```bash
git clone https://github.com/aldirafa/DW2SaveEditor.git
```

```bash
cd DW2SaveEditor && dotnet test
```

```bash
dotnet run --project src/DW2SaveEditor -- path/to/card.mcd
```

Packaging scripts, the project layout and how releases are made are in the [Developer guide](https://github.com/aldirafa/DW2SaveEditor/wiki/Developer-Guide). The save layout is documented in [Save format](https://github.com/aldirafa/DW2SaveEditor/wiki/Save-Format).

## Credits

- [DW2-TT](https://github.com/acemon33/DW2-TT) by acemon33: the original save editor this project ports, and the name, item, tech and story flag tables in `src/DW2SaveEditor.Core/Data/` (GPL-3.0).
- [PSXMCL](https://github.com/aldirafa/PSXMCL): reads and writes PlayStation memory cards.
- [Avalonia](https://avaloniaui.net/) and [Avalonia.FuncUI](https://github.com/fsprojects/Avalonia.FuncUI): the cross-platform UI.

Digimon and Digimon World 2 are trademarks of Bandai Namco. This is a fan project and is not affiliated with them.

## License

[GPL-3.0](./LICENSE), the same license as DW2-TT, whose data this project includes.
