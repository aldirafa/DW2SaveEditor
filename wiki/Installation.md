# Installation

Every release on the [Releases page](https://github.com/aldirafa/DW2SaveEditor/releases/latest) has one download per system. The downloads are self-contained: you do not need to install .NET or anything else.

| System | File |
| --- | --- |
| macOS, Apple Silicon (M1 and later) | `DW2SaveEditor-<version>-osx-arm64.zip` |
| macOS, Intel | `DW2SaveEditor-<version>-osx-x64.zip` |
| Windows 10/11, 64-bit | `DW2SaveEditor-<version>-win-x64.zip` |
| Linux, x64 | `DW2SaveEditor-<version>-linux-x64.tar.gz` |

`SHA256SUMS.txt` in the same release lists the checksum of each file.

Not sure which Mac you have? Open  → **About This Mac**. "Chip: Apple M…" means Apple Silicon, "Processor: Intel" means Intel.

## macOS

1. Unzip the download. You get **DW2 Save Editor.app**.
2. Move it to **Applications**.
3. Open it. The app is signed ad hoc, not notarized by Apple, so macOS blocks the first launch with a warning.
4. Open **System Settings → Privacy & Security**, scroll down to the message about *DW2 Save Editor*, and click **Open Anyway**. You only do this once.

Instead of step 4 you can remove the quarantine flag in Terminal:

```bash
xattr -dr com.apple.quarantine "/Applications/DW2 Save Editor.app"
```

macOS 12 (Monterey) or later is required.

## Windows

1. Unzip the download anywhere, for example to `Documents\DW2SaveEditor`.
2. Run `DW2SaveEditor.exe`.
3. If Microsoft Defender SmartScreen says it protected your PC, click **More info**, then **Run anyway**. The program is not signed with a paid certificate, which is why SmartScreen asks.

The first start takes a few seconds longer: the single `.exe` unpacks its libraries once.

## Linux

```bash
tar -xzf DW2SaveEditor-*-linux-x64.tar.gz
```

```bash
./DW2SaveEditor-*-linux-x64/DW2SaveEditor
```

You can pass a memory card to open it at once: `./DW2SaveEditor ~/.local/share/duckstation/memcards/shared_card_1.mcd`.

The app needs an X11 or XWayland session, plus `fontconfig` and `libICU`, which desktop distributions already include. `AppIcon.png` in the archive can be used for a `.desktop` launcher.

![The editor running on Linux](images/linux-general.webp)

## Updating

Download the new release and replace the old app or folder. Settings are not stored anywhere, so there is nothing to migrate.

## Building it yourself

See the [Developer guide](Developer-Guide).
