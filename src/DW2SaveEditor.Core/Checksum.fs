namespace DW2SaveEditor.Core

/// The checksum Digimon World 2 stores at the end of its 0x4000-byte save image.
module Checksum =

    /// Size of the save image the checksum covers.
    [<Literal>]
    let ImageSize = 0x4000

    /// A word that is part of the checksum input; kept as the game wrote it.
    [<Literal>]
    let SeedOffset = 0x3FFC

    /// Where the computed checksum is stored.
    [<Literal>]
    let Offset = 0x3FFE

    /// Computes the checksum of a save image.
    ///
    /// Equivalent to DW2-TT's loop: for each 4-byte group before 0x3FFC,
    /// <c>acc = hi + (acc ^ lo)</c> on 16-bit words, then a final XOR with the word at 0x3FFC.
    /// 16-bit wrap-around gives the same low 16 bits as the original's int arithmetic.
    let compute (image: byte[]) : uint16 =
        let word = Read.u16 image

        let acc =
            seq { 0..4 .. SeedOffset - 4 }
            |> Seq.fold (fun acc i -> word (i + 2) + (acc ^^^ word i)) 0us

        acc ^^^ word SeedOffset

    /// The checksum stored in the image.
    let stored (image: byte[]) : uint16 = Read.u16 image Offset

    let isValid (image: byte[]) : bool = compute image = stored image

    /// Returns a copy of the image with a correct checksum.
    let fix (image: byte[]) : byte[] =
        [ Write.u16 Offset (compute image) ] |> Write.applyTo image
