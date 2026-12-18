module DW2SaveEditor.Program

open System.IO
open Avalonia
open Avalonia.Controls
open Avalonia.Controls.ApplicationLifetimes
open Avalonia.Input
open Avalonia.Interactivity
open Avalonia.Markup.Xaml.Styling
open Avalonia.Platform.Storage
open Avalonia.Themes.Fluent
open Avalonia.FuncUI.Hosts
open Avalonia.FuncUI.Elmish
open Elmish
open DW2SaveEditor.State

let private memoryCardFiles =
    FilePickerFileType(
        "Memory cards and save images",
        Patterns = [| "*.mcd"; "*.mcr"; "*.mc"; "*.mci"; "*.ps"; "*.psm"; "*.srm"; "*.vm1"; "*.vmc"; "*.ddf"; "*.bin" |]
    )

let private localPath (file: IStorageItem) : string option =
    match file with
    | null -> None
    | f -> f.TryGetLocalPath() |> Option.ofObj

/// The real side effects, backed by the window's storage provider and the file system.
let effects (window: Window) : Effects =
    { PickOpenPath =
        fun () ->
            task {
                let! files =
                    window.StorageProvider.OpenFilePickerAsync(
                        FilePickerOpenOptions(
                            Title = "Open a memory card",
                            AllowMultiple = false,
                            FileTypeFilter = [| memoryCardFiles; FilePickerFileTypes.All |]
                        )
                    )

                return files |> Seq.tryHead |> Option.bind localPath
            }
      PickSavePath =
        fun suggested ->
            task {
                let! file =
                    window.StorageProvider.SaveFilePickerAsync(
                        FilePickerSaveOptions(Title = "Save memory card as", SuggestedFileName = suggested)
                    )

                return localPath file
            }
      ReadFile = fun path -> File.ReadAllBytesAsync path
      WriteFile =
        fun path bytes ->
            task {
                // Every save keeps its own timestamped copy of the file it replaces:
                // emulators write their own "<card>.bak", so a fixed name is not ours to rely on.
                if File.Exists path then
                    let stamp = System.DateTime.Now.ToString "yyyyMMdd-HHmmss"
                    File.Copy(path, $"{path}.{stamp}.bak", true)

                do! File.WriteAllBytesAsync(path, bytes)
            } }

/// Turns files dragged onto the window into messages.
let private dragAndDrop (window: Window) (dispatch: Msg -> unit) : System.IDisposable =
    let filePath (e: DragEventArgs) =
        match e.DataTransfer with
        | null -> None
        | data -> data.TryGetFile() |> localPath

    DragDrop.SetAllowDrop(window, true)

    let handlers =
        [ window.AddDisposableHandler(
              DragDrop.DragEnterEvent,
              System.EventHandler<DragEventArgs>(fun _ e ->
                  if (filePath e).IsSome then
                      dispatch (DropHover true))
          )
          window.AddDisposableHandler(
              DragDrop.DragOverEvent,
              System.EventHandler<DragEventArgs>(fun _ e ->
                  e.DragEffects <- if (filePath e).IsSome then DragDropEffects.Copy else DragDropEffects.None)
          )
          window.AddDisposableHandler(
              DragDrop.DragLeaveEvent,
              System.EventHandler<DragEventArgs>(fun _ _ -> dispatch (DropHover false))
          )
          window.AddDisposableHandler(
              DragDrop.DropEvent,
              System.EventHandler<DragEventArgs>(fun _ e ->
                  dispatch (DropHover false)

                  match filePath e with
                  | Some path -> dispatch (OpenPathChosen(Some path))
                  | None -> ())
          ) ]

    { new System.IDisposable with
        member _.Dispose() =
            for h in handlers do
                h.Dispose() }

type MainWindow(startupPath: string option) as this =
    inherit HostWindow()

    do
        base.Title <- "DW2 Save Editor"
        // Taskbar / window icon on Windows and Linux; macOS takes the bundle's .icns.
        base.Icon <- WindowIcon(Platform.AssetLoader.Open(System.Uri "avares://DW2SaveEditor/Assets/AppIcon.png"))
        base.Width <- 1240.0
        base.Height <- 820.0
        base.MinWidth <- 980.0
        base.MinHeight <- 600.0
        // The grid backdrop paints the whole window.
        base.Background <- Media.Brushes.Black

        Program.mkProgram init (update (effects this)) Views.view
        |> Program.withSubscription (fun _ -> [ [ "drag-and-drop" ], dragAndDrop this ])
        |> Program.withHost this
        |> Program.runWithAvaloniaSyncDispatch startupPath

type App(startupPath: string option) =
    inherit Application()

    new() = App(None)

    override this.Initialize() =
        this.Name <- "DW2 Save Editor"

        // Fluent with the editor's teal accent and a deep, slightly green dark palette.
        let fluent = FluentTheme()

        fluent.Palettes[Styling.ThemeVariant.Dark] <-
            ColorPaletteResources(
                Accent = Media.Color.Parse "#2FC9A2",
                RegionColor = Media.Color.Parse "#071114",
                AltHigh = Media.Color.Parse "#071114",
                ChromeMediumLow = Media.Color.Parse "#0E2126",
                ChromeMedium = Media.Color.Parse "#13292F",
                ChromeLow = Media.Color.Parse "#0B1B1F",
                ChromeHigh = Media.Color.Parse "#2A4A50",
                ListLow = Media.Color.Parse "#163035",
                ListMedium = Media.Color.Parse "#1E3D43"
            )

        this.Styles.Add fluent
        this.Styles.Add(StyleInclude(null :> System.Uri, Source = System.Uri "avares://DW2SaveEditor/Styles.axaml"))
        this.RequestedThemeVariant <- Styling.ThemeVariant.Dark

    override this.OnFrameworkInitializationCompleted() =
        match this.ApplicationLifetime with
        | :? IClassicDesktopStyleApplicationLifetime as desktop -> desktop.MainWindow <- MainWindow(startupPath)
        | _ -> ()

[<EntryPoint>]
let main (args: string[]) =
    // Optional: a file to open on start, e.g. `dotnet run -- card.mcd`.
    let startupPath = args |> Array.tryHead |> Option.map Path.GetFullPath

    AppBuilder
        .Configure<App>(fun () -> App(startupPath))
        .UsePlatformDetect()
        .UseSkia()
        .StartWithClassicDesktopLifetime(args)
