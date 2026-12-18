/// Model, messages and the pure update function of the editor (Elmish MVU).
/// Side effects only happen through <see cref="Effects"/>, wrapped in commands.
module DW2SaveEditor.State

open System.IO
open System.Threading.Tasks
open Elmish
open DW2SaveEditor.Core

/// The outside world, injected so that <see cref="update"/> stays pure.
type Effects =
    { PickOpenPath: unit -> Task<string option>
      /// Takes the suggested file name.
      PickSavePath: string -> Task<string option>
      ReadFile: string -> Task<byte[]>
      /// Writes the file, keeping a one-time backup of what was there before.
      WriteFile: string -> byte[] -> Task<unit> }

type Tab =
    | General
    | DigimonTab
    | Items
    | ServerItems
    | Beetle
    | Story

/// An open file. <c>Saves</c> are as loaded; <c>Edited</c> is the selected save with the user's edits.
type Document =
    { Path: string
      Saves: LoadedSave list
      SaveIndex: int
      Edited: SaveData }

type Notice =
    | Info of string
    | Problem of string

type Model =
    { Document: Document option
      Tab: Tab
      Slot: int
      DigimonIndex: int
      Mission: int
      Notice: Notice option
      /// Increases with every new notice, so a delayed auto-dismiss only clears its own notice.
      NoticeId: int
      Busy: bool
      /// Server items search text.
      ServerFilter: string
      /// Show only server items with a count above zero.
      OwnedOnly: bool
      /// A file is being dragged over the window.
      DropHover: bool }

type Msg =
    | OpenFile
    | OpenPathChosen of string option
    | FileLoaded of path: string * notice: string * Result<LoadedSave list, LoadError>
    | SelectSave of int
    | SelectSlot of int
    | SelectTab of Tab
    | SelectDigimon of int
    /// Jumps to the Digimon section with one Digimon selected.
    | OpenDigimon of int
    | SelectMission of int
    | ApplyMission
    /// Any edit of the save; an <c>Error</c> is shown to the user and changes nothing.
    | Edit of (SaveData -> Result<SaveData, string>)
    | Revert
    | Save
    | SaveAs
    | SavePathChosen of string option
    | Failed of string
    | DismissNotice
    | AutoDismiss of noticeId: int
    | SetServerFilter of string
    | SetOwnedOnly of bool
    | DropHover of bool

// ── Helpers for building edits ────────────────────────────────────────────────

let editSlot (slot: int) (f: SaveSlot -> SaveSlot) : Msg = Edit(SaveData.updateSlot slot f >> Ok)

let tryEditSlot (slot: int) (f: SaveSlot -> Result<SaveSlot, string>) : Msg =
    Edit(fun save -> f save.Slots[slot] |> Result.map (fun s -> SaveData.updateSlot slot (fun _ -> s) save))

let editDigimon (slot: int) (index: int) (f: Digimon -> Digimon) : Msg =
    Edit(SaveData.updateDigimon slot index f >> Ok)

let tryEditDigimon (slot: int) (index: int) (f: Digimon -> Result<Digimon, string>) : Msg =
    Edit(fun save ->
        f save.Slots[slot].Digimon[index]
        |> Result.map (fun d -> SaveData.updateDigimon slot index (fun _ -> d) save))

/// <c>Some</c> to <c>Ok</c>, <c>None</c> to the given error.
let orError (error: 'e) (value: 'a option) : Result<'a, 'e> =
    match value with
    | Some v -> Ok v
    | None -> Error error

let describeTextError =
    function
    | UnsupportedCharacter c -> $"The game cannot show the character '{c}'."
    | TooLong(capacity, actual) -> $"Too long: {actual} characters, the game allows {capacity}."

let describeLoadError =
    function
    | UnsupportedSize n ->
        $"Unsupported file size ({n} bytes). Open a raw memory card (128 KB) or a raw save image (16 KB)."
    | NoDigimonWorld2Save -> "This memory card has no Digimon World 2 (USA, SLUS-01193) save."
    | InvalidMemoryCard msg -> $"Not a valid memory card: {msg}"
    | InvalidSave msg -> $"The save could not be read: {msg}"

let describeSaveError =
    function
    | InvalidFields errors ->
        errors
        |> List.map (fun e -> $"{e.Field}: expected {e.Expected}, got {e.Actual}")
        |> String.concat "; "
        |> sprintf "Some fields are invalid: %s"
    | WriteFailed msg -> $"Could not write the memory card: {msg}"

// ── Queries ───────────────────────────────────────────────────────────────────

let selected (doc: Document) : LoadedSave = doc.Saves[doc.SaveIndex]

let isDirty (doc: Document) : bool = doc.Edited <> (selected doc).Save

let slotLabel (index: int) (slot: SaveSlot) : string =
    if SaveSlot.isEmpty slot then
        $"Slot {index + 1} (empty)"
    else
        $"Slot {index + 1}: {GameText.toString slot.HeroName}"

// ── init / update ─────────────────────────────────────────────────────────────

let init (path: string option) : Model * Cmd<Msg> =
    { Document = None
      Tab = General
      Slot = 0
      DigimonIndex = 0
      Mission = 0
      Notice = None
      NoticeId = 0
      Busy = false
      ServerFilter = ""
      OwnedOnly = false
      DropHover = false },
    (match path with
     | Some p -> Cmd.ofMsg (OpenPathChosen(Some p))
     | None -> Cmd.none)

let private readFile (fx: Effects) (path: string) (notice: string) : Cmd<Msg> =
    Cmd.OfTask.either fx.ReadFile path (fun bytes -> FileLoaded(path, notice, SaveContainer.load bytes)) (fun ex ->
        Failed ex.Message)

let private writeTo (fx: Effects) (path: string) (doc: Document) (model: Model) : Model * Cmd<Msg> =
    match SaveContainer.toBytes { selected doc with Save = doc.Edited } with
    | Error e -> { model with Notice = Some(Problem(describeSaveError e)) }, Cmd.none
    | Ok bytes ->
        // Reload what was written, so the document reflects exactly what is on disk.
        let afterWrite () =
            FileLoaded(path, $"Saved to {Path.GetFileName path}.", SaveContainer.load bytes)

        { model with Busy = true }, Cmd.OfTask.either (fx.WriteFile path) bytes afterWrite (fun ex -> Failed ex.Message)

let private withDocument (model: Model) (f: Document -> Model * Cmd<Msg>) : Model * Cmd<Msg> =
    match model.Document with
    | Some doc -> f doc
    | None -> model, Cmd.none

let private clearProblem (notice: Notice option) =
    match notice with
    | Some(Problem _) -> None
    | other -> other

let rec private step (fx: Effects) (msg: Msg) (model: Model) : Model * Cmd<Msg> =
    match msg with
    | OpenFile -> model, Cmd.OfTask.either fx.PickOpenPath () OpenPathChosen (fun ex -> Failed ex.Message)

    | OpenPathChosen None -> model, Cmd.none

    | OpenPathChosen(Some path) ->
        { model with Busy = true; DropHover = false }, readFile fx path $"Opened {Path.GetFileName path}."

    | FileLoaded(path, _, Error e) ->
        { model with
            Busy = false
            Notice = Some(Problem(describeLoadError e)) },
        Cmd.none

    | FileLoaded(path, notice, Ok saves) ->
        // Reloading the same file (after saving) keeps the user's place.
        let samePath = model.Document |> Option.exists (fun d -> d.Path = path)

        let saveIndex =
            match model.Document with
            | Some d when samePath -> min d.SaveIndex (saves.Length - 1)
            | _ -> 0

        let checksumNote =
            if SaveData.originalChecksumValid saves[saveIndex].Save then
                ""
            else
                " Warning: the save's checksum was wrong; saving will fix it."

        { model with
            Document =
                Some
                    { Path = path
                      Saves = saves
                      SaveIndex = saveIndex
                      Edited = saves[saveIndex].Save }
            Slot = (if samePath then model.Slot else 0)
            DigimonIndex = (if samePath then model.DigimonIndex else 0)
            Busy = false
            Notice = Some(Info(notice + checksumNote)) },
        Cmd.none

    | SelectSave index ->
        withDocument model (fun doc ->
            if index = doc.SaveIndex || index < 0 || index >= doc.Saves.Length then
                model, Cmd.none
            elif isDirty doc then
                { model with Notice = Some(Problem "Save or revert your changes before switching saves.") },
                Cmd.none
            else
                { model with
                    Document =
                        Some
                            { doc with
                                SaveIndex = index
                                Edited = doc.Saves[index].Save }
                    Slot = 0
                    DigimonIndex = 0 },
                Cmd.none)

    | SelectSlot slot when slot >= 0 && slot < SaveData.SlotCount -> { model with Slot = slot }, Cmd.none
    | SelectSlot _ -> model, Cmd.none

    | SelectTab tab -> { model with Tab = tab }, Cmd.none

    | SelectDigimon index when index >= 0 && index < SaveSlot.DigimonCount ->
        { model with DigimonIndex = index }, Cmd.none
    | SelectDigimon _ -> model, Cmd.none

    | OpenDigimon index ->
        { model with Tab = DigimonTab }, Cmd.ofMsg (SelectDigimon index)

    | SelectMission index -> { model with Mission = index }, Cmd.none

    | ApplyMission ->
        match List.tryItem model.Mission GameData.vanilla.Value.Missions with
        | None -> model, Cmd.none
        | Some mission ->
            let apply =
                tryEditSlot model.Slot (fun s ->
                    SaveSlot.trySetFlags mission.Flags s
                    |> orError $"The preset '{mission.Name}' has flags outside the flag range.")

            step fx apply { model with Notice = Some(Info $"Applied preset: {mission.Name}.") }

    | Edit f ->
        withDocument model (fun doc ->
            match f doc.Edited with
            | Ok edited ->
                { model with
                    Document = Some { doc with Edited = edited }
                    Notice = clearProblem model.Notice },
                Cmd.none
            | Error message -> { model with Notice = Some(Problem message) }, Cmd.none)

    | Revert ->
        withDocument model (fun doc ->
            { model with
                Document = Some { doc with Edited = (selected doc).Save }
                Notice = Some(Info "Changes reverted.") },
            Cmd.none)

    | Save -> withDocument model (fun doc -> writeTo fx doc.Path doc model)

    | SaveAs ->
        withDocument model (fun doc ->
            model, Cmd.OfTask.either fx.PickSavePath (Path.GetFileName doc.Path) SavePathChosen (fun ex -> Failed ex.Message))

    | SavePathChosen None -> model, Cmd.none
    | SavePathChosen(Some path) -> withDocument model (fun doc -> writeTo fx path doc model)

    | Failed message ->
        { model with
            Busy = false
            Notice = Some(Problem message) },
        Cmd.none

    | DismissNotice -> { model with Notice = None }, Cmd.none

    | AutoDismiss id when id = model.NoticeId -> { model with Notice = None }, Cmd.none
    | AutoDismiss _ -> model, Cmd.none

    | SetServerFilter text -> { model with ServerFilter = text }, Cmd.none
    | SetOwnedOnly value -> { model with OwnedOnly = value }, Cmd.none
    | DropHover value -> { model with DropHover = value }, Cmd.none

/// How long an informational notice stays up.
let noticeDuration = 4000

/// <see cref="step"/>, plus notice bookkeeping: every new notice gets an id, and
/// informational ones schedule their own dismissal. Problems stay until dismissed.
let update (fx: Effects) (msg: Msg) (model: Model) : Model * Cmd<Msg> =
    let next, cmd = step fx msg model

    if next.Notice = model.Notice || next.Notice.IsNone then
        next, cmd
    else
        let id = model.NoticeId + 1

        let dismiss =
            match next.Notice with
            | Some(Info _) -> Cmd.OfAsync.perform (fun (ms: int) -> Async.Sleep ms) noticeDuration (fun () -> AutoDismiss id)
            | _ -> Cmd.none

        { next with NoticeId = id }, Cmd.batch [ cmd; dismiss ]
