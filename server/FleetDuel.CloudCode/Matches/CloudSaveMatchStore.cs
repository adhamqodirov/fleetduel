using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Unity.Services.CloudCode.Apis;
using Unity.Services.CloudCode.Core;
using Unity.Services.CloudCode.Shared;
using Unity.Services.CloudSave.Model;

namespace FleetDuel.CloudCode.Matches
{
    /// <summary>
    /// Stores a match as one <em>private custom item</em> in Cloud Save (customId = match id). Private custom data is
    /// readable and writable only from server code, so clients can never read the opponent's fleet. The item's write
    /// lock gives optimistic concurrency.
    /// </summary>
    public sealed class CloudSaveMatchStore : IMatchStore
    {
        private const string Key = "state";

        private readonly IGameApiClient _api;
        private readonly IExecutionContext _context;

        public CloudSaveMatchStore(IGameApiClient api, IExecutionContext context)
        {
            _api = api;
            _context = context;
        }

        public async Task<LoadedMatch> LoadAsync(string matchId)
        {
            try
            {
                var response = await _api.CloudSaveData.GetPrivateCustomItemsAsync(
                    _context, _context.ServiceToken, _context.ProjectId, matchId, new List<string> { Key }, null);
                Item item = response.Data?.Results?.FirstOrDefault(i => i.Key == Key);
                if (item == null)
                {
                    return null;
                }

                string json = item.Value as string ?? JsonConvert.SerializeObject(item.Value);
                var state = JsonConvert.DeserializeObject<MatchState>(json);
                return new LoadedMatch(state, item.WriteLock);
            }
            catch (ApiException exception) when (IsStatus(exception, HttpStatusCode.NotFound))
            {
                return null;
            }
        }

        public async Task<bool> SaveAsync(MatchState state, string concurrencyToken)
        {
            string json = JsonConvert.SerializeObject(state);
            // An empty write lock means "only if the item does not exist yet".
            var body = new SetItemBody(Key, json, concurrencyToken ?? string.Empty);
            try
            {
                await _api.CloudSaveData.SetPrivateCustomItemAsync(_context, _context.ServiceToken, _context.ProjectId, state.Id, body);
                return true;
            }
            catch (ApiException exception) when (IsStatus(exception, HttpStatusCode.Conflict) || IsStatus(exception, HttpStatusCode.PreconditionFailed))
            {
                return false;
            }
        }

        private static bool IsStatus(ApiException exception, HttpStatusCode status) =>
            exception.Response != null && exception.Response.StatusCode == status;
    }
}
