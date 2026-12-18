namespace DW2SaveEditor.Core

open System
open System.Xml.Linq

/// A display name for a raw value stored in the save.
type Named<'v> = { Name: string; Value: 'v }

type SavePointInfo = { Name: string; Point: SavePoint }

/// A story preset: flag values (slot-relative address, value) that put a slot at a mission.
type Mission =
    { Name: string
      Flags: (int * byte) list }

/// Names for the ids found in a save, taken from DW2-TT's Resources/&lt;mode&gt;/config.xml and data.xml.
type GameData =
    { Digimon: Named<byte> list
      Techs: Named<byte> list
      Items: Named<uint16> list
      /// Names for the 28 important item flags, in save order.
      ImportantItems: string list
      Ranks: Named<byte> list
      SavePoints: SavePointInfo list
      BeetleParts: Map<BeetlePartKind, Named<uint16> list>
      /// Slot-relative addresses of the flag bytes worth showing.
      FlagAddresses: int list
      FlagNames: Map<int, string>
      Missions: Mission list }

module GameData =

    let private hex (s: string) = Convert.ToUInt32(s.Trim(), 16)

    let private attr (name: string) (e: XElement) =
        match e.Attribute(XName.Get name) with
        | null -> failwith $"<{e.Name}> has no '{name}' attribute."
        | a -> a.Value

    let private child (name: string) (e: XElement) = e.Element(XName.Get name).Value

    /// Elements reached by a slash-separated path below the root, e.g. "ranks/rank".
    let private select (path: string) (doc: XDocument) : XElement list =
        path.Split '/'
        |> Array.fold (fun (els: XElement seq) name -> els |> Seq.collect _.Elements(XName.Get name)) [ doc.Root ]
        |> List.ofSeq

    let private named (nameAttr: string) (valueAttr: string) (convert: uint32 -> 'v) path doc : Named<'v> list =
        select path doc
        |> List.map (fun e ->
            { Name = attr nameAttr e
              Value = convert (hex (attr valueAttr e)) })

    let private beetlePartPaths =
        [ Body, "bodies/body"
          Engine, "engines/engine"
          BeetlePartKind.Memory, "memories/memory"
          Battery, "batteries/battery"
          ToolBox, "tool-boxes/tool-box"
          Leg, "legs/leg"
          Arm, "arms/arm"
          Hand, "hands/hand"
          Cannon, "cannons/cannon"
          Device, "devices/device" ]

    /// Builds game data from DW2-TT's config.xml and data.xml.
    let parse (config: XDocument) (data: XDocument) : GameData =
        { Digimon = named "name" "id" byte "digimons/digimon" data
          Techs = named "name" "id" byte "techs/tech" data
          Items = named "name" "value" uint16 "items/item" config
          ImportantItems = select "important-items/important-item" config |> List.map (attr "name")
          Ranks = named "title" "value" byte "ranks/rank" config
          SavePoints =
            select "last-save-points/point" config
            |> List.map (fun e ->
                { Name = attr "name" e
                  Point =
                    { Area = byte (hex (attr "area" e))
                      Location = byte (hex (attr "location" e)) } })
          BeetleParts =
            beetlePartPaths
            |> List.map (fun (kind, path) -> kind, named "name" "value" uint16 $"digi-beetle-parts/{path}" config)
            |> Map.ofList
          FlagAddresses =
            select "game-flags/flags/flag" config
            |> List.collect (fun e -> [ int (hex (child "from" e)) .. int (hex (child "to" e)) ])
          FlagNames =
            select "game-flags/names/flag" config
            |> List.map (fun e -> int (hex (attr "address" e)), attr "name" e)
            |> Map.ofList
          Missions =
            select "missions/mission" config
            |> List.map (fun m ->
                { Name = child "name" m
                  Flags =
                    m.Element(XName.Get "flags").Elements(XName.Get "flag")
                    |> Seq.map (fun f -> int (hex (attr "address" f)), byte (hex (attr "value" f)))
                    |> List.ofSeq }) }

    let private loadResource (name: string) : XDocument =
        let assembly = typeof<Named<int>>.Assembly

        use stream =
            match assembly.GetManifestResourceStream name with
            | null -> failwith $"Embedded resource '{name}' is missing."
            | s -> s

        XDocument.Load stream

    /// The unmodified game's data (DW2-TT's "Vanilla" mode).
    let vanilla: Lazy<GameData> =
        lazy (parse (loadResource "Vanilla/config.xml") (loadResource "Vanilla/data.xml"))

    /// The display name for a value, if the data knows it.
    let tryName (value: 'v) (entries: Named<'v> list) : string option =
        entries |> List.tryFind (fun e -> e.Value = value) |> Option.map _.Name
