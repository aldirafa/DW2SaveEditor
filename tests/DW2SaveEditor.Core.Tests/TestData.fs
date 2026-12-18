module DW2SaveEditor.Core.Tests.TestData

open System
open System.Text
open DW2SaveEditor.Core

/// A random save image that looks like it came off a card: title frame "SC",
/// three icon frames, and a valid checksum.
let randomImage (seed: int) : byte[] =
    let rng = Random seed
    let bytes = Array.zeroCreate<byte> SaveImage.Size
    rng.NextBytes bytes
    bytes[0] <- byte 'S'
    bytes[1] <- byte 'C'
    bytes[2] <- 0x13uy // three icon frames
    bytes[3] <- 1uy
    Checksum.fix bytes

let private withFrameChecksum (frame: byte[]) =
    frame[127] <- Array.fold (^^^) 0uy frame[0..126]
    frame

let private frame (fill: byte[] -> unit) =
    let f = Array.zeroCreate<byte> 128
    fill f
    withFrameChecksum f

let private putU32 (f: byte[]) offset (v: uint32) =
    Array.blit (BitConverter.GetBytes v) 0 f offset (BitConverter.GetBytes v).Length

let private putU16 (f: byte[]) offset (v: uint16) =
    Array.blit (BitConverter.GetBytes v) 0 f offset (BitConverter.GetBytes v).Length

/// A raw 128 KB memory card image. <paramref name="files"/> are (file name, image) pairs;
/// each image is laid out over consecutive 8 KB blocks starting at block 1.
let memoryCard (files: (string * byte[]) list) : byte[] =
    let card = Array.zeroCreate<byte> 131072

    let put block index (f: byte[]) =
        Array.blit f 0 card (block * 8192 + index * 128) 128

    put 0 0 (frame (fun f -> f[0] <- byte 'M'; f[1] <- byte 'C'))

    // (block index, state, size, next, name)
    let entries =
        files
        |> List.fold
            (fun (next, acc) (name, image: byte[]) ->
                let count = (image.Length + 8191) / 8192
                let blocks = [ next .. next + count - 1 ]

                let es =
                    blocks
                    |> List.mapi (fun i b ->
                        let state =
                            if i = 0 then 0x51u
                            elif i = count - 1 then 0x53u
                            else 0x52u

                        let link = if i = count - 1 then 0xFFFFus else uint16 b // next block, 0-based = b
                        b, state, (if i = 0 then uint32 (count * 8192) else 0u), link, (if i = 0 then name else ""))

                Array.blit image 0 card (next * 8192) image.Length
                next + count, acc @ es)
            (1, [])
        |> snd

    for b in 1..15 do
        let entry = entries |> List.tryFind (fun (i, _, _, _, _) -> i = b)

        put 0 b (frame (fun f ->
            match entry with
            | Some(_, state, size, link, name) ->
                putU32 f 0 state
                putU32 f 4 size
                putU16 f 8 link
                Encoding.ASCII.GetBytes(name: string).CopyTo(f, 0x0A)
            | None ->
                putU32 f 0 0xA0u
                putU16 f 8 0xFFFFus))

    for i in 16..35 do
        put 0 i (frame (fun f -> putU32 f 0 0xFFFFFFFFu))

    card

let dw2FileName = "BASLUS-01193DMW2"

/// Offsets that differ between two equally long arrays.
let diff (a: byte[]) (b: byte[]) : int list =
    [ for i in 0 .. a.Length - 1 do
          if a[i] <> b[i] then
              yield i ]

let ok (r: Result<'a, 'e>) : 'a =
    match r with
    | Ok v -> v
    | Error e -> failwith $"Expected Ok, got Error {e}"
