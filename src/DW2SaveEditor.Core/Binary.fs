namespace DW2SaveEditor.Core

/// A pending write of some bytes at an offset. Encoders return lists of these
/// instead of mutating a buffer, so encoding stays a pure function.
type Write = { Offset: int; Bytes: byte[] }

/// Little-endian readers over a byte array. They never mutate their input.
module Read =

    let u8 (data: byte[]) offset : byte = data[offset]

    let u16 (data: byte[]) offset : uint16 =
        uint16 data[offset] ||| (uint16 data[offset + 1] <<< 8)

    let u32 (data: byte[]) offset : uint32 =
        uint32 data[offset]
        ||| (uint32 data[offset + 1] <<< 8)
        ||| (uint32 data[offset + 2] <<< 16)
        ||| (uint32 data[offset + 3] <<< 24)

    let i32 (data: byte[]) offset : int32 = int32 (u32 data offset)

    let u8s (data: byte[]) offset count : byte list =
        List.init count (fun i -> data[offset + i])

    let u16s (data: byte[]) offset count : uint16 list =
        List.init count (fun i -> u16 data (offset + 2 * i))

/// Constructors and combinators for <see cref="Write"/>.
module Write =

    let private u16Bytes (v: uint16) = [| byte v; byte (v >>> 8) |]

    let private u32Bytes (v: uint32) =
        [| byte v; byte (v >>> 8); byte (v >>> 16); byte (v >>> 24) |]

    let u8 offset (v: byte) = { Offset = offset; Bytes = [| v |] }

    let u16 offset (v: uint16) = { Offset = offset; Bytes = u16Bytes v }

    let u32 offset (v: uint32) = { Offset = offset; Bytes = u32Bytes v }

    let i32 offset (v: int32) = u32 offset (uint32 v)

    let u8s offset (vs: byte list) = { Offset = offset; Bytes = List.toArray vs }

    let u16s offset (vs: uint16 list) =
        { Offset = offset; Bytes = vs |> List.toArray |> Array.collect u16Bytes }

    /// Moves a write that was produced relative to a structure to an absolute offset.
    let shift delta (w: Write) = { w with Offset = w.Offset + delta }

    /// Applies writes, in order, to a copy of <paramref name="source"/>. The source is left untouched.
    let applyTo (source: byte[]) (writes: Write seq) : byte[] =
        let copy = Array.copy source

        for w in writes do
            Array.blit w.Bytes 0 copy w.Offset w.Bytes.Length

        copy
