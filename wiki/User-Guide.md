# User guide

## Before you start

- Close the game in your emulator, or at least do not save in it while you edit. The emulator writes the whole memory card when the game saves, and would overwrite your edits.
- The editor keeps a backup on every save (see [Saving and backups](#saving-and-backups)), but a copy of your memory card of your own never hurts.

## 1. Find your memory card file

| Emulator | Usual location | Extension |
| --- | --- | --- |
| DuckStation | `memcards` folder in the DuckStation user folder (*Settings → Memory Cards* shows the path) | `.mcd` |
| ePSXe | `memcards` folder next to ePSXe | `.mcr` |
| RetroArch with Beetle PSX / SwanStation | `saves` folder, named after the game | `.srm` |
| Mednafen | `sav` folder | `.mcr` |

The editor needs a **raw** card image: exactly 128 KB (131,072 bytes). Formats with an extra header, such as `.gme`, `.vgs`, `.mcs` or `.psv`, are not read yet. Convert them to a raw card first, for example with MemcardRex.

A raw 16 KB save image (the two blocks of one Digimon World 2 save) also works.

## 2. Open it

Drag the file into the window, or click **Browse…** (or **Open** once a file is open). You can also pass the file on the command line: `DW2SaveEditor card.mcd`.

![Start screen](images/welcome.webp)

If the card holds more than one Digimon World 2 save, a **Save file** picker appears at the top of the sidebar. Save or revert your changes before you switch to another one.

The header shows **Checksum OK** when the save on the card was valid. If it says the checksum was wrong, the save still opens and saving writes a correct checksum.

## 3. Pick a slot and a page

The sidebar lists the three save slots of the game, with the hero name, bits and party size of each. Empty slots say *No save data*; there is nothing useful to edit there.

Under **Sections** are the six pages.

### General

![General page](images/general.webp)

- **Hero name**: up to 6 characters.
- **Bits**: the money.
- **Rank**: Cadet up to Master.
- **Save point**: where the game puts you when the save loads.
- **Play time**: shown as raw bytes; it is not decoded yet.
- **Digi-Beetle name**: up to 8 characters.
- **Party**: the three Digimon in the party. Click one to open it on the Digimon page.

Names can use `0–9`, `A–Z`, `a–z`, space and the symbols the game knows: `○ × △ □ & ? ! / ♪ - Ω , . ' " ; : % + #` and `õ ô ó í é ê á à â ã ú ç`. Anything else is refused with a message. A byte the game uses but that has no character is shown as `{XX}` (two hex digits); you can type that form back.

### Digimon

![Digimon page](images/digimon.webp)

The list on the left shows all 36 places of the Digi-Line. Pick one to edit it on the right:

- **Identity**: species, nickname (up to 14 characters) and **Digi-Line** position: *Party B1/B2/B3*, *Bench*, *Server* or *Empty*.
- **Growth**: level, max level, DP and EXP.
- **Stats**: HP, max HP, MP, max MP, attack, defense, speed.
- **Techs**: the 12 learned techs, and the 22 inherited techs below them.

To add a Digimon, take an *Empty* place, choose a species and set its Digi-Line position. Keep the party at three Digimon at most, as the game does.

### Items

![Items page](images/items.webp)

- **Important items**: the story items. A highlighted chip is owned; click a chip to give or take it.
- **Inventory**: the 48 inventory slots. Choose *None* to empty a slot.

### Server

![Server page](images/server.webp)

The count, 0 to 99, of every one of the 236 items you can keep in server storage. Type in **Search items…** to filter by name, and tick **Owned only** to hide items you have none of.

### Digi-Beetle

![Digi-Beetle page](images/digi-beetle.webp)

The 19 part slots: body, engine, memory, battery, tool box, legs, arm, hand, cannons 1–5 and devices 1–6. Each slot lists only the parts that fit it. The **Flag** next to each part is stored raw; what it means is not known yet, so leave it as it is unless you know better.

### Story

![Story page](images/story.webp)

- **Story preset**: pick a mission and click **Apply** to set the story flags to the start of that mission. This is the quickest way to replay or skip part of the story. It changes many flags at once, so keep the backup.
- **Game story**: the main story progress byte (offset `0x1050` in the slot).
- **Flags (hex)**: the other story flag bytes between `0x1012` and `0x104F` that the game data knows, in hexadecimal.

## Saving and backups

- **Save** is enabled once you change something; an amber *Unsaved changes* marker shows in the header. It writes to the file you opened.
- **Save as…** writes to a new file and leaves the original alone.
- **Revert** throws away all changes since the last save.

Before overwriting a file, the editor copies it next to itself as `<name>.<yyyyMMdd-HHmmss>.bak`, for example `card.mcd.20261218-142301.bak`. To go back, delete the edited file and rename the backup to the original name. Old backups are never removed automatically.

Then load the memory card again in your emulator: restart the game, or use the emulator's option to swap or reload memory cards.

## Something went wrong?

See [Troubleshooting](Troubleshooting).
