using FleetDuel.Application;
using FleetDuel.CloudCode.Matches;
using FleetDuel.Core;
using FleetDuel.Core.Bot;

namespace FleetDuel.CloudCode.Tests
{
    /// <summary>The client's OnlineMatchSession talking to the real MatchService (in process, over JSON).</summary>
    public class OnlineSessionTests
    {
        private static readonly RulesSettings Rules = RulesSettings.Default;

        private sealed class Duel
        {
            public MatchHarness Harness { get; } = new MatchHarness();
            public InProcessGateway GatewayA { get; private set; }
            public InProcessGateway GatewayB { get; private set; }
            public OnlineMatchSession A { get; private set; }
            public OnlineMatchSession B { get; private set; }

            public static async Task<Duel> OpenAsync()
            {
                var duel = new Duel();
                duel.GatewayA = new InProcessGateway(duel.Harness.Service, MatchHarness.Alice);
                duel.GatewayB = new InProcessGateway(duel.Harness.Service, MatchHarness.Bob);
                duel.A = await OnlineMatchSession.CreateAsync(duel.GatewayA, MatchHarness.Lobby, Rules, "Bob", Wait.Tick, 5, 1);
                duel.B = await OnlineMatchSession.CreateAsync(duel.GatewayB, MatchHarness.Lobby, Rules, "Alice", Wait.Tick, 5, 1);
                return duel;
            }

            public async Task StartBattleAsync()
            {
                Assert.True(await A.SubmitFleetAsync(RandomFleetGenerator.Generate(Rules, 11)));
                Assert.Equal(MatchPhase.WaitingForOpponent, A.View.Phase);
                Assert.True(await B.SubmitFleetAsync(RandomFleetGenerator.Generate(Rules, 22)));
                await Wait.UntilAsync(() => A.View.Phase == MatchPhase.Battle && B.View.Phase == MatchPhase.Battle);
            }

            public OnlineMatchSession Shooter => A.View.IsMyTurn ? A : B;
        }

        [Fact]
        public async Task Create_StartsInPlacement_ForBothSeats()
        {
            Duel duel = await Duel.OpenAsync();
            Assert.Equal(MatchPhase.Placement, duel.A.View.Phase);
            Assert.Equal(MatchPhase.Placement, duel.B.View.Phase);
            Assert.NotNull(duel.A.View.TurnDeadlineUtc);
            duel.A.Dispose();
            duel.B.Dispose();
        }

        [Fact]
        public async Task OpponentNames_ArrivePerSeat()
        {
            var h = new MatchHarness();
            var a = await OnlineMatchSession.CreateAsync(new InProcessGateway(h.Service, MatchHarness.Alice), MatchHarness.Lobby, Rules, null, Wait.Tick, 5, 1, "Alice");
            var b = await OnlineMatchSession.CreateAsync(new InProcessGateway(h.Service, MatchHarness.Bob), MatchHarness.Lobby, Rules, null, Wait.Tick, 5, 1, "Bob");
            Assert.Equal("Alice", b.View.OpponentName);
            await Wait.UntilAsync(() => a.View.OpponentName == "Bob");
            a.Dispose();
            b.Dispose();
        }

        [Fact]
        public async Task Create_ForAStrangersLobby_ReturnsNull()
        {
            var h = new MatchHarness();
            var outsider = new InProcessGateway(h.Service, "mallory");
            Assert.Null(await OnlineMatchSession.CreateAsync(outsider, MatchHarness.Lobby, Rules, "?", Wait.Tick, 5, 1));
        }

        [Fact]
        public async Task InvalidFleet_IsRejected_AndRaisesAnError()
        {
            Duel duel = await Duel.OpenAsync();
            string error = null;
            duel.A.Error += e => error = e;

            var broken = new FleetLayout(new[] { new Ship(ShipType.Carrier, new Coord(0, 0), Orientation.Horizontal) });
            Assert.False(await duel.A.SubmitFleetAsync(broken));
            Assert.NotNull(error);
            Assert.Equal(MatchPhase.Placement, duel.A.View.Phase);
            duel.A.Dispose();
            duel.B.Dispose();
        }

        [Fact]
        public async Task TwoBots_PlayAFullMatch_ToTheSameConclusion()
        {
            Duel duel = await Duel.OpenAsync();
            await duel.StartBattleAsync();

            int eventsA = 0, eventsB = 0;
            duel.A.ShotResolved += _ => eventsA++;
            duel.B.ShotResolved += _ => eventsB++;
            var botA = new HuntTargetBotStrategy(new Random(1));
            var botB = new HuntTargetBotStrategy(new Random(2));

            for (int step = 0; step < 4000 && (duel.A.View.Phase != MatchPhase.Finished || duel.B.View.Phase != MatchPhase.Finished); step++)
            {
                if (duel.A.View.Phase == MatchPhase.Battle && duel.A.View.IsMyTurn)
                {
                    await duel.A.FireAsync(botA.ChooseTarget(duel.A.View.EnemyGrid));
                }
                else if (duel.B.View.Phase == MatchPhase.Battle && duel.B.View.IsMyTurn)
                {
                    await duel.B.FireAsync(botB.ChooseTarget(duel.B.View.EnemyGrid));
                }
                else
                {
                    await Task.Delay(2);
                }
            }

            await Wait.UntilAsync(() => duel.A.View.Phase == MatchPhase.Finished && duel.B.View.Phase == MatchPhase.Finished);

            Assert.NotEqual(duel.A.View.Result, duel.B.View.Result);
            OnlineMatchSession winner = duel.A.View.Result == MatchResult.Won ? duel.A : duel.B;
            Assert.Equal(5, winner.View.EnemyGrid.SunkShips.Count);
            Assert.Equal(MatchEndReason.FleetDestroyed, duel.A.View.EndReason);

            // Both players saw the same shots from opposite sides.
            Assert.Equal(duel.A.View.EnemyGrid.ShotsFired, duel.B.View.MyGrid.ShotsFired);
            Assert.Equal(duel.B.View.EnemyGrid.ShotsFired, duel.A.View.MyGrid.ShotsFired);
            Assert.Equal(duel.A.View.ShotsFired + duel.B.View.ShotsFired, eventsA);
            Assert.Equal(eventsA, eventsB);
            duel.A.Dispose();
            duel.B.Dispose();
        }

        [Fact]
        public async Task LostFireResponse_IsRetriedSafely_AndFiresOnlyOnce()
        {
            Duel duel = await Duel.OpenAsync();
            await duel.StartBattleAsync();
            OnlineMatchSession shooter = duel.Shooter;
            InProcessGateway gateway = shooter == duel.A ? duel.GatewayA : duel.GatewayB;
            gateway.DropNextFireResponse = true;

            Assert.True(await shooter.FireAsync(new Coord(0, 0)));

            Assert.Equal(2, gateway.FireCalls);            // the retry happened
            Assert.Equal(1, shooter.View.ShotsFired);       // but only one shot exists
            MatchResponse server = await duel.Harness.Service.GetMatchViewAsync(
                shooter == duel.A ? MatchHarness.Alice : MatchHarness.Bob, MatchHarness.Lobby);
            Assert.Single(server.View.Shots);
            duel.A.Dispose();
            duel.B.Dispose();
        }

        [Fact]
        public async Task NetworkOutage_ShowsReconnecting_ThenRecovers()
        {
            Duel duel = await Duel.OpenAsync();
            duel.GatewayB.FailNextCalls = 6;

            await Wait.UntilAsync(() => duel.B.View.IsReconnecting);
            await Wait.UntilAsync(() => !duel.B.View.IsReconnecting);
            duel.A.Dispose();
            duel.B.Dispose();
        }

        [Fact]
        public async Task OpponentsShots_ArriveThroughPolling()
        {
            Duel duel = await Duel.OpenAsync();
            await duel.StartBattleAsync();
            OnlineMatchSession shooter = duel.Shooter;
            OnlineMatchSession other = shooter == duel.A ? duel.B : duel.A;

            int events = 0;
            other.ShotResolved += _ => events++;
            // Shoot until a miss so the turn passes (a hit keeps the turn).
            for (int x = 0; x < 10 && shooter.View.IsMyTurn; x++)
            {
                await shooter.FireAsync(new Coord(x, 0));
            }

            await Wait.UntilAsync(() => events == shooter.View.ShotsFired);
            Assert.True(events > 0);
            duel.A.Dispose();
            duel.B.Dispose();
        }

        [Fact]
        public async Task Resume_RebuildsTheBoardsSilently()
        {
            Duel duel = await Duel.OpenAsync();
            await duel.StartBattleAsync();
            OnlineMatchSession shooter = duel.Shooter;
            for (int x = 0; x < 10 && shooter.View.IsMyTurn; x++)
            {
                await shooter.FireAsync(new Coord(x, 0));
            }

            string player = shooter == duel.A ? MatchHarness.Alice : MatchHarness.Bob;
            var resumed = await OnlineMatchSession.ResumeAsync(new InProcessGateway(duel.Harness.Service, player), MatchHarness.Lobby, Rules, "?", Wait.Tick, 5, 1);

            Assert.NotNull(resumed);
            Assert.Equal(MatchPhase.Battle, resumed.View.Phase);
            Assert.Equal(5, resumed.View.MyFleet.Count);
            Assert.Equal(shooter.View.ShotsFired, resumed.View.ShotsFired);
            for (int x = 0; x < 10; x++)
            {
                Assert.Equal(shooter.View.EnemyGrid[new Coord(x, 0)], resumed.View.EnemyGrid[new Coord(x, 0)]);
            }

            resumed.Dispose();
            duel.A.Dispose();
            duel.B.Dispose();
        }

        [Fact]
        public async Task Resume_OfAnUnknownMatch_ReturnsNull()
        {
            var h = new MatchHarness();
            Assert.Null(await OnlineMatchSession.ResumeAsync(new InProcessGateway(h.Service, MatchHarness.Alice), "ghost", Rules, "?", Wait.Tick, 5, 1));
        }

        [Fact]
        public async Task ExpiredTurn_IsPickedUpByPolling()
        {
            Duel duel = await Duel.OpenAsync();
            await duel.StartBattleAsync();
            OnlineMatchSession idle = duel.Shooter;
            OnlineMatchSession waiting = idle == duel.A ? duel.B : duel.A;

            duel.Harness.Clock.Advance(MatchService.TurnSeconds + 1);

            await Wait.UntilAsync(() => waiting.View.IsMyTurn && !idle.View.IsMyTurn);
            duel.A.Dispose();
            duel.B.Dispose();
        }

        [Fact]
        public async Task Forfeit_EndsTheMatchForBoth()
        {
            Duel duel = await Duel.OpenAsync();
            await duel.StartBattleAsync();

            await duel.A.ForfeitAsync();
            await Wait.UntilAsync(() => duel.B.View.Phase == MatchPhase.Finished);

            Assert.Equal(MatchResult.Lost, duel.A.View.Result);
            Assert.Equal(MatchResult.Won, duel.B.View.Result);
            Assert.Equal(MatchEndReason.Forfeit, duel.B.View.EndReason);
            duel.A.Dispose();
            duel.B.Dispose();
        }

        [Fact]
        public async Task FiringOutOfTurn_IsRefusedLocally()
        {
            Duel duel = await Duel.OpenAsync();
            await duel.StartBattleAsync();
            OnlineMatchSession idle = duel.Shooter == duel.A ? duel.B : duel.A;

            Assert.False(await idle.FireAsync(new Coord(0, 0)));
            duel.A.Dispose();
            duel.B.Dispose();
        }
    }
}
