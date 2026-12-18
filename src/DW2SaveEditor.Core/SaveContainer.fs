namespace DW2SaveEditor.Core

open PSXMCL

/// Where a save image came from, so it can be written back the same way.
type SaveSource =
    /// A bare 0x4000-byte save image file.
    | RawImage
    /// A save on a raw 128 KB memory card image (.mcr, .mcd, .srm, …).
    | OnMemoryCard of card: MemoryCard.MemoryCard * file: MemoryCard.SaveFile

/// A Digimon World 2 save ready to edit.
type LoadedSave =
    { Source: SaveSource
      Save: SaveData
      /// A short description for picking between several saves on one card.
      Label: string }

type LoadError =
    | UnsupportedSize of int
    | NoDigimonWorld2Save
    | InvalidMemoryCard of string
    | InvalidSave of string

type SaveError =
    | InvalidFields of ValidationError list
    | WriteFailed of string

module SaveContainer =

    /// Product code of the US release, which the save format belongs to.
    [<Literal>]
    let ProductCode = "SLUS-01193"

    /// Directory file names look like "BASLUS-01193…": region, then product code.
    let isDigimonWorld2 (file: MemoryCard.SaveFile) : bool =
        file.DirectoryEntry.FileName.Contains ProductCode

    /// Bytes before <see cref="MemoryCard.SaveFile.Data"/> in the file's first block:
    /// the title frame and the icon frames. The DW2 image starts at the title frame.
    let private framesBeforeData (file: MemoryCard.SaveFile) =
        MemoryCard.FrameSize * (1 + file.IconFrames.Length)

    /// The save image as the game sees it: the file's blocks, from the title frame on.
    let private imageOf (card: MemoryCard.MemoryCard) (file: MemoryCard.SaveFile) : Result<SaveData, LoadError> =
        let blocks =
            file.BlockIndices
            |> Array.collect (fun b -> card.RawData[b * MemoryCard.BlockSize .. (b + 1) * MemoryCard.BlockSize - 1])

        if blocks.Length < SaveImage.Size then
            Error(InvalidSave $"The save '{file.DirectoryEntry.FileName}' is {blocks.Length} bytes, too small.")
        else
            SaveData.tryOfBytes blocks[.. SaveImage.Size - 1] |> Result.mapError InvalidSave

    let private loadCard (bytes: byte[]) : Result<LoadedSave list, LoadError> =
        let card =
            try
                Ok(MemoryCard.readFromBytes bytes)
            with ex ->
                Error(InvalidMemoryCard ex.Message)

        card
        |> Result.bind (fun card ->
            let files = card.Files |> Array.filter isDigimonWorld2 |> List.ofArray

            if files.IsEmpty then
                Error NoDigimonWorld2Save
            else
                files
                |> List.map (fun file ->
                    imageOf card file
                    |> Result.map (fun save ->
                        { Source = OnMemoryCard(card, file)
                          Save = save
                          Label = $"Block {file.BlockIndices[0]}: {file.DirectoryEntry.FileName}" }))
                |> List.fold
                    (fun acc r ->
                        match acc, r with
                        | Ok xs, Ok x -> Ok(x :: xs)
                        | Error e, _
                        | _, Error e -> Error e)
                    (Ok [])
                |> Result.map List.rev)

    /// Loads every Digimon World 2 save from a raw save image or a raw memory card image.
    let load (bytes: byte[]) : Result<LoadedSave list, LoadError> =
        match bytes.Length with
        | SaveImage.Size ->
            SaveData.tryOfBytes bytes
            |> Result.mapError InvalidSave
            |> Result.map (fun save ->
                [ { Source = RawImage
                    Save = save
                    Label = "Save image" } ])
        | MemoryCard.TotalSize -> loadCard bytes
        | n -> Error(UnsupportedSize n)

    /// Puts an encoded save image back where it came from and returns the bytes of the whole file.
    let private wrap (source: SaveSource) (image: byte[]) : Result<byte[], SaveError> =
        match source with
        | RawImage -> Ok image
        | OnMemoryCard(card, file) ->
            // PSXMCL's Data starts after the title and icon frames, which the editor never changes.
            let skip = framesBeforeData file
            let data = Array.append image[skip..] file.Data[SaveImage.Size - skip ..]

            try
                card
                |> MemoryCard.withFileData { file with Data = data }
                |> MemoryCard.writeToBytes
                |> Ok
            with ex ->
                Error(WriteFailed ex.Message)

    /// Encodes the edited save and returns the bytes of the file to write.
    let toBytes (loaded: LoadedSave) : Result<byte[], SaveError> =
        SaveData.toBytes loaded.Save
        |> Result.mapError InvalidFields
        |> Result.bind (wrap loaded.Source)
