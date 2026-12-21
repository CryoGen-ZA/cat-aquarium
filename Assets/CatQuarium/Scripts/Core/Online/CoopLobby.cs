using System;
using Epic.OnlineServices;
using Epic.OnlineServices.Lobby;
using PlayEveryWare.EpicOnlineServices;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using Random = System.Random;

namespace CatQuarium.Core.Online
{
    /// <summary>
    /// The EOS lobby of the online game this player is in. Its id is the game's <see cref="JoinCode"/>, its owner is
    /// the host, and it tells friends on Steam how to join. Sign in with <see cref="EosLogin"/> first.
    /// </summary>
    // Statics are reset by hand on entering Play Mode.
    [NoAutoStaticsCleanup]
    public static class CoopLobby
    {
        // Codes are random, so a clash with a lobby already open is rare; this many tries is plenty.
        private const int CreateAttempts = 3;

        private static readonly Random Codes = new Random();
        private static ulong _statusHandle = Common.INVALID_NOTIFICATIONID;
        private static ProductUserId _owner;

        /// The game's join code, or null when not in a lobby.
        public static string Code { get; private set; }

        public static bool IsHost { get; private set; }

        /// A player joined the lobby. Raised on every member.
        public static event Action<ProductUserId> MemberJoined;

        /// <summary>
        /// The lobby went away under this player: the host closed it or left, or this player was removed.
        /// </summary>
        public static event Action Lost;

        private static LobbyInterface Lobbies => EOSManager.Instance?.GetEOSPlatformInterface()?.GetLobbyInterface();

        /// Opens a lobby with a fresh code and shows it on Steam, then calls back with success or a message.
        public static void Host(uint maxMembers, LobbyPermissionLevel permission, string bucket,
            Action<bool, string> done)
        {
            Leave();
            Create(maxMembers, permission, bucket, CreateAttempts, done);
        }

        /// <summary>
        /// Joins the lobby with the code, then calls back with the host's Product User Id, or null and a message.
        /// </summary>
        public static void Join(string code, Action<string, string> done)
        {
            Leave();
            JoinLobbyByIdOptions options = new JoinLobbyByIdOptions
            {
                LobbyId = code, LocalUserId = EosLogin.LocalUserId, PresenceEnabled = false
            };
            Lobbies.JoinLobbyById(ref options, null, (ref JoinLobbyByIdCallbackInfo info) =>
            {
                if (info.ResultCode != Result.Success)
                {
                    Debug.LogWarning($"Could not join lobby {code}: {info.ResultCode}");
                    done(null, info.ResultCode == Result.NotFound
                        ? "No game has that code."
                        : info.ResultCode == Result.LobbyTooManyPlayers ? "That game is full." : "Could not join.");
                    return;
                }

                Enter(code, false);
                if (_owner == null)
                {
                    Leave();
                    done(null, "Could not find the host.");
                    return;
                }

                done(_owner.ToString(), null);
            });
        }

        /// Leaves the lobby, closing it if this player hosts it, and clears the Steam presence.
        public static void Leave()
        {
            if (Code == null) return;

            LobbyInterface lobbies = Lobbies;
            if (lobbies != null)
            {
                lobbies.RemoveNotifyLobbyMemberStatusReceived(_statusHandle);
                string code = Code;
                if (IsHost)
                {
                    DestroyLobbyOptions destroy = new DestroyLobbyOptions
                    {
                        LobbyId = code, LocalUserId = EosLogin.LocalUserId
                    };
                    lobbies.DestroyLobby(ref destroy, null,
                        (ref DestroyLobbyCallbackInfo info) => Report(info.ResultCode, "close", code));
                }
                else
                {
                    LeaveLobbyOptions leave = new LeaveLobbyOptions
                    {
                        LobbyId = code, LocalUserId = EosLogin.LocalUserId
                    };
                    lobbies.LeaveLobby(ref leave, null,
                        (ref LeaveLobbyCallbackInfo info) => Report(info.ResultCode, "leave", code));
                }
            }

            SteamPlatform.ClearPresence();
            _statusHandle = Common.INVALID_NOTIFICATIONID;
            _owner = null;
            Code = null;
            IsHost = false;
        }

        /// Whether a player is in this player's lobby. Called when a peer asks to connect, so it may look it up.
        public static bool IsMember(ProductUserId player)
        {
            if (Code == null || player == null) return false;

            CopyLobbyDetailsHandleOptions options = new CopyLobbyDetailsHandleOptions
            {
                LobbyId = Code, LocalUserId = EosLogin.LocalUserId
            };
            if (Lobbies.CopyLobbyDetailsHandle(ref options, out LobbyDetails details) != Result.Success) return false;

            try
            {
                LobbyDetailsGetMemberCountOptions count = new LobbyDetailsGetMemberCountOptions();
                uint members = details.GetMemberCount(ref count);
                for (uint i = 0; i < members; i++)
                {
                    LobbyDetailsGetMemberByIndexOptions member = new LobbyDetailsGetMemberByIndexOptions
                    {
                        MemberIndex = i
                    };
                    if (details.GetMemberByIndex(ref member) == player) return true;
                }

                return false;
            }
            finally
            {
                details.Release();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            MemberJoined = null;
            Lost = null;
            Code = null;
            IsHost = false;
            _owner = null;
            _statusHandle = Common.INVALID_NOTIFICATIONID;
        }

        private static void Create(uint maxMembers, LobbyPermissionLevel permission, string bucket, int attempts,
            Action<bool, string> done)
        {
            string code = JoinCode.Generate(Codes);
            CreateLobbyOptions options = new CreateLobbyOptions
            {
                LobbyId = code,
                LocalUserId = EosLogin.LocalUserId,
                MaxLobbyMembers = maxMembers,
                PermissionLevel = permission,
                BucketId = bucket,
                // Steam carries presence and invites, and EOS presence needs Epic accounts.
                PresenceEnabled = false,
                AllowInvites = true,
                EnableJoinById = true,
                // The host's machine runs the game, so the lobby ends with it.
                DisableHostMigration = true
            };
            Lobbies.CreateLobby(ref options, null, (ref CreateLobbyCallbackInfo info) =>
            {
                if (info.ResultCode == Result.LobbyLobbyAlreadyExists && attempts > 1)
                {
                    Create(maxMembers, permission, bucket, attempts - 1, done);
                    return;
                }

                if (info.ResultCode != Result.Success)
                {
                    Debug.LogWarning($"Could not open a lobby: {info.ResultCode}");
                    done(false, "Could not open the game to friends.");
                    return;
                }

                Enter(code, true);
                SteamPlatform.SetJoinPresence(code);
                done(true, null);
            });
        }

        private static void Enter(string code, bool host)
        {
            Code = code;
            IsHost = host;
            _owner = FindOwner(code);
            AddNotifyLobbyMemberStatusReceivedOptions options = new AddNotifyLobbyMemberStatusReceivedOptions();
            _statusHandle = Lobbies.AddNotifyLobbyMemberStatusReceived(ref options, null, OnMemberStatus);
            if (!host)
            {
                SteamPlatform.SetJoinPresence(code);
            }
        }

        private static ProductUserId FindOwner(string code)
        {
            CopyLobbyDetailsHandleOptions options = new CopyLobbyDetailsHandleOptions
            {
                LobbyId = code, LocalUserId = EosLogin.LocalUserId
            };
            if (Lobbies.CopyLobbyDetailsHandle(ref options, out LobbyDetails details) != Result.Success) return null;

            LobbyDetailsGetLobbyOwnerOptions owner = new LobbyDetailsGetLobbyOwnerOptions();
            ProductUserId found = details.GetLobbyOwner(ref owner);
            details.Release();
            return found;
        }

        private static void OnMemberStatus(ref LobbyMemberStatusReceivedCallbackInfo info)
        {
            if (Code == null || (string)info.LobbyId != Code) return;

            ProductUserId target = info.TargetUserId;
            LobbyMemberStatus status = info.CurrentStatus;
            if (status == LobbyMemberStatus.Joined)
            {
                MemberJoined?.Invoke(target);
                return;
            }

            bool closed = status == LobbyMemberStatus.Closed;
            bool removedMe = status == LobbyMemberStatus.Kicked && target == EosLogin.LocalUserId;
            bool hostGone = !IsHost && target == _owner
                && (status == LobbyMemberStatus.Left || status == LobbyMemberStatus.Disconnected);
            if (!closed && !removedMe && !hostGone) return;

            // The lobby is gone, so there is nothing to leave on EOS.
            Lobbies.RemoveNotifyLobbyMemberStatusReceived(_statusHandle);
            _statusHandle = Common.INVALID_NOTIFICATIONID;
            SteamPlatform.ClearPresence();
            Code = null;
            IsHost = false;
            _owner = null;
            Lost?.Invoke();
        }

        private static void Report(Result result, string action, string code)
        {
            if (result != Result.Success)
            {
                Debug.LogWarning($"Could not {action} lobby {code}: {result}");
            }
        }
    }
}
