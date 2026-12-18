/// The editor's views: pure functions from the model to a view tree.
module DW2SaveEditor.Views

open System
open Avalonia
open Avalonia.Controls
open Avalonia.Controls.Shapes
open Avalonia.Layout
open Avalonia.Media
open Avalonia.Media.Transformation
open Avalonia.FuncUI
open Avalonia.FuncUI.Builder
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open DW2SaveEditor.Core
open DW2SaveEditor.State
open DW2SaveEditor.Look
open DW2SaveEditor.Widgets

type Dispatch = Msg -> unit

let private data = GameData.vanilla.Value

let private nameOf (entries: Named<'v> list) (value: 'v) =
    GameData.tryName value entries |> Option.defaultWith (fun () -> $"0x%X{Convert.ToUInt32(box value)}")

/// Text edits go through GameText so only characters the game can show are accepted.
let private gameTextResult (text: string) (current: GameText) : Result<GameText, string> =
    GameText.tryUpdate text current |> Result.mapError describeTextError

let private vstack (spacing: float) (children: IView list) : IView =
    StackPanel.create [ StackPanel.spacing spacing; StackPanel.children children ]

let private page (children: IView list) : IView =
    scroll (
        StackPanel.create
            [ StackPanel.spacing 16.0
              StackPanel.margin (Thickness(0.0, 0.0, 0.0, 24.0))
              StackPanel.children children ]
    )

let private hint (text: string) : IView =
    TextBlock.create
        [ TextBlock.classes [ "dim" ]
          TextBlock.text text
          TextBlock.textWrapping TextWrapping.Wrap
          TextBlock.margin (Thickness(0.0, 0.0, 0.0, 8.0)) ]

// ── General ───────────────────────────────────────────────────────────────────

let private partyMember (index: int) (d: Digimon) (dispatch: Dispatch) : IView =
    Button.create
        [ Button.classes [ "slot" ]
          Button.onClick ((fun _ -> dispatch (OpenDigimon index)), SubPatchOptions.Always)
          Button.content (
              vstack
                  6.0
                  [ DockPanel.create
                        [ DockPanel.children
                              [ ContentControl.create [ DockPanel.dock Dock.Right; ContentControl.content (statusBadge d.Status) ]
                                vstack
                                    0.0
                                    [ TextBlock.create
                                          [ TextBlock.text (GameText.toString d.Name)
                                            TextBlock.fontWeight FontWeight.SemiBold
                                            TextBlock.fontSize 15.0 ]
                                      textBlock [ "dim" ] $"{nameOf data.Digimon d.Species} · Lv {d.Level}" ] ] ]
                    statBar "hp" (float d.Hp) (float d.MaxHp)
                    statBar "mp" (float d.Mp) (float d.MaxMp) ]
          ) ]

let private generalPage (slotIndex: int) (slot: SaveSlot) (dispatch: Dispatch) : IView =
    let edit f = dispatch (editSlot slotIndex f)
    let editText f = dispatch (tryEditSlot slotIndex f)

    let party =
        slot.Digimon
        |> List.indexed
        |> List.filter (fun (_, d) -> d.Status = Party1 || d.Status = Party2 || d.Status = Party3)
        |> List.sortBy (fun (_, d) -> DigiLineStatus.toByte d.Status)

    page
        [ columns
              2
              16.0
              [ card
                    "Tamer"
                    [ field "Hero name"
                      <| text SaveSlot.HeroNameCapacity (GameText.toString slot.HeroName) (fun t ->
                          editText (fun s -> gameTextResult t s.HeroName |> Result.map (fun n -> { s with HeroName = n })))
                      field "Bits"
                      <| number 0m (decimal Int32.MaxValue) (decimal slot.Bits) (fun v -> edit (fun s -> { s with Bits = int v }))
                      field "Rank" <| pickNamed data.Ranks slot.Rank (fun v -> edit (fun s -> { s with Rank = v }))
                      field "Save point"
                      <| pick
                          (data.SavePoints |> List.map (fun p -> p.Name, p.Point))
                          slot.SavePoint
                          (fun v -> edit (fun s -> { s with SavePoint = v }))
                      field "Play time"
                      <| textBlock [ "mono"; "dim" ] (slot.PlayTime |> List.map (sprintf "%02X") |> String.concat " ") ]
                card
                    "Digi-Beetle"
                    [ field "Name"
                      <| text SaveSlot.BeetleNameCapacity (GameText.toString slot.BeetleName) (fun t ->
                          editText (fun s -> gameTextResult t s.BeetleName |> Result.map (fun n -> { s with BeetleName = n })))
                      hint "Parts and equipment are on the Digi-Beetle page." ] ]
          card
              "Party"
              [ if party.IsEmpty then
                    hint "No Digimon in the party."
                else
                    grid 3 (party |> List.map (fun (i, d) -> Border.create [ Border.margin (Thickness(0.0, 0.0, 10.0, 0.0)); Border.child (partyMember i d dispatch) ] :> IView)) ] ]

// ── Digimon ───────────────────────────────────────────────────────────────────

let private statusOptions =
    [ "Party B1", Party1
      "Party B2", Party2
      "Party B3", Party3
      "Bench", Bench
      "Server", Server
      "Empty", Empty ]

let private digimonListItem (index: int) (d: Digimon) : IView =
    let body: IView =
        if d.Status = Empty then
            textBlock [ "dim" ] "Empty"
        else
            vstack
                4.0
                [ DockPanel.create
                      [ DockPanel.children
                            [ textBlock [ "mono"; "dim" ] $"Lv{d.Level}" |> fun v -> ContentControl.create [ DockPanel.dock Dock.Right; ContentControl.content v ]
                              row
                                  8.0
                                  [ statusBadge d.Status
                                    vstack
                                        0.0
                                        [ TextBlock.create
                                              [ TextBlock.text (GameText.toString d.Name)
                                                TextBlock.fontWeight FontWeight.SemiBold ]
                                          TextBlock.create
                                              [ TextBlock.classes [ "dim" ]
                                                TextBlock.fontSize 12.0
                                                TextBlock.text (nameOf data.Digimon d.Species) ] ] ] ] ]
                  statBar "hp" (float d.Hp) (float d.MaxHp) ]

    ListBoxItem.create
        [ ListBoxItem.content (
              DockPanel.create
                  [ DockPanel.children
                        [ TextBlock.create
                              [ DockPanel.dock Dock.Left
                                TextBlock.classes [ "mono"; "dim" ]
                                TextBlock.width 26.0
                                TextBlock.verticalAlignment VerticalAlignment.Center
                                TextBlock.text $"{index + 1:D2}" ]
                          body ] ]
          ) ]

let private techGrid (techs: byte list) (onChange: int -> byte -> unit) : IView =
    grid
        2
        (techs
         |> List.mapi (fun i t ->
             DockPanel.create
                 [ DockPanel.margin (Thickness(0.0, 3.0, 12.0, 3.0))
                   DockPanel.children
                       [ TextBlock.create
                             [ DockPanel.dock Dock.Left
                               TextBlock.classes [ "mono"; "dim" ]
                               TextBlock.width 28.0
                               TextBlock.verticalAlignment VerticalAlignment.Center
                               TextBlock.text $"{i + 1:D2}" ]
                         pickNamed data.Techs t (onChange i) ] ]
             :> IView))

let private digimonEditor (slotIndex: int) (index: int) (d: Digimon) (dispatch: Dispatch) : IView =
    let edit f = dispatch (editDigimon slotIndex index f)

    let u16 label value set =
        field label (u16Number 9999us value (fun v -> edit (set v)))

    let withBar (control: IView) (bar: IView) =
        vstack 2.0 [ control; Border.create [ Border.margin (Thickness(labelWidth, 0.0, 0.0, 6.0)); Border.width 140.0; Border.horizontalAlignment HorizontalAlignment.Left; Border.child bar ] :> IView ]

    page
        [ Border.create
              [ Border.classes [ "card" ]
                Border.child (
                    DockPanel.create
                        [ DockPanel.children
                              [ ContentControl.create [ DockPanel.dock Dock.Right; ContentControl.content (statusBadge d.Status) ]
                                vstack
                                    2.0
                                    [ textBlock [ "title" ] (if d.Status = Empty then $"Slot {index + 1} is empty" else GameText.toString d.Name)
                                      textBlock [ "dim" ] $"{nameOf data.Digimon d.Species} · Lv {d.Level} / {d.MaxLevel} · {d.Exp:N0} EXP" ] ] ]
                ) ]
          columns
              2
              16.0
              [ card
                    "Identity"
                    [ field "Species" <| pickNamed data.Digimon d.Species (fun v -> edit (fun d -> { d with Species = v }))
                      field "Nickname"
                      <| text Digimon.NameCapacity (GameText.toString d.Name) (fun t ->
                          dispatch (
                              tryEditDigimon slotIndex index (fun d ->
                                  gameTextResult t d.Name |> Result.map (fun n -> { d with Name = n }))
                          ))
                      field "Digi-Line" <| pick statusOptions d.Status (fun v -> edit (fun d -> { d with Status = v })) ]
                card
                    "Growth"
                    [ field "Level" <| number 1m 99m (decimal d.Level) (fun v -> edit (fun d -> { d with Level = byte v }))
                      field "Max level"
                      <| number 1m 99m (decimal d.MaxLevel) (fun v -> edit (fun d -> { d with MaxLevel = byte v }))
                      field "DP" <| byteNumber d.Dp (fun v -> edit (fun d -> { d with Dp = v }))
                      field "EXP" <| number 0m 9999999m (decimal d.Exp) (fun v -> edit (fun d -> { d with Exp = uint32 v })) ] ]
          card
              "Stats"
              [ columns
                    2
                    16.0
                    [ vstack
                          0.0
                          [ withBar (u16 "HP" d.Hp (fun v d -> { d with Hp = v })) (statBar "hp" (float d.Hp) (float d.MaxHp))
                            u16 "Max HP" d.MaxHp (fun v d -> { d with MaxHp = v })
                            withBar (u16 "MP" d.Mp (fun v d -> { d with Mp = v })) (statBar "mp" (float d.Mp) (float d.MaxMp))
                            u16 "Max MP" d.MaxMp (fun v d -> { d with MaxMp = v }) ]
                      vstack
                          0.0
                          [ u16 "Attack" d.Attack (fun v d -> { d with Attack = v })
                            u16 "Defense" d.Defense (fun v d -> { d with Defense = v })
                            u16 "Speed" d.Speed (fun v d -> { d with Speed = v }) ] ] ]
          card "Techs" [ techGrid d.Techs (fun i v -> edit (fun d -> { d with Techs = List.updateAt i v d.Techs })) ]
          card
              "Inherited techs"
              [ Expander.create
                    [ Expander.header $"{d.InheritedTechs |> List.filter ((<>) 0uy) |> List.length} of {Digimon.InheritedTechCount} learned"
                      Expander.horizontalAlignment HorizontalAlignment.Stretch
                      Expander.content (
                          techGrid d.InheritedTechs (fun i v ->
                              edit (fun d ->
                                  { d with
                                      InheritedTechs = List.updateAt i v d.InheritedTechs }))
                      ) ] ] ]
    // A new key per Digimon recreates the editor, so no control ever carries over from another Digimon.
    |> keyed $"digimon-{slotIndex}-{index}"

let private digimonPage (slotIndex: int) (selectedIndex: int) (slot: SaveSlot) (dispatch: Dispatch) : IView =
    Grid.create
        [ Grid.columnDefinitions "300, 16, *"
          Grid.children
              [ Border.create
                    [ Grid.column 0
                      Border.classes [ "card" ]
                      Border.padding (Thickness 8.0)
                      Border.margin (Thickness(0.0, 0.0, 0.0, 24.0))
                      Border.child (
                          ListBox.create
                              [ ListBox.classes [ "digimonList" ]
                                ListBox.viewItems (slot.Digimon |> List.mapi digimonListItem)
                                ListBox.selectedIndex selectedIndex
                                ListBox.onSelectedIndexChanged (
                                    (fun i ->
                                        if i >= 0 && i <> selectedIndex then
                                            dispatch (SelectDigimon i)),
                                    SubPatchOptions.Always
                                ) ]
                      ) ]
                ContentControl.create
                    [ Grid.column 2
                      ContentControl.content (digimonEditor slotIndex selectedIndex slot.Digimon[selectedIndex] dispatch) ] ] ]

// ── Items ─────────────────────────────────────────────────────────────────────

let private itemsPage (slotIndex: int) (slot: SaveSlot) (dispatch: Dispatch) : IView =
    let edit f = dispatch (editSlot slotIndex f)
    let owned = slot.ImportantItems |> List.filter ((<>) 0us) |> List.length

    page
        [ card
              $"Important items · {owned} / {slot.ImportantItems.Length}"
              [ hint "Story items. Click to give or take one."
                WrapPanel.create
                    [ WrapPanel.children (
                          List.zip data.ImportantItems slot.ImportantItems
                          |> List.mapi (fun i (name, value) ->
                              chip (value <> 0us) name (fun isOwned ->
                                  edit (fun s ->
                                      { s with
                                          ImportantItems = List.updateAt i (if isOwned then 1us else 0us) s.ImportantItems })))
                      ) ] ]
          card
              "Inventory"
              [ grid
                    2
                    (slot.Inventory
                     |> List.mapi (fun i item ->
                         DockPanel.create
                             [ DockPanel.margin (Thickness(0.0, 3.0, 16.0, 3.0))
                               DockPanel.children
                                   [ TextBlock.create
                                         [ DockPanel.dock Dock.Left
                                           TextBlock.classes [ "mono"; "dim" ]
                                           TextBlock.width 28.0
                                           TextBlock.verticalAlignment VerticalAlignment.Center
                                           TextBlock.text $"{i + 1:D2}" ]
                                     pickNamed data.Items item (fun v ->
                                         edit (fun s -> { s with Inventory = List.updateAt i v s.Inventory })) ] ]
                         :> IView)) ] ]

let private serverPage (model: Model) (slotIndex: int) (slot: SaveSlot) (dispatch: Dispatch) : IView =
    let edit f = dispatch (editSlot slotIndex f)
    let filter = model.ServerFilter.Trim()

    // Entry i counts the item with id i + 1.
    let visible =
        slot.ServerItems
        |> List.indexed
        |> List.map (fun (i, count) -> i, nameOf data.Items (uint16 (i + 1)), count)
        |> List.filter (fun (_, name, count) ->
            (filter = "" || name.Contains(filter, StringComparison.OrdinalIgnoreCase))
            && (not model.OwnedOnly || count > 0us))

    let rowView (i, name: string, count) : IView =
        DockPanel.create
            [ DockPanel.margin (Thickness(0.0, 3.0, 16.0, 3.0))
              DockPanel.children
                  [ ContentControl.create
                        [ DockPanel.dock Dock.Right
                          ContentControl.content (
                              u16Number 99us count (fun v -> edit (fun s -> { s with ServerItems = List.updateAt i v s.ServerItems }))
                          ) ]
                    TextBlock.create
                        [ TextBlock.text name
                          TextBlock.verticalAlignment VerticalAlignment.Center
                          TextBlock.textTrimming TextTrimming.CharacterEllipsis ] ] ]
        // Rows move when filtering; the key keeps each control tied to its own item.
        |> View.withKey $"server-{i}"
        :> IView

    page
        [ card
              "Server storage"
              [ DockPanel.create
                    [ DockPanel.margin (Thickness(0.0, 0.0, 0.0, 12.0))
                      DockPanel.children
                          [ textBlock [ "dim" ] $"{visible.Length} of {slot.ServerItems.Length} shown"
                            |> fun v -> ContentControl.create [ DockPanel.dock Dock.Right; ContentControl.content v ]
                            row
                                14.0
                                [ TextBox.create
                                      [ TextBox.placeHolderText "Search items…"
                                        TextBox.width 260.0
                                        TextBox.text model.ServerFilter
                                        TextBox.onTextChanged (
                                            (fun t ->
                                                if t <> model.ServerFilter then
                                                    dispatch (SetServerFilter t)),
                                            SubPatchOptions.Always
                                        ) ]
                                  check model.OwnedOnly "Owned only" (SetOwnedOnly >> dispatch) ] ] ]
                if visible.IsEmpty then
                    hint "No items match."
                else
                    grid 3 (visible |> List.map rowView) ] ]

// ── Digi-Beetle ───────────────────────────────────────────────────────────────

let private kindLabel =
    function
    | Body -> "Body"
    | Engine -> "Engine"
    | BeetlePartKind.Memory -> "Memory"
    | Battery -> "Battery"
    | ToolBox -> "Tool box"
    | Leg -> "Legs"
    | Arm -> "Arm"
    | Hand -> "Hand"
    | Cannon -> "Cannon"
    | Device -> "Device"

let private beetlePage (slotIndex: int) (slot: SaveSlot) (dispatch: Dispatch) : IView =
    let setPart i part =
        dispatch (editSlot slotIndex (fun s -> { s with BeetleParts = List.updateAt i part s.BeetleParts }))

    let kinds = SaveSlot.beetlePartKinds

    // "Cannon 2" for the second cannon slot; single slots keep their plain name.
    let title i kind =
        let sameKind = kinds |> List.filter ((=) kind) |> List.length
        let nth = kinds |> List.take i |> List.filter ((=) kind) |> List.length

        if sameKind = 1 then kindLabel kind else $"{kindLabel kind} {nth + 1}"

    let partCard i (kind, part: BeetlePart) : IView =
        Border.create
            [ Border.classes [ "card" ]
              Border.margin (Thickness(0.0, 0.0, 12.0, 12.0))
              Border.padding (Thickness(14.0, 12.0))
              Border.child (
                  vstack
                      6.0
                      [ textBlock [ "cardTitle" ] ((title i kind).ToUpperInvariant())
                        pickNamed data.BeetleParts[kind] part.Part (fun v -> setPart i { part with Part = v })
                        row 8.0 [ textBlock [ "label" ] "Flag"; byteNumber part.Flag (fun v -> setPart i { part with Flag = v }) ] ]
              ) ]

    page
        [ hint $"Digi-Beetle \"{GameText.toString slot.BeetleName}\" · {kinds.Length} part slots. Flag values are raw; their meaning is not known yet."
          grid 3 (List.zip kinds slot.BeetleParts |> List.mapi partCard) ]

// ── Story ─────────────────────────────────────────────────────────────────────

let private storyPage (slotIndex: int) (mission: int) (slot: SaveSlot) (dispatch: Dispatch) : IView =
    let setFlag address value =
        dispatch (
            tryEditSlot slotIndex (fun s -> SaveSlot.trySetFlag address value s |> orError $"0x%04X{address} is not a flag.")
        )

    let flagCell address : IView =
        match SaveSlot.tryFlag address slot with
        | Some value ->
            DockPanel.create
                [ DockPanel.margin (Thickness(0.0, 3.0, 16.0, 3.0))
                  DockPanel.children
                      [ ContentControl.create [ DockPanel.dock Dock.Right; ContentControl.content (hexByte value (setFlag address)) ]
                        textBlock [ "mono"; "dim" ] $"0x%04X{address}" ] ]
        | None -> textBlock [ "dim" ] "—"

    page
        [ columns
              2
              16.0
              [ card
                    "Story preset"
                    [ hint "Sets the story flags to the start of a mission. Keep a backup of your card."
                      row
                          8.0
                          [ pick (data.Missions |> List.mapi (fun i m -> m.Name, i)) mission (SelectMission >> dispatch)
                            Button.create
                                [ Button.classes [ "accent" ]
                                  Button.content "Apply"
                                  Button.onClick (fun _ -> dispatch ApplyMission) ] ] ]
                card
                    "Progress"
                    [ field "Game story"
                      <| hexByte (SaveSlot.storyProgress slot) (setFlag SaveSlot.StoryProgressOffset)
                      hint "The story byte at 0x1050. The other flags are below." ] ]
          card "Flags (hex)" [ grid 4 (data.FlagAddresses |> List.filter ((<>) SaveSlot.StoryProgressOffset) |> List.map flagCell) ] ]

// ── Shell ─────────────────────────────────────────────────────────────────────

let private sections =
    [ General, "General", Icon.tamer
      DigimonTab, "Digimon", Icon.digimon
      Items, "Items", Icon.items
      ServerItems, "Server", Icon.server
      Beetle, "Digi-Beetle", Icon.beetle
      Story, "Story", Icon.story ]

let private sectionName tab =
    sections |> List.pick (fun (t, name, _) -> if t = tab then Some name else None)

let private navItemHeight = 40.0
let private navSpacing = 4.0

/// Section buttons with a highlight that slides to the selected one.
let private nav (model: Model) (dispatch: Dispatch) : IView =
    let index = sections |> List.findIndex (fun (t, _, _) -> t = model.Tab)

    Panel.create
        [ Panel.children
              [ Border.create
                    [ Border.classes [ "navIndicator" ]
                      Border.height navItemHeight
                      Border.verticalAlignment VerticalAlignment.Top
                      Border.renderTransform (TransformOperations.Parse $"translateY({float index * (navItemHeight + navSpacing)}px)")
                      Border.child (
                          Border.create
                              [ Border.classes [ "navBar" ]
                                Border.width 3.0
                                Border.height 18.0
                                Border.horizontalAlignment HorizontalAlignment.Left ]
                      ) ]
                StackPanel.create
                    [ StackPanel.spacing navSpacing
                      StackPanel.children (
                          sections
                          |> List.map (fun (tab, label, iconPath) ->
                              Button.create
                                  [ Button.classes (if tab = model.Tab then [ "nav"; "selected" ] else [ "nav" ])
                                    Button.onClick ((fun _ -> dispatch (SelectTab tab)), SubPatchOptions.Always)
                                    Button.content (row 12.0 [ icon 17.0 iconPath; textBlock [] label ]) ]
                              :> IView)
                      ) ] ] ]

let private slotButton (model: Model) (dispatch: Dispatch) (index: int) (slot: SaveSlot) : IView =
    let empty = SaveSlot.isEmpty slot

    let detail =
        if empty then
            "No save data"
        else
            let party = slot.Digimon |> List.filter (fun d -> d.Status = Party1 || d.Status = Party2 || d.Status = Party3)
            $"{slot.Bits:N0} bits · {party.Length} in party"

    Button.create
        [ Button.classes (if index = model.Slot then [ "slot"; "selected" ] else [ "slot" ])
          Button.margin (Thickness(0.0, 0.0, 0.0, 6.0))
          Button.onClick ((fun _ -> dispatch (SelectSlot index)), SubPatchOptions.Always)
          Button.content (
              row
                  12.0
                  [ TextBlock.create
                        [ TextBlock.classes [ "mono" ]
                          TextBlock.fontSize 20.0
                          TextBlock.foreground (if index = model.Slot then "#3DDBB4" else "#83A8A0")
                          TextBlock.verticalAlignment VerticalAlignment.Center
                          TextBlock.text (string (index + 1)) ]
                    vstack
                        0.0
                        [ TextBlock.create
                              [ TextBlock.text (if empty then "Empty" else GameText.toString slot.HeroName)
                                TextBlock.classes (if empty then [ "dim" ] else [])
                                TextBlock.fontWeight FontWeight.SemiBold ]
                          TextBlock.create [ TextBlock.classes [ "dim" ]; TextBlock.fontSize 12.0; TextBlock.text detail ] ] ]
          ) ]

let private sideLabel (text: string) : IView =
    TextBlock.create
        [ TextBlock.classes [ "dim"; "sideLabel" ]
          TextBlock.margin (Thickness(4.0, 18.0, 0.0, 8.0))
          TextBlock.text text ]

let private brand: IView =
    row
        10.0
        [ Border.create
              [ Border.width 34.0
                Border.height 34.0
                Border.cornerRadius 9.0
                Border.background "#223DDBB4"
                Border.child (
                    PathIcon.create
                        [ PathIcon.data Icon.digimon
                          PathIcon.width 18.0
                          PathIcon.height 18.0
                          PathIcon.foreground "#3DDBB4" ]
                ) ]
          vstack
              0.0
              [ textBlock [ "brand" ] "DW2 Save Editor"
                TextBlock.create [ TextBlock.classes [ "dim" ]; TextBlock.fontSize 11.0; TextBlock.text "Digimon World 2 · USA" ] ] ]

let private sidebar (model: Model) (doc: Document) (dispatch: Dispatch) : IView =
    Border.create
        [ Border.background "#E6091619"
          Border.borderBrush "#1C3A40"
          Border.borderThickness (Thickness(0.0, 0.0, 1.0, 0.0))
          Border.padding (Thickness(14.0, 18.0))
          Border.child (
              ScrollViewer.create
                  [ ScrollViewer.content (
                        vstack
                            0.0
                            [ brand
                              if doc.Saves.Length > 1 then
                                  sideLabel "SAVE FILE"
                                  pick (doc.Saves |> List.mapi (fun i s -> s.Label, i)) doc.SaveIndex (SelectSave >> dispatch)
                              sideLabel "SLOT"
                              yield! doc.Edited.Slots |> List.mapi (slotButton model dispatch)
                              sideLabel "SECTIONS"
                              nav model dispatch ]
                    ) ]
          ) ]

let private header (model: Model) (doc: Document) (dispatch: Dispatch) : IView =
    let dirty = isDirty doc
    let checksumOk = SaveData.originalChecksumValid (selected doc).Save

    let status: IView =
        if dirty then
            row
                8.0
                [ Ellipse.create [ Ellipse.classes [ "pulse" ]; Ellipse.width 9.0; Ellipse.height 9.0 ]
                  TextBlock.create [ TextBlock.foreground "#F5B54A"; TextBlock.text "Unsaved changes" ] ]
        elif checksumOk then
            row 6.0 [ PathIcon.create [ PathIcon.data Icon.check; PathIcon.width 14.0; PathIcon.height 14.0; PathIcon.foreground "#3DDBB4" ]; textBlock [ "dim" ] "Checksum OK" ]
        else
            row 6.0 [ PathIcon.create [ PathIcon.data Icon.warning; PathIcon.width 14.0; PathIcon.height 14.0; PathIcon.foreground "#F5B54A" ]; textBlock [ "dim" ] "Checksum was wrong; saving fixes it" ]

    DockPanel.create
        [ DockPanel.margin (Thickness(24.0, 18.0, 24.0, 16.0))
          DockPanel.children
              [ row
                    8.0
                    [ status |> fun v -> Border.create [ Border.margin (Thickness(0.0, 0.0, 12.0, 0.0)); Border.verticalAlignment VerticalAlignment.Center; Border.child v ]
                      iconButton [ "ghost" ] Icon.folder "Open" (not model.Busy) (fun () -> dispatch OpenFile)
                      iconButton [ "ghost" ] Icon.undo "Revert" (dirty && not model.Busy) (fun () -> dispatch Revert)
                      iconButton [] Icon.save "Save as…" (not model.Busy) (fun () -> dispatch SaveAs)
                      iconButton [ "accent" ] Icon.save "Save" (dirty && not model.Busy) (fun () -> dispatch Save) ]
                |> fun v -> ContentControl.create [ DockPanel.dock Dock.Right; ContentControl.content v ]
                vstack
                    2.0
                    [ textBlock [ "title" ] (sectionName model.Tab)
                      TextBlock.create
                          [ TextBlock.classes [ "dim" ]
                            TextBlock.textTrimming TextTrimming.CharacterEllipsis
                            TextBlock.text $"{IO.Path.GetFileName doc.Path} · Slot {model.Slot + 1}" ] ] ] ]

let private sectionContent (model: Model) (doc: Document) (dispatch: Dispatch) : IView =
    let slot = doc.Edited.Slots[model.Slot]

    match model.Tab with
    | General -> generalPage model.Slot slot dispatch
    | DigimonTab -> digimonPage model.Slot model.DigimonIndex slot dispatch
    | Items -> itemsPage model.Slot slot dispatch
    | ServerItems -> serverPage model model.Slot slot dispatch
    | Beetle -> beetlePage model.Slot slot dispatch
    | Story -> storyPage model.Slot model.Mission slot dispatch
    // A new section or slot recreates the page: no control is reused across targets,
    // and the cards play their entrance animation.
    |> keyed $"{doc.Path}-{doc.SaveIndex}-{model.Slot}-{model.Tab}"

let private welcome (model: Model) (dispatch: Dispatch) : IView =
    Border.create
        [ Border.classes [ "card" ]
          Border.width 480.0
          Border.horizontalAlignment HorizontalAlignment.Center
          Border.verticalAlignment VerticalAlignment.Center
          Border.padding (Thickness(32.0, 30.0))
          Border.child (
              vstack
                  14.0
                  [ brand
                    TextBlock.create [ TextBlock.classes [ "title" ]; TextBlock.margin (Thickness(0.0, 10.0, 0.0, 0.0)); TextBlock.text "Open a memory card" ]
                    TextBlock.create
                        [ TextBlock.classes [ "dim" ]
                          TextBlock.textWrapping TextWrapping.Wrap
                          TextBlock.text
                              "Drop a memory card from DuckStation, ePSXe or another emulator here (.mcd, .mcr, .srm), or a raw 16 KB save image. Every save first keeps a timestamped .bak copy of the file it replaces." ]
                    iconButton [ "accent" ] Icon.folder "Browse…" (not model.Busy) (fun () -> dispatch OpenFile) ]
          ) ]

let private toast (model: Model) (dispatch: Dispatch) : IView option =
    model.Notice
    |> Option.map (fun notice ->
        let kind, iconPath, color, message =
            match notice with
            | Info t -> "info", Icon.check, "#3DDBB4", t
            | Problem t -> "problem", Icon.warning, "#EF6F77", t

        Border.create
            [ Border.classes [ "toast"; kind ]
              Border.maxWidth 520.0
              Border.horizontalAlignment HorizontalAlignment.Right
              Border.verticalAlignment VerticalAlignment.Bottom
              Border.margin (Thickness 22.0)
              Border.child (
                  DockPanel.create
                      [ DockPanel.children
                            [ Button.create
                                  [ DockPanel.dock Dock.Right
                                    Button.classes [ "ghost" ]
                                    Button.padding (Thickness 6.0)
                                    Button.margin (Thickness(10.0, 0.0, 0.0, 0.0))
                                    Button.onClick (fun _ -> dispatch DismissNotice)
                                    Button.content (icon 12.0 Icon.close) ]
                              PathIcon.create
                                  [ DockPanel.dock Dock.Left
                                    PathIcon.data iconPath
                                    PathIcon.width 16.0
                                    PathIcon.height 16.0
                                    PathIcon.margin (Thickness(0.0, 0.0, 10.0, 0.0))
                                    PathIcon.foreground color ]
                              TextBlock.create
                                  [ TextBlock.text message
                                    TextBlock.textWrapping TextWrapping.Wrap
                                    TextBlock.verticalAlignment VerticalAlignment.Center ] ] ]
              ) ]
        // A new notice gets a new control, so it slides in again.
        |> keyed $"notice-{model.NoticeId}")

let private dropOverlay: IView =
    Border.create
        [ Border.classes [ "dropZone" ]
          Border.margin (Thickness 14.0)
          Border.isHitTestVisible false
          Border.child (
              vstack
                  10.0
                  [ PathIcon.create
                        [ PathIcon.data Icon.folder
                          PathIcon.width 44.0
                          PathIcon.height 44.0
                          PathIcon.foreground "#3DDBB4"
                          PathIcon.horizontalAlignment HorizontalAlignment.Center ]
                    TextBlock.create [ TextBlock.classes [ "title" ]; TextBlock.text "Drop to open" ] ]
              |> fun v -> ContentControl.create [ ContentControl.horizontalAlignment HorizontalAlignment.Center; ContentControl.verticalAlignment VerticalAlignment.Center; ContentControl.content v ]
          ) ]

let view (model: Model) (dispatch: Dispatch) : IView =
    let main: IView =
        match model.Document with
        | None -> welcome model dispatch
        | Some doc ->
            Grid.create
                [ Grid.columnDefinitions "250, *"
                  Grid.children
                      [ ContentControl.create [ Grid.column 0; ContentControl.content (sidebar model doc dispatch) ]
                        DockPanel.create
                            [ Grid.column 1
                              DockPanel.children
                                  [ ContentControl.create [ DockPanel.dock Dock.Top; ContentControl.content (header model doc dispatch) ]
                                    ContentControl.create
                                        [ ContentControl.margin (Thickness(24.0, 0.0, 10.0, 0.0))
                                          ContentControl.content (sectionContent model doc dispatch) ] ] ] ] ]

    Panel.create
        [ Panel.children
              [ ViewBuilder.Create<GridBackdrop>([])
                main
                if model.DropHover then dropOverlay
                match toast model dispatch with
                | Some t -> t
                | None -> () ] ]
