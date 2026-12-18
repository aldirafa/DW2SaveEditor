module DW2SaveEditor.Core.Tests.SaveDataTests

open Xunit
open DW2SaveEditor.Core
open DW2SaveEditor.Core.Tests.TestData

let private load seed = randomImage seed |> SaveData.tryOfBytes |> ok

[<Theory>]
[<InlineData(1)>]
[<InlineData(2)>]
[<InlineData(3)>]
let ``an unedited save encodes to the same bytes`` (seed: int) =
    let image = randomImage seed
    let save = ok (SaveData.tryOfBytes image)
    Assert.True(SaveData.originalChecksumValid save)
    Assert.Equal<byte[]>(image, ok (SaveData.toBytes save))

[<Fact>]
let ``rejects images of the wrong size`` () =
    Assert.True(Result.isError (SaveData.tryOfBytes (Array.zeroCreate 100)))

[<Fact>]
let ``reports a bad checksum in the original`` () =
    let image = randomImage 4
    image[0x1000] <- image[0x1000] ^^^ 0xFFuy
    Assert.False(SaveData.originalChecksumValid (ok (SaveData.tryOfBytes image)))

[<Fact>]
let ``editing bits only touches that field and the checksum`` () =
    let image = randomImage 5
    let save = ok (SaveData.tryOfBytes image)
    let slot = 1
    let newBits = ~~~save.Slots[slot].Bits // differs in every byte

    let edited =
        save |> SaveData.updateSlot slot (fun s -> { s with Bits = newBits })

    let output = ok (SaveData.toBytes edited)
    let field = SaveData.slotOffset slot + 0x14

    Assert.Equal(newBits, Read.i32 output field)
    Assert.True(Checksum.isValid output)

    Assert.Subset<int>(
        System.Collections.Generic.HashSet<int>([ field .. field + 3 ] @ [ Checksum.Offset; Checksum.Offset + 1 ]),
        System.Collections.Generic.HashSet<int>(diff image output)
    )

[<Fact>]
let ``editing never changes the original image`` () =
    let image = randomImage 6
    let save = ok (SaveData.tryOfBytes image)
    let before = SaveImage.toBytes save.Original

    save
    |> SaveData.updateSlot 0 (fun s -> { s with Rank = s.Rank + 1uy })
    |> SaveData.toBytes
    |> ok
    |> ignore

    Assert.Equal<byte[]>(before, SaveImage.toBytes save.Original)

[<Fact>]
let ``digimon fields land at their offsets`` () =
    let save = load 7

    let edited =
        save
        |> SaveData.updateDigimon 2 5 (fun d ->
            { d with
                Exp = 0x01020304u
                Speed = 999us
                Status = Party2
                Name = ok (GameText.tryCreate Digimon.NameCapacity "Agu") })

    let output = ok (SaveData.toBytes edited)
    let start = SaveData.slotOffset 2 + SaveSlot.DigimonOffset + 5 * Digimon.Size

    Assert.Equal(0x01020304u, Read.u32 output (start + 0x10))
    Assert.Equal(999us, Read.u16 output (start + 0x20))
    Assert.Equal(4uy, output[start])
    Assert.Equal("Agu", GameText.decode output[start + 0x4C .. start + 0x4C + 13])

    // and the edit decodes back
    let reread = ok (SaveData.tryOfBytes output)
    Assert.Equal(edited.Slots[2].Digimon[5], reread.Slots[2].Digimon[5])

[<Fact>]
let ``decode then encode then decode gives the same model`` () =
    let save = load 8

    let edited =
        save
        |> SaveData.updateSlot 0 (fun s ->
            { s with
                Inventory = List.replicate SaveSlot.InventoryCount 3us
                ServerItems = List.init SaveSlot.ServerItemCount (fun i -> uint16 (i % 100))
                BeetleParts = s.BeetleParts |> List.map (fun p -> { p with Flag = 1uy })
                SavePoint = { Area = 0x2Duy; Location = 0x06uy } })

    let reread = ok (SaveData.tryOfBytes (ok (SaveData.toBytes edited)))
    Assert.Equal<SaveSlot list>(edited.Slots, reread.Slots)

[<Fact>]
let ``wrong list lengths are reported instead of written`` () =
    let save =
        load 9
        |> SaveData.updateDigimon 0 0 (fun d -> { d with Techs = [ 1uy; 2uy ] })
        |> SaveData.updateSlot 1 (fun s -> { s with Inventory = [] })

    match SaveData.toBytes save with
    | Ok _ -> failwith "expected validation errors"
    | Error errors ->
        Assert.Equal<ValidationError list>(
            [ { Field = "Slots[0].Digimon[0].Techs"
                Expected = 12
                Actual = 2 }
              { Field = "Slots[1].Inventory"
                Expected = 48
                Actual = 0 } ],
            errors
        )

[<Fact>]
let ``flags are addressed by slot-relative offset`` () =
    let slot = (load 10).Slots[0]

    let updated = SaveSlot.trySetFlag SaveSlot.StoryProgressOffset 0x2Auy slot

    Assert.Equal(Some 0x2Auy, updated |> Option.map SaveSlot.storyProgress)
    Assert.Equal(Some(List.last updated.Value.ProgressFlags), Some 0x2Auy)
    Assert.Equal(None, SaveSlot.trySetFlag 0x1011 0uy slot)
    Assert.Equal(None, SaveSlot.tryFlag 0x1051 slot)

[<Fact>]
let ``flags write to the right place in the image`` () =
    let save =
        load 11
        |> SaveData.updateSlot 2 (fun s -> (SaveSlot.trySetFlag 0x1020 0x77uy s).Value)

    let output = ok (SaveData.toBytes save)
    Assert.Equal(0x77uy, output[SaveData.slotOffset 2 + 0x1020])
