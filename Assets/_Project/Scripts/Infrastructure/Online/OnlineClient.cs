using System;
using System.Threading;
using System.Threading.Tasks;
using FleetDuel.Application;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;
using UnityEngine;

namespace FleetDuel.Infrastructure
{
    /// <summary>Why joining a friend's room failed.</summary>
    public enum JoinFailure
    {
        InvalidCode,
        RoomFull,
        Unavailable
    }

    public sealed class JoinRoomException : Exception
    {
        public JoinRoomException(JoinFailure failure, Exception inner = null)
            : base(failure.ToString(), inner)
        {
            Failure = failure;
        }

        public JoinFailure Failure { get; }
    }

    /// <summary>A private room created for a friend.</summary>
    public sealed class RoomInfo
    {
        public RoomInfo(string lobbyId, string code)
        {
            LobbyId = lobbyId;
            Code = code;
        }

        public string LobbyId { get; }
        public string Code { get; }
    }

    /// <summary>
    /// Everything that talks to Unity Gaming Services besides match moves: initialisation, anonymous sign-in and
    /// Lobby-based pairing (quick match and private rooms). Failures surface as exceptions the UI turns into a
    /// friendly message; nothing here blocks the main thread.
    /// </summary>
    public sealed class OnlineClient
    {
        private const string ActiveMatchKey = "fleetduel.activeMatch";
        private const string LobbyName = "Sea Battle";
        private const int HeartbeatSeconds = 15;
        private const int PollMs = 1500;

        private Task<bool> _ready;

        public OnlineClient()
        {
            Gateway = new CloudCodeMatchGateway();
        }

        public CloudCodeMatchGateway Gateway { get; }

        public string LastError { get; private set; }

        public string PlayerId => AuthenticationService.Instance.IsSignedIn ? AuthenticationService.Instance.PlayerId : null;

        /// <summary>The match to offer on the main menu ("resume"), or null.</summary>
        public string ActiveMatchId
        {
            get => PlayerPrefs.GetString(ActiveMatchKey, string.Empty) is string id && id.Length > 0 ? id : null;
            set
            {
                if (string.IsNullOrEmpty(value))
                {
                    PlayerPrefs.DeleteKey(ActiveMatchKey);
                }
                else
                {
                    PlayerPrefs.SetString(ActiveMatchKey, value);
                }

                PlayerPrefs.Save();
            }
        }

        /// <summary>Initialises UGS and signs in anonymously (once; failures are retried on the next call).</summary>
        public Task<bool> EnsureReadyAsync()
        {
            if (_ready == null || _ready.IsCompleted && !_ready.Result)
            {
                _ready = InitializeAsync();
            }

            return _ready;
        }

        private async Task<bool> InitializeAsync()
        {
            try
            {
                if (UnityServices.State != ServicesInitializationState.Initialized)
                {
                    await UnityServices.InitializeAsync();
                }

                if (!AuthenticationService.Instance.IsSignedIn)
                {
                    await AuthenticationService.Instance.SignInAnonymouslyAsync();
                }

                LastError = null;
                return true;
            }
            catch (Exception exception)
            {
                LastError = exception.Message;
                Debug.LogWarning("[Online] Could not start online services: " + exception.Message);
                return false;
            }
        }

        // ---------- quick match ----------

        /// <summary>
        /// Finds an opponent: join an open lobby, or open one and wait. Returns the id of a lobby with two players,
        /// or null when cancelled. Throws on service failure.
        /// </summary>
        public async Task<string> QuickMatchAsync(CancellationToken token)
        {
            string joined = await TryQuickJoinAsync();
            if (joined != null)
            {
                return joined;
            }

            string lobbyId = null;
            try
            {
                var random = new System.Random();
                while (!token.IsCancellationRequested)
                {
                    Lobby lobby = await LobbyService.Instance.CreateLobbyAsync(LobbyName, 2, new CreateLobbyOptions { IsPrivate = false });
                    lobbyId = lobby.Id;

                    // Two players who search at the same instant both end up hosting. After a random wait one of them
                    // closes its lobby and joins the other's, which breaks the tie.
                    DateTime rejoinAt = DateTime.UtcNow.AddSeconds(5 + random.NextDouble() * 5);
                    DateTime nextHeartbeat = DateTime.UtcNow.AddSeconds(HeartbeatSeconds);

                    while (!token.IsCancellationRequested)
                    {
                        await Task.Delay(PollMs, token);
                        lobby = await LobbyService.Instance.GetLobbyAsync(lobbyId);
                        if (lobby.Players.Count >= 2)
                        {
                            string ready = lobbyId;
                            lobbyId = null; // handed over, do not delete
                            return ready;
                        }

                        if (DateTime.UtcNow >= nextHeartbeat)
                        {
                            await LobbyService.Instance.SendHeartbeatPingAsync(lobbyId);
                            nextHeartbeat = DateTime.UtcNow.AddSeconds(HeartbeatSeconds);
                        }

                        if (DateTime.UtcNow >= rejoinAt)
                        {
                            await DeleteQuietlyAsync(lobbyId);
                            lobbyId = null;
                            joined = await TryQuickJoinAsync();
                            if (joined != null)
                            {
                                return joined;
                            }

                            break; // nobody found: open a fresh lobby
                        }
                    }
                }

                return null;
            }
            catch (OperationCanceledException)
            {
                return null;
            }
            finally
            {
                if (lobbyId != null)
                {
                    await DeleteQuietlyAsync(lobbyId);
                }
            }
        }

        private static async Task<string> TryQuickJoinAsync()
        {
            try
            {
                Lobby lobby = await LobbyService.Instance.QuickJoinLobbyAsync(new QuickJoinLobbyOptions());
                return lobby.Players.Count >= 2 ? lobby.Id : null;
            }
            catch (LobbyServiceException exception) when (exception.Reason == LobbyExceptionReason.NoOpenLobbies)
            {
                return null;
            }
        }

        // ---------- play with a friend ----------

        /// <summary>Opens a private room. Share <see cref="RoomInfo.Code"/>, then call <see cref="WaitForGuestAsync"/>.</summary>
        public async Task<RoomInfo> CreateRoomAsync()
        {
            Lobby lobby = await LobbyService.Instance.CreateLobbyAsync(LobbyName, 2, new CreateLobbyOptions { IsPrivate = true });
            return new RoomInfo(lobby.Id, lobby.LobbyCode);
        }

        /// <summary>Waits until a second player joins the room. Returns false when cancelled (the room is closed).</summary>
        public async Task<bool> WaitForGuestAsync(string lobbyId, CancellationToken token)
        {
            DateTime nextHeartbeat = DateTime.UtcNow.AddSeconds(HeartbeatSeconds);
            try
            {
                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(PollMs, token);
                    Lobby lobby = await LobbyService.Instance.GetLobbyAsync(lobbyId);
                    if (lobby.Players.Count >= 2)
                    {
                        return true;
                    }

                    if (DateTime.UtcNow >= nextHeartbeat)
                    {
                        await LobbyService.Instance.SendHeartbeatPingAsync(lobbyId);
                        nextHeartbeat = DateTime.UtcNow.AddSeconds(HeartbeatSeconds);
                    }
                }
            }
            catch (OperationCanceledException)
            {
                // fall through
            }

            await DeleteQuietlyAsync(lobbyId);
            return false;
        }

        /// <summary>Joins a friend's room by its code. Returns the lobby id.</summary>
        public async Task<string> JoinRoomAsync(string code)
        {
            string normalised = (code ?? string.Empty).Trim().ToUpperInvariant();
            if (normalised.Length == 0)
            {
                throw new JoinRoomException(JoinFailure.InvalidCode);
            }

            try
            {
                Lobby lobby = await LobbyService.Instance.JoinLobbyByCodeAsync(normalised);
                return lobby.Id;
            }
            catch (LobbyServiceException exception)
            {
                switch (exception.Reason)
                {
                    case LobbyExceptionReason.InvalidJoinCode:
                    case LobbyExceptionReason.LobbyNotFound:
                    case LobbyExceptionReason.ValidationError:
                        throw new JoinRoomException(JoinFailure.InvalidCode, exception);
                    case LobbyExceptionReason.LobbyFull:
                        throw new JoinRoomException(JoinFailure.RoomFull, exception);
                    default:
                        throw new JoinRoomException(JoinFailure.Unavailable, exception);
                }
            }
        }

        // ---------- cleanup ----------

        /// <summary>Closes the lobby after the match was created (the match no longer needs it). Hosts delete, guests leave.</summary>
        public async Task ReleaseLobbyAsync(string lobbyId)
        {
            if (string.IsNullOrEmpty(lobbyId))
            {
                return;
            }

            try
            {
                Lobby lobby = await LobbyService.Instance.GetLobbyAsync(lobbyId);
                if (lobby.HostId == PlayerId)
                {
                    await LobbyService.Instance.DeleteLobbyAsync(lobbyId);
                }
                else
                {
                    await LobbyService.Instance.RemovePlayerAsync(lobbyId, PlayerId);
                }
            }
            catch (Exception)
            {
                // Already gone or not ours: nothing to clean up.
            }
        }

        private static async Task DeleteQuietlyAsync(string lobbyId)
        {
            try
            {
                await LobbyService.Instance.DeleteLobbyAsync(lobbyId);
            }
            catch (Exception)
            {
                // Lobbies also expire on their own without heartbeats.
            }
        }
    }
}
