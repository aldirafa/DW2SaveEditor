/// Small, stateless building blocks for the editor's views.
///
/// Every input takes the current value and an <c>onChange</c> callback, and only calls it
/// when the user picked a value different from the current one, so property updates made
/// by the framework never turn into edits. Looks come from Styles.axaml via style classes.
module DW2SaveEditor.Widgets

open System
open Avalonia
open Avalonia.Controls
open Avalonia.Controls.Primitives
open Avalonia.Layout
open Avalonia.Media
open Avalonia.FuncUI
open Avalonia.FuncUI.DSL
open Avalonia.FuncUI.Types
open DW2SaveEditor.Core
open DW2SaveEditor.Look

/// Event handlers capture the values of the render that created them, so refresh them every render.
let private always = SubPatchOptions.Always

let labelWidth = 120.0

/// Gives a view an identity: when the key changes, its controls are recreated instead of patched
/// (which also replays the entrance animations).
let keyed (key: string) (content: IView) : IView =
    ContentControl.create [ ContentControl.content content ] |> View.withKey key :> IView

// ── Layout ────────────────────────────────────────────────────────────────────

let icon (size: float) (path: string) : IView =
    PathIcon.create [ PathIcon.data path; PathIcon.width size; PathIcon.height size ]

let textBlock (classes: string list) (text: string) : IView =
    TextBlock.create [ TextBlock.classes classes; TextBlock.text text; TextBlock.verticalAlignment VerticalAlignment.Center ]

/// A label on the left, a control on the right.
let field (label: string) (control: IView) : IView =
    DockPanel.create
        [ DockPanel.margin (Thickness(0.0, 3.0))
          DockPanel.children
              [ TextBlock.create
                    [ TextBlock.dock Dock.Left
                      TextBlock.width labelWidth
                      TextBlock.classes [ "label" ]
                      TextBlock.text label ]
                control ] ]

let stack (children: IView list) : IView =
    StackPanel.create [ StackPanel.spacing 2.0; StackPanel.children children ]

let row (spacing: float) (children: IView list) : IView =
    StackPanel.create
        [ StackPanel.orientation Orientation.Horizontal
          StackPanel.spacing spacing
          StackPanel.children children ]

/// A titled card.
let card (title: string) (children: IView list) : IView =
    Border.create
        [ Border.classes [ "card" ]
          Border.child (
              StackPanel.create
                  [ StackPanel.spacing 2.0
                    StackPanel.children (textBlock [ "cardTitle" ] (title.ToUpperInvariant()) :: children) ]
          ) ]

/// Columns that share the width equally.
let columns (count: int) (spacing: float) (children: IView list) : IView =
    Grid.create
        [ Grid.columnDefinitions (List.replicate count "*" |> String.concat $",{spacing},")
          Grid.children (
              children
              |> List.mapi (fun i child -> ContentControl.create [ Grid.column (i * 2); ContentControl.content child ] :> IView)
          ) ]

/// A fixed number of equal columns, filled row by row.
let grid (count: int) (children: IView list) : IView =
    UniformGrid.create [ UniformGrid.columns count; UniformGrid.children children ]

let scroll (content: IView) : IView =
    ScrollViewer.create
        [ ScrollViewer.horizontalScrollBarVisibility ScrollBarVisibility.Disabled
          ScrollViewer.padding (Thickness(0.0, 0.0, 14.0, 0.0))
          ScrollViewer.content content ]

/// A small coloured pill.
let badge (color: string) (text: string) : IView =
    Border.create
        [ Border.classes [ "badge" ]
          Border.background color
          Border.child (TextBlock.create [ TextBlock.text text ]) ]

let statusBadge (status: DigiLineStatus) : IView = badge (statusColor status) (statusText status)

/// A thin animated bar, e.g. HP 416 / 416.
let statBar (kind: string) (value: float) (max: float) : IView =
    ProgressBar.create
        [ ProgressBar.classes [ "stat"; kind ]
          ProgressBar.minWidth 0.0
          ProgressBar.minimum 0.0
          ProgressBar.maximum (Math.Max(max, 1.0))
          ProgressBar.value (Math.Min(value, Math.Max(max, 1.0))) ]

// ── Inputs ────────────────────────────────────────────────────────────────────

/// Whole-number input clamped to [min, max].
let number (min: decimal) (max: decimal) (value: decimal) (onChange: decimal -> unit) : IView =
    NumericUpDown.create
        [ NumericUpDown.classes [ "mono" ]
          NumericUpDown.minimum min
          NumericUpDown.maximum max
          NumericUpDown.increment 1m
          NumericUpDown.formatString "0"
          NumericUpDown.value (Nullable value)
          NumericUpDown.minWidth 130.0
          NumericUpDown.horizontalAlignment HorizontalAlignment.Left
          NumericUpDown.onValueChanged (
              (fun v ->
                  if v.HasValue then
                      let v = Math.Clamp(Math.Round v.Value, min, max)

                      if v <> value then
                          onChange v),
              always
          ) ]

let byteNumber (value: byte) (onChange: byte -> unit) =
    number 0m 255m (decimal value) (byte >> onChange)

let u16Number (max: uint16) (value: uint16) (onChange: uint16 -> unit) =
    number 0m (decimal max) (decimal value) (uint16 >> onChange)

let text (maxLength: int) (value: string) (onChange: string -> unit) : IView =
    TextBox.create
        [ TextBox.text value
          TextBox.maxLength maxLength
          TextBox.minWidth 160.0
          TextBox.horizontalAlignment HorizontalAlignment.Left
          TextBox.onTextChanged ((fun t -> if t <> value then onChange t), always) ]

/// A two-digit hex byte.
let hexByte (value: byte) (onChange: byte -> unit) : IView =
    let shown = value.ToString "X2"

    TextBox.create
        [ TextBox.classes [ "mono" ]
          TextBox.text shown
          TextBox.maxLength 2
          TextBox.width 52.0
          TextBox.horizontalAlignment HorizontalAlignment.Left
          TextBox.onTextChanged (
              (fun t ->
                  match Byte.TryParse(t, Globalization.NumberStyles.HexNumber, null) with
                  | true, b when b <> value -> onChange b
                  | _ -> ()),
              always
          ) ]

let private isChecked (e: Interactivity.RoutedEventArgs) =
    match e.Source with
    | :? ToggleButton as b -> Some(b.IsChecked.GetValueOrDefault())
    | _ -> None

let check (value: bool) (label: string) (onChange: bool -> unit) : IView =
    CheckBox.create
        [ CheckBox.content label
          CheckBox.isChecked value
          CheckBox.onIsCheckedChanged (
              (fun e ->
                  match isChecked e with
                  | Some c when c <> value -> onChange c
                  | _ -> ()),
              always
          ) ]

/// A pill that toggles on and off.
let chip (value: bool) (label: string) (onChange: bool -> unit) : IView =
    ToggleButton.create
        [ ToggleButton.classes [ "chip" ]
          ToggleButton.isChecked value
          ToggleButton.content label
          ToggleButton.onIsCheckedChanged (
              (fun e ->
                  match isChecked e with
                  | Some c when c <> value -> onChange c
                  | _ -> ()),
              always
          ) ]

/// A drop-down over labelled values. A current value missing from the list is shown as "Unknown (0x..)".
let pick (entries: (string * 'v) list) (current: 'v) (onChange: 'v -> unit) : IView =
    let entries =
        if entries |> List.exists (fun (_, v) -> v = current) then
            entries
        else
            entries @ [ $"Unknown (0x%X{Convert.ToUInt32(box current)})", current ]

    ComboBox.create
        [ ComboBox.dataItems (entries |> List.map fst)
          ComboBox.selectedIndex (entries |> List.findIndex (fun (_, v) -> v = current))
          ComboBox.minWidth 120.0
          ComboBox.horizontalAlignment HorizontalAlignment.Stretch
          ComboBox.maxDropDownHeight 420.0
          ComboBox.onSelectedIndexChanged (
              (fun i ->
                  match List.tryItem i entries with
                  | Some(_, v) when v <> current -> onChange v
                  | _ -> ()),
              always
          ) ]

/// <see cref="pick"/> over game data names.
let pickNamed (entries: Named<'v> list) (current: 'v) (onChange: 'v -> unit) : IView =
    pick (entries |> List.map (fun e -> e.Name, e.Value)) current onChange

/// A button with an icon and a label.
let iconButton (classes: string list) (iconPath: string) (label: string) (enabled: bool) (onClick: unit -> unit) : IView =
    Button.create
        [ Button.classes classes
          Button.isEnabled enabled
          Button.onClick ((fun _ -> onClick ()), always)
          Button.content (row 8.0 [ icon 15.0 iconPath; textBlock [] label ]) ]
