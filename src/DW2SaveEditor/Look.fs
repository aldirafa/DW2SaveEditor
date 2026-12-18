/// Icons, colours and the grid backdrop: the parts of the look that live in code.
module DW2SaveEditor.Look

open Avalonia
open Avalonia.Controls
open Avalonia.Media
open Avalonia.Media.Immutable
open DW2SaveEditor.Core

/// 24×24 path icons, drawn as filled shapes so they look the same on every platform.
module Icon =
    let tamer =
        "M12 12a4.5 4.5 0 1 0 0-9 4.5 4.5 0 0 0 0 9zm0 2c-4.4 0-8 2.2-8 5v2h16v-2c0-2.8-3.6-5-8-5z"

    let digimon =
        "M12 2C8.1 2 5 8.2 5 13.2 5 17.5 8.1 21 12 21s7-3.5 7-7.8C19 8.2 15.9 2 12 2zm-3 9.5a1.5 1.5 0 1 1 0 3 1.5 1.5 0 0 1 0-3zm6 0a1.5 1.5 0 1 1 0 3 1.5 1.5 0 0 1 0-3z"

    let items = "M3 7.5 12 3l9 4.5v9L12 21l-9-4.5v-9zm9 2.3 6.2-3.1L12 3.8 5.8 6.7 12 9.8z"

    let server =
        "M4 4h16v4.5H4zm0 5.75h16v4.5H4zM4 15.5h16V20H4zM6 5.5v1.5h2V5.5zm0 5.75v1.5h2v-1.5zM6 17v1.5h2V17z"

    let beetle =
        "M12 2.5 20.2 7v10L12 21.5 3.8 17V7zm0 5a4.5 4.5 0 1 0 0 9 4.5 4.5 0 0 0 0-9z"

    let story = "M5 2.5h2V22H5zM8 3.5h11l-2.8 4.25L19 12H8z"
    let folder = "M2.5 5.5h7l2 2h10v12h-19z"
    let save = "M4 3h12.5L20 6.5V21H4zm3 1.5V9h9V4.5zM7 13h10v6.5H7z"
    let undo = "M8 5 3 10l5 5v-3.5h6.5a3.5 3.5 0 0 1 0 7H11V21h3.5a6 6 0 0 0 0-12H8z"
    let card = "M5 2h10l4 4v16H5zm3 6v2h2V8zm4 0v2h2V8zm-4 4v2h2v-2zm4 0v2h2v-2z"
    let close = "M6.4 5 12 10.6 17.6 5 19 6.4 13.4 12l5.6 5.6-1.4 1.4-5.6-5.6L6.4 19 5 17.6l5.6-5.6L5 6.4z"
    let check = "M9.5 16.2 5.3 12l-1.4 1.4 5.6 5.6 11-11-1.4-1.4z"
    let warning = "M12 2 1.5 21h21zm-1 7h2v6h-2zm0 8h2v2h-2z"

let brush (hex: string) : IBrush = ImmutableSolidColorBrush(Color.Parse hex)

/// Colour of a Digi-Line position, shared by badges everywhere.
let statusColor =
    function
    | Party1 -> "#3DDBB4"
    | Party2 -> "#5AB8F0"
    | Party3 -> "#B58CF5"
    | Bench -> "#F5B54A"
    | Server -> "#83A8A0"
    | Empty -> "#3A5157"
    | UnknownStatus _ -> "#EF6F77"

let statusText =
    function
    | Party1 -> "B1"
    | Party2 -> "B2"
    | Party3 -> "B3"
    | Bench -> "BENCH"
    | Server -> "SERVER"
    | Empty -> "EMPTY"
    | UnknownStatus b -> $"0x%02X{b}"

/// The faint "digital grid" behind everything, echoing the game's menus,
/// with a soft glow in the upper corner. Draws once per resize; no animation cost.
type GridBackdrop() =
    inherit Control()

    static let minor = ImmutablePen(ImmutableSolidColorBrush(Color.FromArgb(16uy, 61uy, 219uy, 180uy)), 1.0)
    static let major = ImmutablePen(ImmutableSolidColorBrush(Color.FromArgb(34uy, 61uy, 219uy, 180uy)), 1.0)
    static let cell = 28.0

    static let glow =
        RadialGradientBrush(
            Center = RelativePoint(0.85, 0.0, RelativeUnit.Relative),
            GradientOrigin = RelativePoint(0.85, 0.0, RelativeUnit.Relative),
            RadiusX = RelativeScalar(0.75, RelativeUnit.Relative),
            RadiusY = RelativeScalar(0.75, RelativeUnit.Relative),
            GradientStops =
                (let stops = GradientStops()
                 stops.Add(GradientStop(Color.FromArgb(70uy, 30uy, 120uy, 105uy), 0.0))
                 stops.Add(GradientStop(Color.FromArgb(0uy, 7uy, 17uy, 20uy), 1.0))
                 stops)
        )

    override this.Render(context: DrawingContext) =
        let size = this.Bounds.Size
        context.FillRectangle(brush "#071114", Rect size)
        context.FillRectangle(glow, Rect size)

        let lines count (draw: int -> unit) =
            for i in 0..count do
                draw i

        lines (int (size.Width / cell)) (fun i ->
            let x = float i * cell + 0.5
            context.DrawLine((if i % 4 = 0 then major else minor), Point(x, 0.0), Point(x, size.Height)))

        lines (int (size.Height / cell)) (fun i ->
            let y = float i * cell + 0.5
            context.DrawLine((if i % 4 = 0 then major else minor), Point(0.0, y), Point(size.Width, y)))
