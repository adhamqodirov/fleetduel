using FleetDuel.CloudCode.Matches;

namespace FleetDuel.CloudCode.Tests
{
    public class MatchNameTests
    {
        [Theory]
        [InlineData("Captain 4821", "Captain 4821")]
        [InlineData("  Ivan  ", "Ivan")]
        [InlineData("Капитан 7", "Капитан 7")]
        [InlineData("<b>Hax</b>", "bHax/b")]
        [InlineData("a\nb\tc", "abc")]
        [InlineData("12345678901234567890", "1234567890123456")]
        [InlineData("   ", null)]
        [InlineData("", null)]
        [InlineData(null, null)]
        [InlineData("<>", null)]
        public void SanitizeName_CleansInput(string input, string expected)
        {
            Assert.Equal(expected, MatchService.SanitizeName(input));
        }

        [Fact]
        public async Task Names_AreExchanged_AndShownAsOpponentName()
        {
            var h = new MatchHarness();
            await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby, "Alice The Great");
            MatchResponse bob = await h.Service.CreateMatchAsync(MatchHarness.Bob, MatchHarness.Lobby, "Bob");
            MatchResponse alice = await h.Service.GetMatchViewAsync(MatchHarness.Alice, MatchHarness.Lobby);

            Assert.Equal("Alice The Great", bob.View.OpponentName);
            Assert.Equal("Bob", alice.View.OpponentName);
        }

        [Fact]
        public async Task OpponentName_IsNull_WhenNoneWasSent()
        {
            var h = new MatchHarness();
            MatchResponse alice = await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby);
            Assert.Null(alice.View.OpponentName);
        }

        [Fact]
        public async Task FirstName_Wins_AndCannotBeChangedMidMatch()
        {
            var h = new MatchHarness();
            await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby, "Alice");
            await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby, "Renamed");
            MatchResponse bob = await h.Service.CreateMatchAsync(MatchHarness.Bob, MatchHarness.Lobby, "Bob");
            Assert.Equal("Alice", bob.View.OpponentName);
        }

        [Fact]
        public async Task LongAndMarkupNames_AreSanitisedOnTheServer()
        {
            var h = new MatchHarness();
            await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby, "<color=red>" + new string('x', 40));
            MatchResponse bob = await h.Service.CreateMatchAsync(MatchHarness.Bob, MatchHarness.Lobby, "Bob");
            Assert.True(bob.View.OpponentName.Length <= MatchService.MaxNameLength);
            Assert.DoesNotContain("<", bob.View.OpponentName);
        }
    }
}
