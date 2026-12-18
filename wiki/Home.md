# DW2 Save Editor

A desktop save editor for **Digimon World 2** (PlayStation, USA release `SLUS-01193`) that runs on macOS, Windows and Linux. It opens the memory card file of your emulator, lets you edit any of the three save slots, and writes the save back with a correct checksum.

![The Digimon page of the editor](images/digimon.webp)

## Start here

| I want to… | Read |
| --- | --- |
| Download and open the app | [Installation](Installation) |
| Find my memory card and edit a save | [User guide](User-Guide) |
| Fix "no Digimon World 2 save" and other errors | [Troubleshooting](Troubleshooting) |
| Know what is stored where in a save | [Save format](Save-Format) |
| Build, test or release the app | [Developer guide](Developer-Guide) |

## At a glance

- **Edits:** hero name, bits, rank, save point; all 36 Digimon (species, nickname, Digi-Line, level, stats, techs); important items, inventory and server storage; the 19 Digi-Beetle parts; story flags and mission presets.
- **Files:** raw 128 KB memory card images (`.mcd`, `.mcr`, `.mc`, `.srm`, …) and raw 16 KB save images.
- **Safety:** only the fields you change are written, the checksum is recomputed, and every save first keeps a timestamped `.bak` copy of the file it replaces.
- **Region:** the USA release only. The European and Japanese saves are not supported.

## About

DW2 Save Editor is a cross-platform rewrite of the save editor in [DW2-TT](https://github.com/acemon33/DW2-TT), written in F# with [Avalonia.FuncUI](https://github.com/fsprojects/Avalonia.FuncUI) and [PSXMCL](https://github.com/aldirafa/PSXMCL). It is licensed under GPL-3.0.
