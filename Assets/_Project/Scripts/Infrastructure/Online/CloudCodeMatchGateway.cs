using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FleetDuel.Application;
using Unity.Services.CloudCode;

namespace FleetDuel.Infrastructure
{
    /// <summary>
    /// <see cref="IMatchGateway"/> over Unity Cloud Code: each call invokes one function of the deployed
    /// <c>FleetDuel</c> module. Any transport/service failure is reported as a <see cref="GatewayException"/> so the
    /// session can retry; game-rule rejections come back inside the response.
    /// </summary>
    public sealed class CloudCodeMatchGateway : IMatchGateway
    {
        public const string ModuleName = "SeaBattle";

        public Task<OnlineMatchResponse> CreateMatchAsync(string lobbyId, string playerName) =>
            Call("CreateMatch", new Dictionary<string, object> { ["lobbyId"] = lobbyId, ["playerName"] = playerName ?? string.Empty });

        public Task<OnlineMatchResponse> SubmitFleetAsync(string matchId, List<OnlineShip> ships) =>
            Call("SubmitFleet", new Dictionary<string, object> { ["matchId"] = matchId, ["ships"] = ships });

        public Task<OnlineMatchResponse> FireAsync(string matchId, int x, int y, string clientShotId) =>
            Call("Fire", new Dictionary<string, object> { ["matchId"] = matchId, ["x"] = x, ["y"] = y, ["clientShotId"] = clientShotId });

        public Task<OnlineMatchResponse> GetMatchViewAsync(string matchId) =>
            Call("GetMatchView", new Dictionary<string, object> { ["matchId"] = matchId });

        public Task<OnlineMatchResponse> ClaimTimeoutAsync(string matchId) =>
            Call("ClaimTimeout", new Dictionary<string, object> { ["matchId"] = matchId });

        public Task<OnlineMatchResponse> ForfeitAsync(string matchId) =>
            Call("Forfeit", new Dictionary<string, object> { ["matchId"] = matchId });

        /// <summary>The spike endpoint: proves sign-in, deployment and the shared Core on the server.</summary>
        public async Task<string> PingAsync()
        {
            try
            {
                return await CloudCodeService.Instance.CallModuleEndpointAsync(ModuleName, "Ping", new Dictionary<string, object>());
            }
            catch (Exception exception)
            {
                throw new GatewayException(exception.Message, exception);
            }
        }

        private static async Task<OnlineMatchResponse> Call(string function, Dictionary<string, object> args)
        {
            try
            {
                return await CloudCodeService.Instance.CallModuleEndpointAsync<OnlineMatchResponse>(ModuleName, function, args);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                throw new GatewayException(exception.Message, exception);
            }
        }
    }
}
