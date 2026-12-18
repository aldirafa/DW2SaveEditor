module DW2SaveEditor.Core.Tests.GameDataTests

open Xunit
open DW2SaveEditor.Core

let private data = GameData.vanilla.Value

[<Fact>]
let ``loads the vanilla tables`` () =
    Assert.Equal({ Name = "None"; Value = 0uy }, data.Digimon.Head)
    Assert.Equal(Some "Agumon", GameData.tryName 3uy data.Digimon)
    Assert.Equal(Some "Poison Ivy", GameData.tryName 1uy data.Techs)
    Assert.Equal(237, data.Items.Length)
    Assert.Equal(SaveSlot.ImportantItemCount, data.ImportantItems.Length)
    Assert.Equal(Some "Rank Master", GameData.tryName 0x0Auy data.Ranks)
    Assert.Equal(19, data.SavePoints.Length)

[<Fact>]
let ``has parts for every Digi-Beetle part kind`` () =
    for kind in List.distinct SaveSlot.beetlePartKinds do
        Assert.NotEmpty(data.BeetleParts[kind])

[<Fact>]
let ``flag addresses and mission presets fit the slot's flag range`` () =
    Assert.Equal<int list>([ 0x1012..0x1022 ] @ [ 0x1024..0x1050 ], data.FlagAddresses)
    Assert.Equal(Some "Game Story", data.FlagNames.TryFind SaveSlot.StoryProgressOffset)
    Assert.NotEmpty(data.Missions)

    for mission in data.Missions do
        for address, _ in mission.Flags do
            Assert.InRange(address, SaveSlot.FlagsStart, SaveSlot.FlagsEnd)
