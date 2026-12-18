# Troubleshooting

## "This memory card has no Digimon World 2 (USA, SLUS-01193) save."

- The card holds no save of the USA release. Saves of the European or Japanese release are not supported.
- Some emulators use one card per game, others one shared card. Make sure you opened the card the game actually saved to; DuckStation, for example, can be set to per-game cards in *Settings → Memory Cards*.

## "Unsupported file size (… bytes)."

The editor reads raw memory cards of exactly 131,072 bytes and raw save images of exactly 16,384 bytes. A different size usually means a card format with a header (`.gme`, `.vgs`, `.mcs`, `.psv`, …). Convert it to a raw `.mcr`/`.mcd` card with a tool such as MemcardRex and open that.

## "The game cannot show the character '…'." / "Too long"

Names use the game's own character set and have a fixed length: hero 6, Digi-Beetle 8, Digimon nickname 14. See the list of allowed characters in the [User guide](User-Guide#general).

## The checksum was wrong

The editor still opens the save and writes a correct checksum when you save. A wrong checksum usually means the save was changed by another tool; check in the game that the slot loads before you rely on it.

## My edits are not in the game

- The emulator was still running and saved over the card. Close the game, edit again, then start it.
- The emulator keeps the card in memory. Restart the game, or reload the memory card from the emulator's menu.
- You used **Save as…**: the original file is unchanged. Point the emulator at the new file, or save to the original.

## I want my old save back

Every save first copies the old file to `<name>.<date-time>.bak` next to it. Delete or rename the edited file, then rename the backup to the original file name.

## macOS says the app "cannot be opened" or "is damaged"

The app is not notarized by Apple. See [Installation → macOS](Installation#macos): use **Open Anyway** in *Privacy & Security*, or run `xattr -dr com.apple.quarantine` on the app.

## Still stuck?

Open an [issue](https://github.com/aldirafa/DW2SaveEditor/issues) with the message you see, your system and your emulator. Please do not attach a memory card unless you are fine with sharing it.
