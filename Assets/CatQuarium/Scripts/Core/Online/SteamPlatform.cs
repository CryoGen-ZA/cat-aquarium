using System;
using Steamworks;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CatQuarium.Core.Online
{
    /// <summary>
    /// The game's link to the Steam client: who is playing, rich presence, invites and join requests. Steam runs
    /// only in builds; in the Editor, or when Steam is not running, <see cref="IsRunning"/> is false and every call
    /// does nothing.
    /// </summary>
    // Statics are reset by hand on entering Play Mode.
    [NoAutoStaticsCleanup]
    public static class SteamPlatform
    {
        // Steam answers within a second or two; past this the ticket is given up on.
        private const float TicketTimeout = 10f;

        private static Callback<GameRichPresenceJoinRequested_t> _joinRequested;
        private static Callback<GetTicketForWebApiResponse_t> _ticketReceived;
        private static Action<string> _ticketWaiter;
        private static HAuthTicket _ticket = HAuthTicket.Invalid;
        private static float _ticketDeadline;
        private static string _launchJoin;
        private static bool _initialised;

        /// <summary>
        /// A friend asked to join a game through Steam while this one was running, giving its join code.
        /// </summary>
        public static event Action<string> JoinRequested;

        public static bool IsRunning { get; private set; }

        /// The player's Steam name, or null without Steam.
        public static string PersonaName => IsRunning ? SteamFriends.GetPersonaName() : null;

        /// <summary>
        /// Connects to Steam. Safe to call more than once. A release build started outside Steam restarts through
        /// Steam and quits.
        /// </summary>
        public static void Initialise(uint appId)
        {
            if (_initialised) return;

            _initialised = true;
            if (JoinCode.TryParseConnect(System.Environment.GetCommandLineArgs(), out string code))
            {
                _launchJoin = code;
            }

#if !UNITY_EDITOR
            if (!Packsize.Test() || !DllCheck.Test())
            {
                Debug.LogError("Steamworks.NET does not match this platform's steam_api library.");
                return;
            }

            // The test app cannot be relaunched through Steam, and a development build runs from steam_appid.txt.
            if (appId != Core.Net.CoopSO.SpacewarAppId && !Debug.isDebugBuild
                && SteamAPI.RestartAppIfNecessary(new AppId_t(appId)))
            {
                Application.Quit();
                return;
            }

            if (!SteamAPI.Init())
            {
                Debug.LogWarning("Steam is not running, so online play signs in without it.");
                return;
            }

            IsRunning = true;
            _joinRequested = Callback<GameRichPresenceJoinRequested_t>.Create(OnJoinRequested);
            _ticketReceived = Callback<GetTicketForWebApiResponse_t>.Create(OnTicketReceived);
            GameObject runner = new GameObject(nameof(SteamPlatform)) { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(runner);
            runner.AddComponent<Runner>();
#endif
        }

        /// The join code Steam started the game with, once; false if there was none.
        public static bool TryTakeLaunchJoin(out string code)
        {
            code = _launchJoin;
            _launchJoin = null;
            return code != null;
        }

        /// <summary>
        /// Asks Steam for a session ticket for a web service, then calls back with it as hex, or null on failure.
        /// </summary>
        public static void RequestWebApiTicket(string identity, Action<string> done)
        {
            if (!IsRunning || _ticketWaiter != null)
            {
                done(null);
                return;
            }

            CancelTicket();
            _ticketWaiter = done;
            _ticketDeadline = Time.unscaledTime + TicketTimeout;
            _ticket = SteamUser.GetAuthTicketForWebApi(identity);
            if (_ticket == HAuthTicket.Invalid)
            {
                FinishTicket(null);
            }
        }

        /// Shows friends that this player is in a game they can join with the code.
        public static void SetJoinPresence(string code)
        {
            if (!IsRunning) return;

            SteamFriends.SetRichPresence("connect", JoinCode.ToConnectString(code));
            // Groups everyone in the game together in friends' lists.
            SteamFriends.SetRichPresence("steam_player_group", code);
        }

        public static void ClearPresence()
        {
            if (IsRunning)
            {
                SteamFriends.ClearRichPresence();
            }
        }

        /// Opens Steam's invite dialog for the game with the code. False without Steam.
        public static bool OpenInviteOverlay(string code)
        {
            if (!IsRunning) return false;

            SteamFriends.ActivateGameOverlayInviteDialogConnectString(JoinCode.ToConnectString(code));
            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            JoinRequested = null;
            _ticketWaiter = null;
            _launchJoin = null;
            _initialised = false;
        }

        private static void OnJoinRequested(GameRichPresenceJoinRequested_t request)
        {
            if (JoinCode.TryParseConnect(request.m_rgchConnect, out string code))
            {
                JoinRequested?.Invoke(code);
            }
        }

        private static void OnTicketReceived(GetTicketForWebApiResponse_t response)
        {
            if (response.m_hAuthTicket != _ticket || _ticketWaiter == null) return;

            string hex = response.m_eResult == EResult.k_EResultOK
                ? BitConverter.ToString(response.m_rgubTicket, 0, response.m_cubTicket).Replace("-", string.Empty)
                : null;
            if (hex == null)
            {
                Debug.LogWarning($"Steam did not give a session ticket: {response.m_eResult}");
            }

            FinishTicket(hex);
        }

        private static void FinishTicket(string hex)
        {
            Action<string> waiter = _ticketWaiter;
            _ticketWaiter = null;
            waiter?.Invoke(hex);
        }

        // A ticket is single use, and Steam keeps it valid until cancelled.
        private static void CancelTicket()
        {
            if (_ticket == HAuthTicket.Invalid) return;

            SteamUser.CancelAuthTicket(_ticket);
            _ticket = HAuthTicket.Invalid;
        }

        /// Pumps Steam's callbacks and shuts Steam down with the game.
        private class Runner : MonoBehaviour
        {
            private void Update()
            {
                SteamAPI.RunCallbacks();
                if (_ticketWaiter != null && Time.unscaledTime > _ticketDeadline)
                {
                    Debug.LogWarning("Steam did not answer the session ticket request.");
                    FinishTicket(null);
                }
            }

            private void OnApplicationQuit()
            {
                CancelTicket();
                _joinRequested?.Dispose();
                _ticketReceived?.Dispose();
                SteamAPI.Shutdown();
                IsRunning = false;
            }
        }
    }
}
