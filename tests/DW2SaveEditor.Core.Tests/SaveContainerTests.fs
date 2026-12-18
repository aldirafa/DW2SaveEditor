module DW2SaveEditor.Core.Tests.SaveContainerTests

open System.IO
open Xunit
open DW2SaveEditor.Core
open DW2SaveEditor.Core.Tests.TestData

[<Fact>]
let ``loads a raw save image`` () =
    let image = randomImage 20

    match ok (SaveContainer.load image) with
    | [ loaded ] ->
        Assert.Equal(RawImage, loaded.Source)
        Assert.Equal<byte[]>(image, ok (SaveContainer.toBytes loaded))
    | other -> failwith $"expected one save, got {other.Length}"

[<Fact>]
let ``rejects files of other sizes`` () =
    Assert.Equal(Error(UnsupportedSize 10), SaveContainer.load (Array.zeroCreate 10))

[<Fact>]
let ``reports a card without a Digimon World 2 save`` () =
    let card = memoryCard [ ("BASLUS-00000OTHER", Array.zeroCreate 8192) ]
    Assert.Equal(Error NoDigimonWorld2Save, SaveContainer.load card)

[<Fact>]
let ``finds the save on a memory card and writes an unedited card back unchanged`` () =
    let image = randomImage 21
    let card = memoryCard [ "BASLUS-00000OTHER", Array.zeroCreate 8192; dw2FileName, image ]

    match ok (SaveContainer.load card) with
    | [ loaded ] ->
        Assert.True(SaveData.originalChecksumValid loaded.Save)
        Assert.Equal<byte[]>(image, SaveImage.toBytes loaded.Save.Original)
        Assert.Equal<byte[]>(card, ok (SaveContainer.toBytes loaded))
    | other -> failwith $"expected one save, got {other.Length}"

[<Fact>]
let ``an edit on a memory card survives a reload and touches only the save's blocks`` () =
    let image = randomImage 22
    let card = memoryCard [ (dw2FileName, image) ]
    let loaded = ok (SaveContainer.load card) |> List.exactlyOne

    let edited =
        { loaded with
            Save = loaded.Save |> SaveData.updateSlot 0 (fun s -> { s with Bits = 123456 }) }

    let output = ok (SaveContainer.toBytes edited)
    let reloaded = ok (SaveContainer.load output) |> List.exactlyOne

    Assert.Equal(123456, reloaded.Save.Slots[0].Bits)
    Assert.True(SaveData.originalChecksumValid reloaded.Save)

    // Block 1 starts at 0x2000; the image fills blocks 1 and 2.
    let changed = diff card output
    Assert.NotEmpty changed
    Assert.All(changed, fun i -> Assert.InRange(i, 0x2000 + 0x200, 0x2000 + 0x4000 - 1))

[<Fact>]
let ``an all-zero slot counts as empty`` () =
    let image = randomImage 23
    Array.fill image (SaveData.slotOffset 1) SaveSlot.Size 0uy
    let save = ok (SaveData.tryOfBytes image)
    Assert.True(SaveSlot.isEmpty save.Slots[1])

/// Real memory cards placed in tests/fixtures (not committed) must round-trip byte for byte.
[<Fact>]
let ``real memory cards in tests/fixtures round-trip unchanged`` () =
    let folder = Path.Combine(__SOURCE_DIRECTORY__, "..", "fixtures")

    let files =
        if Directory.Exists folder then
            Directory.GetFiles folder
            |> Array.filter (fun f -> not (Path.GetFileName(f).StartsWith "."))
        else
            [||]

    for file in files do
        let bytes = File.ReadAllBytes file

        for loaded in ok (SaveContainer.load bytes) do
            Assert.True(SaveData.originalChecksumValid loaded.Save, $"{file}: checksum of {loaded.Label}")
            Assert.Equal<byte[]>(bytes, ok (SaveContainer.toBytes loaded))
