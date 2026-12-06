using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FleetDuel.Application;
using FleetDuel.CloudCode.Matches;
using Newtonsoft.Json;

namespace FleetDuel.CloudCode.Tests
{
    /// <summary>
    /// Client gateway wired straight to the server's <see cref="MatchService"/> for one player. Responses go through
    /// JSON so the wire contract between the two DTO families is exercised too. Failure injection simulates a flaky network.
    /// </summary>
    internal sealed class InProcessGateway : IMatchGateway
    {
        private readonly MatchService _service;
        private readonly string _player;

        public InProcessGateway(MatchService service, string player)
        {
            _service = service;
            _player = player;
        }

        /// <summary>Next N calls fail before reaching the server.</summary>
        public int FailNextCalls { get; set; }

        /// <summary>The next Fire is applied by the server but its answer is lost (the classic retry hazard).</summary>
        public bool DropNextFireResponse { get; set; }

        public int FireCalls { get; private set; }
        public int ViewCalls { get; private set; }

        public Task<OnlineMatchResponse> CreateMatchAsync(string lobbyId, string playerName) => Call(() => _service.CreateMatchAsync(_player, lobbyId, playerName));

        public Task<OnlineMatchResponse> SubmitFleetAsync(string matchId, List<OnlineShip> ships)
        {
            var server = JsonConvert.DeserializeObject<List<ShipDto>>(JsonConvert.SerializeObject(ships));
            return Call(() => _service.SubmitFleetAsync(_player, matchId, server));
        }

        public async Task<OnlineMatchResponse> FireAsync(string matchId, int x, int y, string clientShotId)
        {
            FireCalls++;
            OnlineMatchResponse response = await Call(() => _service.FireAsync(_player, matchId, x, y, clientShotId));
            if (DropNextFireResponse)
            {
                DropNextFireResponse = false;
                throw new GatewayException("response lost");
            }

            return response;
        }

        public Task<OnlineMatchResponse> GetMatchViewAsync(string matchId)
        {
            ViewCalls++;
            return Call(() => _service.GetMatchViewAsync(_player, matchId));
        }

        public Task<OnlineMatchResponse> ClaimTimeoutAsync(string matchId) => Call(() => _service.ClaimTimeoutAsync(_player, matchId));

        public Task<OnlineMatchResponse> ForfeitAsync(string matchId) => Call(() => _service.ForfeitAsync(_player, matchId));

        private async Task<OnlineMatchResponse> Call(Func<Task<MatchResponse>> action)
        {
            if (FailNextCalls > 0)
            {
                FailNextCalls--;
                throw new GatewayException("network down");
            }

            MatchResponse response = await action();
            return JsonConvert.DeserializeObject<OnlineMatchResponse>(JsonConvert.SerializeObject(response));
        }
    }

    internal static class Wait
    {
        public static Task Tick(int ms, CancellationToken token) => Task.Delay(ms, token);

        public static async Task UntilAsync(Func<bool> condition, int timeoutMs = 4000)
        {
            DateTime end = DateTime.UtcNow.AddMilliseconds(timeoutMs);
            while (!condition())
            {
                if (DateTime.UtcNow > end)
                {
                    throw new TimeoutException("Condition not met in time.");
                }

                await Task.Delay(5);
            }
        }
    }
}
