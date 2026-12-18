# Save format

The layout of a Digimon World 2 save (USA, `SLUS-01193`), as the editor reads and writes it. It is a port of what [DW2-TT](https://github.com/acemon33/DW2-TT) found; the code lives in `src/DW2SaveEditor.Core/SaveData.fs`.

All numbers are little-endian. Offsets are hexadecimal. Fields marked *unknown* are kept byte for byte by the editor.

## On the memory card

A PlayStation memory card is 128 KB: 16 blocks of 8 KB, each made of 64 frames of 128 bytes. Block 0 is the directory; blocks 1–15 hold saves.

A Digimon World 2 save uses **two linked blocks**, 16 KB in total. Its directory entry has a file name that starts with `BASLUS-01193` (region `BA` = America, then the product code). The editor finds saves by looking for `SLUS-01193` in that name, so one card can hold several.

The **save image** is the 0x4000 bytes of those two blocks, starting at the file's first frame. It is what a raw 16 KB save file contains.

## Save image (0x4000 bytes)

| Offset | Size | Contents |
| --- | --- | --- |
| `0000` | `0200` | Title frame and 3 icon frames, as on every PS1 save. Not edited. |
| `0200` | `1058` | Slot 1 |
| `1258` | `1058` | Slot 2 |
| `22B0` | `1058` | Slot 3 |
| `3308` | `0CF4` | *Unknown*, kept as is |
| `3FFC` | 2 | Checksum seed, kept as is |
| `3FFE` | 2 | Checksum |

## Slot (0x1058 bytes)

Offsets are from the start of the slot.

| Offset | Size | Type | Field |
| --- | --- | --- | --- |
| `000` | 1 | u8 | Save point: area |
| `00D` | 1 | u8 | Save point: location |
| `010` | 4 | bytes | Play time (encoding unknown) |
| `014` | 4 | i32 | Bits |
| `01E` | 1 | u8 | Rank: `00` Cadet … `0A` Master |
| `020` | 6 | text | Hero name |
| `038` | 19 × 2 | u16 | Digi-Beetle part ids, in [part order](#digi-beetle-parts) |
| `05E` | 19 × 1 | u8 | Digi-Beetle part flags (meaning unknown) |
| `072` | 48 × 2 | u16 | Inventory item ids, `0` = empty |
| `0DD` | 8 | text | Digi-Beetle name |
| `0F0` | 36 × `5C` | | [Digimon](#digimon-0x5c-bytes) |
| `DE2` | 236 × 2 | u16 | Server storage: entry *i* is the count of item id *i* + 1 |
| `FBA` | 28 × 2 | u16 | Important items, in the order of `config.xml`: `0` = not owned, `1` = owned |
| `1012`–`1050` | 63 | bytes | Story and event flags |
| `1050` | 1 | u8 | Story progress (the last byte of the flag range) |

Bytes between the listed fields are unknown and kept as they are. A slot that was never saved is all zeros.

The save point is the pair (area, location); `config.xml` lists the named pairs. The mission presets in `config.xml` are lists of (flag address, value) pairs written into the flag range.

### Digi-Beetle parts

The 19 entries, in order: body, engine, memory, battery, tool box, legs, arm, hand, cannon 1–5, device 1–6. Part ids are per kind and listed in `config.xml`.

## Digimon (0x5C bytes)

Offsets are from the start of the record. Record *n* (0–35) starts at slot offset `0F0 + n × 5C`.

| Offset | Size | Type | Field |
| --- | --- | --- | --- |
| `00` | 1 | u8 | Digi-Line status: `0` empty, `1` server, `2` bench, `3`/`4`/`5` party B1/B2/B3 |
| `01` | 1 | u8 | Species id (`data.xml`) |
| `02`–`0C` | 11 | | *Unknown* |
| `0D` | 1 | u8 | Level |
| `0E` | 1 | u8 | DP |
| `0F` | 1 | u8 | Max level |
| `10` | 4 | u32 | EXP |
| `14` | 2 | u16 | Max HP |
| `16` | 2 | u16 | HP |
| `18` | 2 | u16 | Max MP |
| `1A` | 2 | u16 | MP |
| `1C` | 2 | u16 | Attack |
| `1E` | 2 | u16 | Defense |
| `20` | 2 | u16 | Speed |
| `22` | 12 | u8 | Tech ids (`data.xml`), `0` = none |
| `2E` | 22 | u8 | Inherited tech ids |
| `44`–`4B` | 8 | | *Unknown* |
| `4C` | 14 | text | Nickname |
| `5A` | 2 | | *Unknown* |

## Text

Names are fixed-size fields in the game's own encoding. The text ends at the first `FF`; the rest of the field is filled with `FF`.

| Bytes | Characters |
| --- | --- |
| `00`–`09` | `0`–`9` |
| `0A`–`23` | `A`–`Z` |
| `24`–`3D` | `a`–`z` |
| `3E` `3F` `40` `41` | `○` `×` `△` `□` |
| `42` `44` `45` `46` `47` `49` | `&` `?` `!` `/` `♪` `-` |
| `4F` | `Ω` |
| `54` `55` `56` `57` `58` `59` `5A` `5B` `5D` | `,` `.` `'` `"` `;` `:` `%` `+` `#` |
| `5E`–`69` | `õ` `ô` `ó` `í` `é` `ê` `á` `à` `â` `ã` `ú` `ç` |
| `FD` | space |
| `FF` | end of text |

The editor shows any other byte as `{XX}` and accepts that form back, so no name is ever changed by loading and saving it.

## Checksum

The game checks a 16-bit value at `3FFE`, computed over the whole image before it:

```text
acc = 0
for i = 0000, 0004, 0008, … , 3FF8:
    lo  = u16 at i
    hi  = u16 at i + 2
    acc = (hi + (acc XOR lo)) mod 0x10000
checksum = acc XOR (u16 at 3FFC)
```

The word at `3FFC` takes part in the checksum but is never changed by the editor. After every edit, the editor writes the new checksum to `3FFE`.

## Reference data

Names for ids come from DW2-TT's *Vanilla* data, embedded in the editor:

- `src/DW2SaveEditor.Core/Data/Vanilla/data.xml`: Digimon species and techs.
- `src/DW2SaveEditor.Core/Data/Vanilla/config.xml`: items, important items, ranks, save points, Digi-Beetle parts, flag addresses and names, mission presets.

DW2-TT also has data for fan patches (Faithful and others); the editor only uses Vanilla.
