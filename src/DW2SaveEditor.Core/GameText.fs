namespace DW2SaveEditor.Core

open System

/// Why a string could not be turned into in-game text.
type TextError =
    | UnsupportedCharacter of char
    | TooLong of capacity: int * actual: int

/// Fixed-capacity text in Digimon World 2's own character encoding
/// (hero name, Digi-Beetle name, Digimon nicknames).
///
/// It keeps the raw bytes, so decoding and re-encoding never loses anything,
/// including whatever follows the 0xFF terminator.
type GameText = private { Raw: byte list }

module GameText =

    /// Marks the end of the text; also fills the unused tail of the field.
    [<Literal>]
    let Terminator = 0xFFuy

    let private specialChars =
        [ 0x3Euy, '○'; 0x3Fuy, '×'; 0x40uy, '△'; 0x41uy, '□'; 0x42uy, '&'
          0x44uy, '?'; 0x45uy, '!'; 0x46uy, '/'; 0x47uy, '♪'; 0x49uy, '-'
          0x4Fuy, 'Ω'; 0x54uy, ','; 0x55uy, '.'; 0x56uy, '\''; 0x57uy, '"'
          0x58uy, ';'; 0x59uy, ':'; 0x5Auy, '%'; 0x5Buy, '+'; 0x5Duy, '#'
          0x5Euy, 'õ'; 0x5Fuy, 'ô'; 0x60uy, 'ó'; 0x61uy, 'í'; 0x62uy, 'é'
          0x63uy, 'ê'; 0x64uy, 'á'; 0x65uy, 'à'; 0x66uy, 'â'; 0x67uy, 'ã'
          0x68uy, 'ú'; 0x69uy, 'ç'; 0xFDuy, ' ' ]

    /// 0x00‥0x09 = '0'‥'9', 0x0A‥0x23 = 'A'‥'Z', 0x24‥0x3D = 'a'‥'z', then the specials.
    let private charTable =
        [ yield! List.mapi (fun i c -> byte i, c) [ '0' .. '9' ]
          yield! List.mapi (fun i c -> byte (0x0A + i), c) [ 'A' .. 'Z' ]
          yield! List.mapi (fun i c -> byte (0x24 + i), c) [ 'a' .. 'z' ]
          yield! specialChars ]

    let private byteToChar = Map.ofList charTable
    let private charToByte = charTable |> List.map (fun (b, c) -> c, b) |> Map.ofList

    /// Decodes bytes up to the terminator. Bytes without a known character are shown
    /// as <c>{XX}</c> (two hex digits), which <see cref="encode"/> accepts back.
    let decode (bytes: byte seq) : string =
        bytes
        |> Seq.takeWhile ((<>) Terminator)
        |> Seq.map (fun b ->
            match Map.tryFind b byteToChar with
            | Some c -> string c
            | None -> sprintf "{%02X}" b)
        |> String.concat ""

    /// Encodes a string to game bytes, without terminator or padding.
    let encode (text: string) : Result<byte list, TextError> =
        let isHex (c: char) = Uri.IsHexDigit c

        let rec go (chars: char list) acc =
            match chars with
            | [] -> Ok(List.rev acc)
            | '{' :: h :: l :: '}' :: rest when isHex h && isHex l ->
                go rest (Convert.ToByte(String [| h; l |], 16) :: acc)
            | c :: rest ->
                match Map.tryFind c charToByte with
                | Some b -> go rest (b :: acc)
                | None -> Error(UnsupportedCharacter c)

        go (List.ofSeq text) []

    /// Wraps raw bytes read from a save, as they are.
    let ofRaw (bytes: byte list) : GameText = { Raw = bytes }

    /// The raw bytes, always exactly <see cref="capacity"/> long.
    let raw (text: GameText) : byte list = text.Raw

    /// How many bytes the field holds.
    let capacity (text: GameText) : int = text.Raw.Length

    let toString (text: GameText) : string = decode text.Raw

    /// Builds a field of <paramref name="capacity"/> bytes from a string,
    /// padding the rest with the terminator.
    let tryCreate (capacity: int) (text: string) : Result<GameText, TextError> =
        encode text
        |> Result.bind (fun bytes ->
            if bytes.Length > capacity then
                Error(TooLong(capacity, bytes.Length))
            else
                Ok { Raw = bytes @ List.replicate (capacity - bytes.Length) Terminator })

    /// Replaces the text but keeps the original bytes when the visible text did not change,
    /// so an unedited name round-trips byte for byte.
    let tryUpdate (text: string) (current: GameText) : Result<GameText, TextError> =
        if toString current = text then
            Ok current
        else
            tryCreate (capacity current) text
