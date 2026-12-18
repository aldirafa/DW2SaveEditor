module DW2SaveEditor.Core.Tests.GameTextTests

open Xunit
open DW2SaveEditor.Core
open DW2SaveEditor.Core.Tests.TestData

[<Fact>]
let ``decodes letters, digits and specials up to the terminator`` () =
    // "Ag 7!" then terminator, then garbage that must be ignored
    let bytes = [ 0x0Auy; 0x2Auy; 0xFDuy; 0x07uy; 0x45uy; 0xFFuy; 0x01uy ]
    Assert.Equal("Ag 7!", GameText.decode bytes)

[<Fact>]
let ``unknown bytes decode to hex escapes that encode back`` () =
    let bytes = [ 0x0Auy; 0x43uy; 0xF0uy; 0x06uy ]
    let text = GameText.decode bytes
    Assert.Equal("A{43}{F0}6", text)
    Assert.Equal<byte list>(bytes, ok (GameText.encode text))

[<Fact>]
let ``tryCreate pads with the terminator`` () =
    let name = ok (GameText.tryCreate 6 "Aldi")
    Assert.Equal<byte list>([ 0x0Auy; 0x2Fuy; 0x27uy; 0x2Cuy; 0xFFuy; 0xFFuy ], GameText.raw name)
    Assert.Equal("Aldi", GameText.toString name)

[<Fact>]
let ``a name may fill the whole field without a terminator`` () =
    let name = ok (GameText.tryCreate 6 "Ryo123")
    Assert.Equal(6, GameText.capacity name)
    Assert.Equal("Ryo123", GameText.toString name)

[<Fact>]
let ``rejects text that is too long`` () =
    Assert.Equal(Error(TooLong(6, 7)), GameText.tryCreate 6 "Abcdefg")

[<Fact>]
let ``rejects characters the game cannot show`` () =
    Assert.Equal(Error(UnsupportedCharacter '@'), GameText.tryCreate 6 "a@b")

[<Fact>]
let ``tryUpdate keeps the original bytes when the text is unchanged`` () =
    let original = GameText.ofRaw [ 0x0Auy; 0xFFuy; 0x12uy; 0x34uy ]
    Assert.Equal(original, ok (GameText.tryUpdate "A" original))

    let changed = ok (GameText.tryUpdate "B" original)
    Assert.Equal<byte list>([ 0x0Buy; 0xFFuy; 0xFFuy; 0xFFuy ], GameText.raw changed)
