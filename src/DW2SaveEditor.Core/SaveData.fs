namespace DW2SaveEditor.Core

// Layout of the Digimon World 2 (US, SLUS-01193) save image, ported from DW2-TT.
//
//   0x0000  title + icon frames (0x200 bytes, as on the memory card)
//   0x0200  slot 1  (0x1058 bytes)
//   0x1258  slot 2
//   0x22B0  slot 3
//   0x3FFC  checksum seed (kept as is)
//   0x3FFE  checksum
//
// Every type below is immutable and lossless. Fields that are not modelled stay in the
// original image, which is never mutated: encoding writes the modelled fields over a copy.

/// Where a Digimon sits in the Digi-Line.
type DigiLineStatus =
    | Empty
    | Server
    | Bench
    | Party1
    | Party2
    | Party3
    /// A value the editor does not know; kept so it can be written back unchanged.
    | UnknownStatus of byte

module DigiLineStatus =

    let ofByte =
        function
        | 0uy -> Empty
        | 1uy -> Server
        | 2uy -> Bench
        | 3uy -> Party1
        | 4uy -> Party2
        | 5uy -> Party3
        | b -> UnknownStatus b

    let toByte =
        function
        | Empty -> 0uy
        | Server -> 1uy
        | Bench -> 2uy
        | Party1 -> 3uy
        | Party2 -> 4uy
        | Party3 -> 5uy
        | UnknownStatus b -> b

/// One Digimon record (0x5C bytes).
type Digimon =
    { Status: DigiLineStatus
      /// Species id; names are in <see cref="GameData.Digimon"/>.
      Species: byte
      Level: byte
      Dp: byte
      MaxLevel: byte
      Exp: uint32
      MaxHp: uint16
      Hp: uint16
      MaxMp: uint16
      Mp: uint16
      Attack: uint16
      Defense: uint16
      Speed: uint16
      /// 12 tech ids; names are in <see cref="GameData.Techs"/>.
      Techs: byte list
      /// 22 inherited tech ids.
      InheritedTechs: byte list
      /// Nickname, 14 bytes.
      Name: GameText }

/// A field whose length does not match the save format.
type ValidationError =
    { Field: string
      Expected: int
      Actual: int }

module private Validate =

    let length field expected actual =
        if expected = actual then
            []
        else
            [ { Field = field
                Expected = expected
                Actual = actual } ]

    let toResult value errors =
        match errors with
        | [] -> Ok value
        | errs -> Error errs

module Digimon =

    [<Literal>]
    let Size = 0x5C

    [<Literal>]
    let TechCount = 12

    [<Literal>]
    let InheritedTechCount = 22

    [<Literal>]
    let NameCapacity = 14

    /// Reads the Digimon that starts at <paramref name="offset"/>.
    let decode (data: byte[]) (offset: int) : Digimon =
        let at o = offset + o

        { Status = DigiLineStatus.ofByte (Read.u8 data (at 0x00))
          Species = Read.u8 data (at 0x01)
          Level = Read.u8 data (at 0x0D)
          Dp = Read.u8 data (at 0x0E)
          MaxLevel = Read.u8 data (at 0x0F)
          Exp = Read.u32 data (at 0x10)
          MaxHp = Read.u16 data (at 0x14)
          Hp = Read.u16 data (at 0x16)
          MaxMp = Read.u16 data (at 0x18)
          Mp = Read.u16 data (at 0x1A)
          Attack = Read.u16 data (at 0x1C)
          Defense = Read.u16 data (at 0x1E)
          Speed = Read.u16 data (at 0x20)
          Techs = Read.u8s data (at 0x22) TechCount
          InheritedTechs = Read.u8s data (at 0x2E) InheritedTechCount
          Name = GameText.ofRaw (Read.u8s data (at 0x4C) NameCapacity) }

    /// Writes for a Digimon, relative to the start of its record.
    let encode (d: Digimon) : Write list =
        [ Write.u8 0x00 (DigiLineStatus.toByte d.Status)
          Write.u8 0x01 d.Species
          Write.u8 0x0D d.Level
          Write.u8 0x0E d.Dp
          Write.u8 0x0F d.MaxLevel
          Write.u32 0x10 d.Exp
          Write.u16 0x14 d.MaxHp
          Write.u16 0x16 d.Hp
          Write.u16 0x18 d.MaxMp
          Write.u16 0x1A d.Mp
          Write.u16 0x1C d.Attack
          Write.u16 0x1E d.Defense
          Write.u16 0x20 d.Speed
          Write.u8s 0x22 d.Techs
          Write.u8s 0x2E d.InheritedTechs
          Write.u8s 0x4C (GameText.raw d.Name) ]

    let validate (path: string) (d: Digimon) : ValidationError list =
        Validate.length $"{path}.Techs" TechCount d.Techs.Length
        @ Validate.length $"{path}.InheritedTechs" InheritedTechCount d.InheritedTechs.Length
        @ Validate.length $"{path}.Name" NameCapacity (GameText.capacity d.Name)

/// Last save point: area and location id (names are in <see cref="GameData.SavePoints"/>).
type SavePoint = { Area: byte; Location: byte }

/// What kind of part goes into a Digi-Beetle part slot.
type BeetlePartKind =
    | Body
    | Engine
    | Memory
    | Battery
    | ToolBox
    | Leg
    | Arm
    | Hand
    | Cannon
    | Device

/// One installed Digi-Beetle part and its flag byte.
type BeetlePart = { Part: uint16; Flag: byte }

/// One of the three save slots (0x1058 bytes).
type SaveSlot =
    { SavePoint: SavePoint
      /// Four raw bytes the original editor shows as hex.
      PlayTime: byte list
      Bits: int32
      /// Rank id; names are in <see cref="GameData.Ranks"/>.
      Rank: byte
      /// 6 bytes.
      HeroName: GameText
      /// 8 bytes.
      BeetleName: GameText
      /// 19 parts, in the order of <see cref="SaveSlot.beetlePartKinds"/>.
      BeetleParts: BeetlePart list
      /// 48 item ids carried by the player.
      Inventory: uint16 list
      /// 36 Digimon.
      Digimon: Digimon list
      /// 236 counts; entry i is the count of the item with id i + 1.
      ServerItems: uint16 list
      /// 28 values; 0 = not owned, 1 = owned.
      ImportantItems: uint16 list
      /// Story/progress flag bytes from slot offset 0x1012 to 0x1050 inclusive.
      /// Use <see cref="SaveSlot.tryFlag"/> / <see cref="SaveSlot.trySetFlag"/> to address them.
      ProgressFlags: byte list }

module SaveSlot =

    [<Literal>]
    let Size = 0x1058

    [<Literal>]
    let HeroNameCapacity = 6

    [<Literal>]
    let BeetleNameCapacity = 8

    [<Literal>]
    let PlayTimeLength = 4

    [<Literal>]
    let InventoryCount = 48

    [<Literal>]
    let DigimonCount = 36

    [<Literal>]
    let ServerItemCount = 236

    [<Literal>]
    let ImportantItemCount = 28

    [<Literal>]
    let DigimonOffset = 0xF0

    /// First slot offset covered by <see cref="SaveSlot.ProgressFlags"/>.
    [<Literal>]
    let FlagsStart = 0x1012

    /// Last slot offset covered by <see cref="SaveSlot.ProgressFlags"/>.
    [<Literal>]
    let FlagsEnd = 0x1050

    /// The flag byte that holds the story progress.
    [<Literal>]
    let StoryProgressOffset = 0x1050

    let FlagsLength = FlagsEnd - FlagsStart + 1

    /// The kind of each of the 19 part slots, in save order.
    let beetlePartKinds: BeetlePartKind list =
        [ Body; Engine; Memory; Battery; ToolBox; Leg; Arm; Hand ]
        @ List.replicate 5 Cannon
        @ List.replicate 6 Device

    let BeetlePartCount = beetlePartKinds.Length

    let decode (data: byte[]) (offset: int) : SaveSlot =
        let at o = offset + o

        let parts =
            List.zip (Read.u16s data (at 0x38) BeetlePartCount) (Read.u8s data (at 0x5E) BeetlePartCount)
            |> List.map (fun (part, flag) -> { Part = part; Flag = flag })

        { SavePoint =
            { Area = Read.u8 data (at 0x00)
              Location = Read.u8 data (at 0x0D) }
          PlayTime = Read.u8s data (at 0x10) PlayTimeLength
          Bits = Read.i32 data (at 0x14)
          Rank = Read.u8 data (at 0x1E)
          HeroName = GameText.ofRaw (Read.u8s data (at 0x20) HeroNameCapacity)
          BeetleName = GameText.ofRaw (Read.u8s data (at 0xDD) BeetleNameCapacity)
          BeetleParts = parts
          Inventory = Read.u16s data (at 0x72) InventoryCount
          Digimon = List.init DigimonCount (fun i -> Digimon.decode data (at (DigimonOffset + i * Digimon.Size)))
          ServerItems = Read.u16s data (at 0xDE2) ServerItemCount
          ImportantItems = Read.u16s data (at 0xFBA) ImportantItemCount
          ProgressFlags = Read.u8s data (at FlagsStart) FlagsLength }

    /// Writes for a slot, relative to the start of the slot.
    let encode (s: SaveSlot) : Write list =
        [ Write.u8 0x00 s.SavePoint.Area
          Write.u8 0x0D s.SavePoint.Location
          Write.u8s 0x10 s.PlayTime
          Write.i32 0x14 s.Bits
          Write.u8 0x1E s.Rank
          Write.u8s 0x20 (GameText.raw s.HeroName)
          Write.u16s 0x38 (s.BeetleParts |> List.map _.Part)
          Write.u8s 0x5E (s.BeetleParts |> List.map _.Flag)
          Write.u16s 0x72 s.Inventory
          Write.u8s 0xDD (GameText.raw s.BeetleName)
          yield!
              s.Digimon
              |> List.mapi (fun i d -> Digimon.encode d |> List.map (Write.shift (DigimonOffset + i * Digimon.Size)))
              |> List.concat
          Write.u16s 0xDE2 s.ServerItems
          Write.u16s 0xFBA s.ImportantItems
          Write.u8s FlagsStart s.ProgressFlags ]

    let validate (path: string) (s: SaveSlot) : ValidationError list =
        let len field expected actual =
            Validate.length $"{path}.{field}" expected actual

        len "PlayTime" PlayTimeLength s.PlayTime.Length
        @ len "HeroName" HeroNameCapacity (GameText.capacity s.HeroName)
        @ len "BeetleName" BeetleNameCapacity (GameText.capacity s.BeetleName)
        @ len "BeetleParts" BeetlePartCount s.BeetleParts.Length
        @ len "Inventory" InventoryCount s.Inventory.Length
        @ len "Digimon" DigimonCount s.Digimon.Length
        @ (s.Digimon |> List.mapi (fun i d -> Digimon.validate $"{path}.Digimon[{i}]" d) |> List.concat)
        @ len "ServerItems" ServerItemCount s.ServerItems.Length
        @ len "ImportantItems" ImportantItemCount s.ImportantItems.Length
        @ len "ProgressFlags" FlagsLength s.ProgressFlags.Length

    let private flagIndex (address: int) =
        if address >= FlagsStart && address <= FlagsEnd then
            Some(address - FlagsStart)
        else
            None

    /// The flag byte at a slot-relative address (0x1012‥0x1050), as used in <see cref="GameData"/>.
    let tryFlag (address: int) (s: SaveSlot) : byte option =
        flagIndex address |> Option.bind (fun i -> List.tryItem i s.ProgressFlags)

    /// Sets the flag byte at a slot-relative address; <c>None</c> when the address is outside the flag range.
    let trySetFlag (address: int) (value: byte) (s: SaveSlot) : SaveSlot option =
        flagIndex address
        |> Option.map (fun i ->
            { s with
                ProgressFlags = List.updateAt i value s.ProgressFlags })

    /// Sets several flags at once (e.g. a mission preset). <c>None</c> if any address is out of range.
    let trySetFlags (flags: (int * byte) list) (s: SaveSlot) : SaveSlot option =
        flags
        |> List.fold (fun acc (address, value) -> acc |> Option.bind (trySetFlag address value)) (Some s)

    let storyProgress (s: SaveSlot) : byte =
        tryFlag StoryProgressOffset s |> Option.defaultValue 0uy

    /// An unused slot is all zeros; a real hero name always contains a terminator or a non-zero byte.
    let isEmpty (s: SaveSlot) : bool =
        GameText.raw s.HeroName |> List.forall ((=) 0uy)
        && s.Digimon |> List.forall (fun d -> d.Status = Empty)

/// The raw 0x4000-byte save image. Its bytes are copied in and out, so it cannot change.
type SaveImage = private { Bytes: byte[] }

module SaveImage =

    [<Literal>]
    let Size = Checksum.ImageSize

    let tryOfBytes (bytes: byte[]) : Result<SaveImage, string> =
        if isNull bytes then
            Error "No data."
        elif bytes.Length <> Size then
            Error $"A Digimon World 2 save image is {Size} bytes, got {bytes.Length}."
        else
            Ok { Bytes = Array.copy bytes }

    let toBytes (image: SaveImage) : byte[] = Array.copy image.Bytes

    let checksumValid (image: SaveImage) : bool = Checksum.isValid image.Bytes

    /// Applies writes and recomputes the checksum, returning new bytes.
    let internal render (writes: Write seq) (image: SaveImage) : byte[] =
        writes |> Write.applyTo image.Bytes |> Checksum.fix

    let internal bytes (image: SaveImage) = image.Bytes

/// A decoded save: the three slots, plus the original image that carries every
/// byte the editor does not model.
type SaveData =
    { Slots: SaveSlot list
      Original: SaveImage }

module SaveData =

    [<Literal>]
    let SlotCount = 3

    [<Literal>]
    let FirstSlotOffset = 0x200

    let slotOffset (index: int) = FirstSlotOffset + index * SaveSlot.Size

    let decode (image: SaveImage) : SaveData =
        let bytes = SaveImage.bytes image

        { Slots = List.init SlotCount (fun i -> SaveSlot.decode bytes (slotOffset i))
          Original = image }

    let tryOfBytes (bytes: byte[]) : Result<SaveData, string> =
        SaveImage.tryOfBytes bytes |> Result.map decode

    /// Whether the checksum of the loaded image was correct.
    let originalChecksumValid (save: SaveData) : bool = SaveImage.checksumValid save.Original

    let validate (save: SaveData) : Result<SaveData, ValidationError list> =
        Validate.length "Slots" SlotCount save.Slots.Length
        @ (save.Slots |> List.mapi (fun i s -> SaveSlot.validate $"Slots[{i}]" s) |> List.concat)
        |> Validate.toResult save

    let private encode (save: SaveData) : Write list =
        save.Slots
        |> List.mapi (fun i s -> SaveSlot.encode s |> List.map (Write.shift (slotOffset i)))
        |> List.concat

    /// Encodes the save onto a copy of the original image and fixes the checksum.
    let toBytes (save: SaveData) : Result<byte[], ValidationError list> =
        validate save
        |> Result.map (fun s -> SaveImage.render (encode s) s.Original)

    /// Applies a function to one slot.
    let updateSlot (index: int) (f: SaveSlot -> SaveSlot) (save: SaveData) : SaveData =
        { save with
            Slots = save.Slots |> List.mapi (fun i s -> if i = index then f s else s) }

    /// Applies a function to one Digimon of one slot.
    let updateDigimon (slot: int) (index: int) (f: Digimon -> Digimon) (save: SaveData) : SaveData =
        save
        |> updateSlot slot (fun s ->
            { s with
                Digimon = s.Digimon |> List.mapi (fun i d -> if i = index then f d else d) })
