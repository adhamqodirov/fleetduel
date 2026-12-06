using System.Linq;
using System.Threading.Tasks;
using FleetDuel.CloudCode.Matches;
using Newtonsoft.Json;

namespace FleetDuel.CloudCode.Tests
{
    public class MatchCreationTests
    {
        [Fact]
        public async Task CreateMatch_ByLobbyMember_StartsInPlacement()
        {
            var h = new MatchHarness();
            MatchResponse response = await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby);

            Assert.Null(response.Error);
            Assert.Equal("Placement", response.View.Phase);
            Assert.Equal(0, response.View.You);
            Assert.False(response.View.YouReady);
            Assert.False(response.View.YourTurn);
            Assert.NotNull(response.View.DeadlineUtc);
        }

        [Fact]
        public async Task CreateMatch_ByBothPlayers_IsIdempotent_AndAssignsOppositeSeats()
        {
            var h = new MatchHarness();
            MatchResponse a = await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby);
            MatchResponse b = await h.Service.CreateMatchAsync(MatchHarness.Bob, MatchHarness.Lobby);

            Assert.Null(b.Error);
            Assert.Equal(a.View.MatchId, b.View.MatchId);
            Assert.Equal(0, a.View.You);
            Assert.Equal(1, b.View.You);
            Assert.Equal(1, h.Store.SaveCount);
        }

        [Fact]
        public async Task CreateMatch_ByOutsider_IsRejected()
        {
            var h = new MatchHarness();
            MatchResponse response = await h.Service.CreateMatchAsync("mallory", MatchHarness.Lobby);
            Assert.Equal(MatchErrors.NotParticipant, response.Error);
        }

        [Fact]
        public async Task CreateMatch_WithOnePlayerInTheLobby_IsNotReady()
        {
            var h = new MatchHarness();
            h.Lobbies.Add("solo", MatchHarness.Alice);
            Assert.Equal(MatchErrors.LobbyNotReady, (await h.Service.CreateMatchAsync(MatchHarness.Alice, "solo")).Error);
        }

        [Fact]
        public async Task CreateMatch_UnknownLobby_IsNotFound()
        {
            var h = new MatchHarness();
            Assert.Equal(MatchErrors.NotFound, (await h.Service.CreateMatchAsync(MatchHarness.Alice, "nope")).Error);
        }

        [Fact]
        public async Task ReadingAnotherPlayersMatch_IsRejected()
        {
            var h = new MatchHarness();
            await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby);
            Assert.Equal(MatchErrors.NotParticipant, (await h.View("mallory")).Error);
            Assert.Equal(MatchErrors.NotFound, (await h.Service.GetMatchViewAsync(MatchHarness.Alice, "other")).Error);
        }

        [Fact]
        public async Task BlankArguments_AreBadRequests()
        {
            var h = new MatchHarness();
            Assert.Equal(MatchErrors.BadRequest, (await h.Service.CreateMatchAsync("", "x")).Error);
            Assert.Equal(MatchErrors.BadRequest, (await h.Service.GetMatchViewAsync("alice", " ")).Error);
        }
    }

    public class FleetSubmissionTests
    {
        [Fact]
        public async Task SubmitValidFleet_MarksReady_AndBattleStartsWhenBothAreIn()
        {
            var h = new MatchHarness();
            await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby);

            MatchResponse first = await h.Service.SubmitFleetAsync(MatchHarness.Alice, MatchHarness.Lobby, Fleets.Left());
            Assert.Null(first.Error);
            Assert.True(first.View.YouReady);
            Assert.False(first.View.OpponentReady);
            Assert.Equal("Placement", first.View.Phase);
            Assert.Equal(5, first.View.MyFleet.Count);

            MatchResponse second = await h.Service.SubmitFleetAsync(MatchHarness.Bob, MatchHarness.Lobby, Fleets.Right());
            Assert.Equal("Battle", second.View.Phase);
            Assert.True(second.View.OpponentReady);

            Assert.True((await h.View(MatchHarness.Alice)).View.YourTurn);   // Alice is the first player
            Assert.False((await h.View(MatchHarness.Bob)).View.YourTurn);
        }

        [Fact]
        public async Task FirstPlayer_FollowsTheCoinFlip()
        {
            var h = new MatchHarness(firstPlayer: 1);
            await h.StartBattleAsync();
            Assert.True((await h.View(MatchHarness.Bob)).View.YourTurn);
            Assert.False((await h.View(MatchHarness.Alice)).View.YourTurn);
        }

        [Fact]
        public async Task TouchingFleet_IsRejected_WithoutChangingState()
        {
            var h = new MatchHarness();
            await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby);
            var touching = Fleets.Left();
            touching[1].Y = 1; // battleship directly under the carrier

            MatchResponse response = await h.Service.SubmitFleetAsync(MatchHarness.Alice, MatchHarness.Lobby, touching);
            Assert.Equal(MatchErrors.InvalidFleet, response.Error);
            Assert.False(response.View.YouReady);
        }

        [Fact]
        public async Task OutOfBounds_WrongCount_AndUnknownShips_AreRejected()
        {
            var h = new MatchHarness();
            await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby);

            var outOfBounds = Fleets.Left();
            outOfBounds[0].X = 6; // carrier would run off the grid
            Assert.Equal(MatchErrors.InvalidFleet, (await h.Service.SubmitFleetAsync("alice", MatchHarness.Lobby, outOfBounds)).Error);

            var missing = Fleets.Left().Take(4).ToList();
            Assert.Equal(MatchErrors.InvalidFleet, (await h.Service.SubmitFleetAsync("alice", MatchHarness.Lobby, missing)).Error);

            var unknown = Fleets.Left();
            unknown[0].Type = "dreadnought";
            Assert.Equal(MatchErrors.InvalidFleet, (await h.Service.SubmitFleetAsync("alice", MatchHarness.Lobby, unknown)).Error);

            Assert.Equal(MatchErrors.InvalidFleet, (await h.Service.SubmitFleetAsync("alice", MatchHarness.Lobby, null)).Error);
            Assert.Equal(MatchErrors.InvalidFleet, (await h.Service.SubmitFleetAsync("alice", MatchHarness.Lobby, new[] { (ShipDto)null }.ToList())).Error);
        }

        [Fact]
        public async Task SubmittingTwice_IsIdempotent_AndCannotReplaceTheFleet()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();
            var cheat = Fleets.Right(); // try to swap the fleet mid-battle

            MatchResponse response = await h.Service.SubmitFleetAsync(MatchHarness.Alice, MatchHarness.Lobby, cheat);
            Assert.Null(response.Error);
            Assert.Equal(Fleets.Left()[0].X, response.View.MyFleet[0].X);
        }

        [Fact]
        public async Task Outsider_CannotSubmit()
        {
            var h = new MatchHarness();
            await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby);
            Assert.Equal(MatchErrors.NotParticipant, (await h.Service.SubmitFleetAsync("mallory", MatchHarness.Lobby, Fleets.Left())).Error);
        }
    }

    public class FiringTests
    {
        [Fact]
        public async Task Fire_BeforeBattle_IsWrongPhase()
        {
            var h = new MatchHarness();
            await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby);
            Assert.Equal(MatchErrors.WrongPhase, (await h.Fire(MatchHarness.Alice, 0, 0)).Error);
        }

        [Fact]
        public async Task Fire_OutOfTurn_IsRejected_AndStateUnchanged()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();

            MatchResponse response = await h.Fire(MatchHarness.Bob, 0, 0);
            Assert.Equal(MatchErrors.NotYourTurn, response.Error);
            Assert.Empty(response.View.Shots);
        }

        [Fact]
        public async Task Miss_PassesTheTurn()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();

            MatchResponse response = await h.Fire(MatchHarness.Alice, 0, 0); // Bob's fleet starts at x=5: (0,0) is water
            Assert.Null(response.Error);
            Assert.Equal("Miss", response.View.Shots.Single().Result);
            Assert.False(response.View.YourTurn);
            Assert.True((await h.View(MatchHarness.Bob)).View.YourTurn);
        }

        [Fact]
        public async Task Hit_KeepsTheTurn()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();

            MatchResponse response = await h.Fire(MatchHarness.Alice, 5, 1); // Bob's carrier
            Assert.Equal("Hit", response.View.Shots.Single().Result);
            Assert.True(response.View.YourTurn);
        }

        [Fact]
        public async Task SinkingAShip_RevealsItToBothPlayers()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();

            MatchResponse last = null;
            foreach (var cell in new[] { (8, 9), (9, 9) }) // Bob's destroyer
            {
                last = await h.Fire(MatchHarness.Alice, cell.Item1, cell.Item2);
            }

            ShotDto sunk = last.View.Shots.Last();
            Assert.Equal("Sunk", sunk.Result);
            Assert.Equal("destroyer", sunk.SunkShip.Type);

            ShotDto seenByBob = (await h.View(MatchHarness.Bob)).View.Shots.Last();
            Assert.False(seenByBob.ByMe);
            Assert.Equal("destroyer", seenByBob.SunkShip.Type);
        }

        [Fact]
        public async Task ShootingTheSameCellTwice_IsRejected_AndKeepsTheTurn()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();
            await h.Fire(MatchHarness.Alice, 5, 1); // hit: Alice keeps the turn

            MatchResponse again = await h.Fire(MatchHarness.Alice, 5, 1);
            Assert.Equal(MatchErrors.AlreadyShot, again.Error);
            Assert.True(again.View.YourTurn);
            Assert.Single(again.View.Shots);
        }

        [Theory]
        [InlineData(-1, 0)]
        [InlineData(0, -1)]
        [InlineData(10, 0)]
        [InlineData(0, 10)]
        public async Task OutOfRangeCoordinates_AreBadRequests(int x, int y)
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();
            Assert.Equal(MatchErrors.BadRequest, (await h.Fire(MatchHarness.Alice, x, y)).Error);
        }

        [Fact]
        public async Task RetryingTheSameShotId_DoesNotFireTwice_EvenAfterTheTurnMovedOn()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();

            MatchResponse first = await h.Fire(MatchHarness.Alice, 0, 0, "shot-1"); // miss: turn passes to Bob
            MatchResponse retry = await h.Fire(MatchHarness.Alice, 0, 0, "shot-1");  // network retry

            Assert.Null(first.Error);
            Assert.Null(retry.Error);
            Assert.Single(retry.View.Shots);
            Assert.Equal(first.View.Version, retry.View.Version);
        }

        [Fact]
        public async Task Fire_WithoutAShotId_IsABadRequest()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();
            Assert.Equal(MatchErrors.BadRequest, (await h.Service.FireAsync("alice", MatchHarness.Lobby, 0, 0, "")).Error);
            Assert.Equal(MatchErrors.BadRequest, (await h.Service.FireAsync("alice", MatchHarness.Lobby, 0, 0, new string('x', 100))).Error);
        }

        [Fact]
        public async Task Outsider_CannotFire()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();
            Assert.Equal(MatchErrors.NotParticipant, (await h.Fire("mallory", 0, 0)).Error);
        }

        [Fact]
        public async Task SinkingEveryShip_EndsTheMatch_WithTheShooterAsWinner()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();

            MatchResponse last = null;
            foreach (var cell in Fleets.Cells(Fleets.Right()))
            {
                last = await h.Fire(MatchHarness.Alice, cell.X, cell.Y);
                Assert.Null(last.Error);
            }

            Assert.Equal("Finished", last.View.Phase);
            Assert.Equal("You", last.View.Winner);
            Assert.Equal("Destroyed", last.View.EndReason);
            Assert.Equal("Opponent", (await h.View(MatchHarness.Bob)).View.Winner);

            Assert.Equal(MatchErrors.WrongPhase, (await h.Fire(MatchHarness.Alice, 0, 0)).Error);
        }

        [Fact]
        public async Task ViewNeverContainsTheOpponentFleet()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();
            await h.Fire(MatchHarness.Alice, 5, 1); // one hit on Bob's carrier

            MatchViewDto view = (await h.View(MatchHarness.Alice)).View;
            string json = JsonConvert.SerializeObject(view);

            // Only Alice's own five ships may appear as ship objects; Bob's carrier is not sunk so it must not be revealed.
            Assert.Equal(5, view.MyFleet.Count);
            Assert.Equal(5, System.Text.RegularExpressions.Regex.Matches(json, "\"Vertical\"").Count);
            Assert.DoesNotContain("\"X\":6,\"Y\":3", json); // Bob's battleship origin

            // And Bob sees none of Alice's shots' unsunk ship info either.
            string bobJson = JsonConvert.SerializeObject((await h.View(MatchHarness.Bob)).View);
            Assert.Equal(5, System.Text.RegularExpressions.Regex.Matches(bobJson, "\"Vertical\"").Count);
        }

        [Fact]
        public async Task LostUpdates_AreRetried()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();
            h.Store.ConflictNextSaves = 2; // two racing writers beat us

            MatchResponse response = await h.Fire(MatchHarness.Alice, 0, 0);
            Assert.Null(response.Error);
            Assert.Single(response.View.Shots);
        }

        [Fact]
        public async Task PersistentConflicts_GiveUpWithAConflictError()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();
            h.Store.ConflictNextSaves = 100;

            Assert.Equal(MatchErrors.Conflict, (await h.Fire(MatchHarness.Alice, 0, 0)).Error);
        }
    }

    public class TimeoutAndForfeitTests
    {
        [Fact]
        public async Task ExpiredTurn_PassesToTheOpponent_WhenAnyoneLooks()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();

            h.Clock.Advance(MatchService.TurnSeconds + 1);
            MatchViewDto bob = (await h.View(MatchHarness.Bob)).View;

            Assert.True(bob.YourTurn);
            Assert.Equal(1, bob.OpponentTimeouts);
            Assert.Equal(0, bob.MyTimeouts);
        }

        [Fact]
        public async Task ClaimTimeout_BeforeTheDeadline_ChangesNothing()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();
            h.Clock.Advance(10);

            MatchResponse response = await h.Service.ClaimTimeoutAsync(MatchHarness.Bob, MatchHarness.Lobby);
            Assert.False(response.View.YourTurn);
            Assert.Equal(0, response.View.OpponentTimeouts);
        }

        [Fact]
        public async Task LapsedPlayer_CannotFireAfterTheirTurnWasTaken()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();
            h.Clock.Advance(MatchService.TurnSeconds + 1);

            Assert.Equal(MatchErrors.NotYourTurn, (await h.Fire(MatchHarness.Alice, 0, 0)).Error);
        }

        [Fact]
        public async Task ThreeTimeoutsInARow_ForfeitTheMatch()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();

            for (int round = 0; round < 2; round++)
            {
                h.Clock.Advance(MatchService.TurnSeconds + 1); // Alice lapses
                Assert.Null((await h.Fire(MatchHarness.Bob, 9, round)).Error); // Bob plays a miss (water on Alice's board), turn returns to Alice
            }

            h.Clock.Advance(MatchService.TurnSeconds + 1); // third lapse
            MatchViewDto view = (await h.View(MatchHarness.Bob)).View;

            Assert.Equal("Finished", view.Phase);
            Assert.Equal("You", view.Winner);
            Assert.Equal("Timeout", view.EndReason);
            Assert.Equal("Opponent", (await h.View(MatchHarness.Alice)).View.Winner);
        }

        [Fact]
        public async Task Firing_ResetsTheTimeoutCounter()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();

            h.Clock.Advance(MatchService.TurnSeconds + 1);         // Alice lapses (1)
            await h.Fire(MatchHarness.Bob, 9, 0);                    // Bob misses; Alice's turn again
            await h.Fire(MatchHarness.Alice, 0, 0);                  // Alice fires: her counter resets
            Assert.Equal(0, (await h.View(MatchHarness.Alice)).View.MyTimeouts);
        }

        [Fact]
        public async Task LongAbsence_ChainsTimeoutsFairly()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();

            // 95 seconds with nobody acting: Alice lapses at 30 s, Bob at 60 s, Alice again at 90 s.
            h.Clock.Advance(95);
            MatchViewDto view = (await h.View(MatchHarness.Alice)).View;

            Assert.Equal("Battle", view.Phase);
            Assert.Equal(2, view.MyTimeouts);
            Assert.Equal(1, view.OpponentTimeouts);
            Assert.False(view.YourTurn); // it is Bob's turn again
        }

        [Fact]
        public async Task PlacementTimeout_AwardsTheMatchToTheReadyPlayer()
        {
            var h = new MatchHarness();
            await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby);
            await h.Service.SubmitFleetAsync(MatchHarness.Alice, MatchHarness.Lobby, Fleets.Left());

            h.Clock.Advance(MatchService.PlacementSeconds + 1);
            MatchViewDto view = (await h.View(MatchHarness.Alice)).View;

            Assert.Equal("Finished", view.Phase);
            Assert.Equal("You", view.Winner);
            Assert.Equal("Timeout", view.EndReason);
        }

        [Fact]
        public async Task PlacementTimeout_WhenNobodyIsReady_HasNoWinner()
        {
            var h = new MatchHarness();
            await h.Service.CreateMatchAsync(MatchHarness.Alice, MatchHarness.Lobby);

            h.Clock.Advance(MatchService.PlacementSeconds + 1);
            MatchViewDto view = (await h.View(MatchHarness.Bob)).View;

            Assert.Equal("Finished", view.Phase);
            Assert.Equal("None", view.Winner);
        }

        [Fact]
        public async Task Forfeit_GivesTheMatchToTheOpponent()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();

            MatchResponse response = await h.Service.ForfeitAsync(MatchHarness.Alice, MatchHarness.Lobby);
            Assert.Equal("Finished", response.View.Phase);
            Assert.Equal("Opponent", response.View.Winner);
            Assert.Equal("Forfeit", response.View.EndReason);

            MatchViewDto bob = (await h.View(MatchHarness.Bob)).View;
            Assert.Equal("You", bob.Winner);
        }

        [Fact]
        public async Task Forfeit_AfterTheMatchEnded_ChangesNothing()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();
            await h.Service.ForfeitAsync(MatchHarness.Alice, MatchHarness.Lobby);
            MatchResponse again = await h.Service.ForfeitAsync(MatchHarness.Bob, MatchHarness.Lobby);

            Assert.Equal("You", again.View.Winner); // Bob (the caller) is still the winner; the late forfeit is ignored
            Assert.Equal("Forfeit", again.View.EndReason);
        }

        [Fact]
        public async Task VersionIncreasesOnlyWhenStateChanges()
        {
            var h = new MatchHarness();
            await h.StartBattleAsync();
            int v1 = (await h.View(MatchHarness.Alice)).View.Version;
            int v2 = (await h.View(MatchHarness.Bob)).View.Version;
            Assert.Equal(v1, v2);

            await h.Fire(MatchHarness.Alice, 0, 0);
            Assert.True((await h.View(MatchHarness.Alice)).View.Version > v1);
        }
    }
}
