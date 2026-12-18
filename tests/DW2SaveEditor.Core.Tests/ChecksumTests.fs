module DW2SaveEditor.Core.Tests.ChecksumTests

open System
open Xunit
open DW2SaveEditor.Core

/// A line-by-line port of DW2-TT's SaveFile.CalculateChecksum, kept imperative on purpose
/// so it can serve as the reference for the functional version.
let private dw2ttChecksum (data: byte[]) : uint16 =
    let mutable data1 = 0
    let mutable calculated = 0
    let mutable ptr = 0
    let mutable counter = 0x1fff
    let mutable finished = false

    while not finished do
        if counter = 0 then
            finished <- true
        else
            counter <- counter - 2
            data1 <- int (BitConverter.ToUInt16(data, ptr))
            let data2 = ptr + 2

            if counter = -1 then
                finished <- true
            else
                ptr <- ptr + 4
                calculated <- int (BitConverter.ToUInt16(data, data2)) + (calculated ^^^ data1)

    BitConverter.ToUInt16(BitConverter.GetBytes(calculated ^^^ data1), 0)

[<Theory>]
[<InlineData(1)>]
[<InlineData(2)>]
[<InlineData(42)>]
[<InlineData(1234)>]
let ``matches DW2-TT's checksum on random data`` (seed: int) =
    let bytes = Array.zeroCreate<byte> 0x4000
    Random(seed).NextBytes bytes
    Assert.Equal(dw2ttChecksum bytes, Checksum.compute bytes)

[<Fact>]
let ``matches DW2-TT's checksum on all-0xFF data`` () =
    let bytes = Array.create 0x4000 0xFFuy
    Assert.Equal(dw2ttChecksum bytes, Checksum.compute bytes)

[<Fact>]
let ``fix makes the checksum valid and leaves the input alone`` () =
    let bytes = Array.zeroCreate<byte> 0x4000
    Random(7).NextBytes bytes
    let before = Array.copy bytes

    let fixedBytes = Checksum.fix bytes

    Assert.True(Checksum.isValid fixedBytes)
    Assert.Equal<byte[]>(before, bytes)
    Assert.Equal<int list>([], TestData.diff bytes fixedBytes |> List.filter (fun i -> i < Checksum.Offset))

[<Fact>]
let ``the checksum does not depend on its own field`` () =
    let image = TestData.randomImage 3
    let other = Array.copy image
    other[Checksum.Offset] <- other[Checksum.Offset] ^^^ 0xFFuy
    Assert.Equal(Checksum.compute image, Checksum.compute other)
