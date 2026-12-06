using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FleetDuel.Application
{
    /// <summary>
    /// The client's door to the authoritative server. Implementations throw <see cref="GatewayException"/> when the
    /// service cannot be reached (network, auth, outage); game-rule problems come back as <see cref="OnlineMatchResponse.Error"/>.
    /// </summary>
    public interface IMatchGateway
    {
        Task<OnlineMatchResponse> CreateMatchAsync(string lobbyId, string playerName);
        Task<OnlineMatchResponse> SubmitFleetAsync(string matchId, List<OnlineShip> ships);
        Task<OnlineMatchResponse> FireAsync(string matchId, int x, int y, string clientShotId);
        Task<OnlineMatchResponse> GetMatchViewAsync(string matchId);
        Task<OnlineMatchResponse> ClaimTimeoutAsync(string matchId);
        Task<OnlineMatchResponse> ForfeitAsync(string matchId);
    }

    public sealed class GatewayException : Exception
    {
        public GatewayException(string message, Exception inner = null)
            : base(message, inner)
        {
        }
    }
}
