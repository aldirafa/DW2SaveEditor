# Developer guide

## Requirements

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Any editor with F# support: VS Code with Ionide, Rider, or Visual Studio.
- Packaging the macOS app needs a Mac (it uses `sips`, `iconutil`, `codesign` and `ditto`). Windows and Linux builds can be made on any system.

## Build, test, run

```bash
dotnet build
```

```bash
dotnet test
```

```bash
dotnet run --project src/DW2SaveEditor -- path/to/card.mcd
```

The file argument is optional.

### Testing with real memory cards

Put your own memory cards in `tests/fixtures/`. The test `real memory cards in tests/fixtures round-trip unchanged` loads every file there, checks each save's checksum and checks that saving without edits gives back the same bytes. The folder is in `.gitignore`, so personal saves are never committed.

## Project layout

```text
DW2SaveEditor.slnx
Directory.Build.props            shared settings (FSharp.Core version)
src/
  DW2SaveEditor.Core/            the save format; no UI
    Binary.fs                    little-endian reads, Write values
    GameText.fs                  the game's text encoding
    Checksum.fs                  the save checksum
    SaveData.fs                  Digimon, SaveSlot, SaveImage, SaveData
    GameData.fs                  names from the embedded XML
    SaveContainer.fs             raw image or memory card in, bytes out (PSXMCL)
    Data/Vanilla/*.xml           tables from DW2-TT
  DW2SaveEditor/                 the Avalonia.FuncUI app
    State.fs                     Model, Msg, update (Elmish)
    Look.fs                      icons, colours, grid backdrop
    Widgets.fs                   small view helpers
    Views.fs                     the pages
    Program.fs                   window, effects, drag and drop, entry point
tests/DW2SaveEditor.Core.Tests/  xUnit tests for Core
scripts/                         packaging
wiki/                            the source of this wiki
docs/screenshots/                screenshots for the README and the wiki
assets/                          app icon, README hero
```

## Design

The code is functional first: immutable data, pure functions, side effects at the edges.

- **Lossless decoding.** `SaveData` holds the decoded slots plus the original `SaveImage`. Encoding turns the slots into a list of `Write { Offset; Bytes }` values and applies them to a *copy* of the original image, then fixes the checksum. Bytes the editor does not model are never touched, so an unedited save round-trips exactly.
- **Validation instead of exceptions.** `SaveData.toBytes` returns `Result`: wrong list lengths come back as `ValidationError`s rather than being written.
- **Text is raw bytes.** `GameText` keeps the original bytes; `tryUpdate` only re-encodes when the visible text changed.
- **MVU.** `State.update` is pure. File dialogs and file access are behind the `Effects` record that `Program.fs` provides, so the update logic can be tested without a window.
- **Containers.** `SaveContainer.load` accepts a raw 16 KB image or a raw 128 KB card. For cards, PSXMCL finds the files; the editor rebuilds the save image from the file's blocks (including the title and icon frames, which the checksum covers) and writes it back with `MemoryCard.withFileData`.

## Packaging

```bash
scripts/package-mac.sh
```

Builds `dist/DW2 Save Editor.app` (Apple Silicon) and `dist/DW2SaveEditor-<version>-osx-arm64.zip`. Use `RID=osx-x64` for Intel and `VERSION=0.2.0` to set the version.

```bash
RID=win-x64 scripts/package-portable.sh
```

Builds a self-contained single-file `DW2SaveEditor.exe` into `dist/DW2SaveEditor-<version>-win-x64.zip`. `RID=linux-x64` builds the Linux `.tar.gz`. These two work on any OS.

## Continuous integration

`.github/workflows/` has three workflows:

| Workflow | When | What |
| --- | --- | --- |
| `ci.yml` | Push to `main`, pull requests | Build and test on Linux, macOS and Windows |
| `release.yml` | Push of a `v*` tag | Test, package all four targets, publish a GitHub release with the files and `SHA256SUMS.txt` |
| `wiki.yml` | Push to `main` that changes `wiki/` or `docs/screenshots/` | Copy `wiki/` and the screenshots to the GitHub wiki |

## Making a release

1. Make sure `main` is green.
2. Tag and push:

```bash
git tag v0.2.0
```

```bash
git push origin v0.2.0
```

The release workflow builds everything and creates the release *DW2 Save Editor v0.2.0* with generated notes. The version shown in the apps comes from the tag. Creating a release with a new tag in the GitHub web UI works too: the workflow adds the files to that release.

## Editing the wiki

Edit the Markdown files in `wiki/` and commit them like code. On push to `main`, `wiki.yml` publishes them; pictures from `docs/screenshots/` are copied to `images/` in the wiki. Pages link to each other by page name, for example `[User guide](User-Guide)`; `_Sidebar.md` and `_Footer.md` are shown on every page.

Edits made in the wiki's web editor are overwritten by the next sync, so make changes in `wiki/`.

One-time setup: the GitHub wiki repository only exists after its first page is saved. Open the **Wiki** tab, create any page, then run the *Wiki* workflow (or push a change to `wiki/`).

## Ideas and open questions

- Decode the play time bytes and the Digi-Beetle part flags.
- Read card formats with headers (`.gme`, `.vgs`, `.mcs`, `.psv`).
- Support the European and Japanese releases.
- Open `.mcd` files from Finder or Explorer by double-click.
