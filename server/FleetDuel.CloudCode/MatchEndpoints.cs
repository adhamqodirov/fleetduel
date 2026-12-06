using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FleetDuel.CloudCode.Matches;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;

namespace FleetDuel.CloudCode
{
    /// <summary>
    /// The functions the game client calls. Each one is a thin adapter: it builds a <see cref="MatchService"/> for the
    /// call's execution context and returns its <see cref="MatchResponse"/> (errors are data, not exceptions).
    /// </summary>
    public sealed class MatchEndpoints
    {
        private static readonly IClock Clock = new SystemClock();
        private static readonly IRandomSource Random = new SystemRandomSource();

        private readonly IGameApiClient _api;

        public MatchEndpoints(IGameApiClient api)
        {
            _api = api;
        }

        [CloudCodeFunction("CreateMatch")]
        public Task<MatchResponse> CreateMatch(IExecutionContext context, string lobbyId, string playerName) =>
            Run(() => Service(context).CreateMatchAsync(context.PlayerId, lobbyId, playerName));

        [CloudCodeFunction("SubmitFleet")]
        public Task<MatchResponse> SubmitFleet(IExecutionContext context, string matchId, List<ShipDto> ships) =>
            Run(() => Service(context).SubmitFleetAsync(context.PlayerId, matchId, ships));

        [CloudCodeFunction("Fire")]
        public Task<MatchResponse> Fire(IExecutionContext context, string matchId, int x, int y, string clientShotId) =>
            Run(() => Service(context).FireAsync(context.PlayerId, matchId, x, y, clientShotId));

        [CloudCodeFunction("GetMatchView")]
        public Task<MatchResponse> GetMatchView(IExecutionContext context, string matchId) =>
            Run(() => Service(context).GetMatchViewAsync(context.PlayerId, matchId));

        [CloudCodeFunction("ClaimTimeout")]
        public Task<MatchResponse> ClaimTimeout(IExecutionContext context, string matchId) =>
            Run(() => Service(context).ClaimTimeoutAsync(context.PlayerId, matchId));

        [CloudCodeFunction("Forfeit")]
        public Task<MatchResponse> Forfeit(IExecutionContext context, string matchId) =>
            Run(() => Service(context).ForfeitAsync(context.PlayerId, matchId));

        private MatchService Service(IExecutionContext context) =>
            new MatchService(new CloudSaveMatchStore(_api, context), new LobbyDirectory(_api, context), Clock, Random);

        private static async Task<MatchResponse> Run(Func<Task<MatchResponse>> action)
        {
            try
            {
                return await action();
            }
            catch (Exception exception)
            {
                return new MatchResponse
                {
                    Error = MatchErrors.Unavailable,
                    Detail = exception.GetType().Name + ": " + exception.Message
                };
            }
        }
    }
}
