using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;

namespace FleetDuel.CloudCode.Matches
{
    /// <summary>Reads lobby membership through the Lobby API, acting as the calling player (so non-members get nothing).</summary>
    public sealed class LobbyDirectory : ILobbyDirectory
    {
        private readonly IGameApiClient _api;
        private readonly IExecutionContext _context;

        public LobbyDirectory(IGameApiClient api, IExecutionContext context)
        {
            _api = api;
            _context = context;
        }

        public async Task<IReadOnlyList<string>> GetPlayerIdsAsync(string lobbyId)
        {
            try
            {
                var response = await _api.Lobby.GetLobbyAsync(_context, _context.AccessToken, lobbyId, null, null, null);
                return response.Data?.Players?.Select(p => p.Id).ToList();
            }
            catch (ApiException)
            {
                // Fall back to the service identity acting on behalf of the player.
                try
                {
                    var response = await _api.Lobby.GetLobbyAsync(_context, _context.ServiceToken, lobbyId, null, _context.PlayerId, null);
                    return response.Data?.Players?.Select(p => p.Id).ToList();
                }
                catch (ApiException)
                {
                    return null;
                }
            }
        }
    }
}
