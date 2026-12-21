using System;
using CatQuarium.Core.Net;
using Epic.OnlineServices;
using Epic.OnlineServices.Connect;
using PlayEveryWare.EpicOnlineServices;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CatQuarium.Core.Online
{
    /// <summary>
    /// Starts EOS and signs the player in to EOS Connect, through Steam or with a device id. EOS only starts when
    /// first asked, so the Editor's local play never needs its config.
    /// </summary>
    public static class EosLogin
    {
        // The identity EOS expects on a Steam web API ticket.
        private const string SteamIdentity = "epiconlineservices";
        private const string FallbackName = "Cat";
        // EOS display names are at most 32 characters.
        private const int MaxNameLength = 32;

        private static bool _busy;

        /// The signed-in EOS user, or null.
        public static ProductUserId LocalUserId =>
            Platform?.GetConnectInterface()?.GetLoggedInUserByIndex(0);

        private static Epic.OnlineServices.Platform.PlatformInterface Platform =>
            EOSManager.Instance?.GetEOSPlatformInterface();

        /// <summary>
        /// Signs in, unless already signed in, then calls back with success or a message for the player.
        /// </summary>
        public static void Login(EosLoginMode mode, Action<bool, string> done)
        {
            if (_busy)
            {
                done(false, "Already signing in.");
                return;
            }

            if (!TryStartPlatform())
            {
                done(false, "Online play could not start.");
                return;
            }

            if (LocalUserId != null)
            {
                done(true, null);
                return;
            }

            _busy = true;
            Action<bool, string> finish = (ok, message) =>
            {
                _busy = false;
                done(ok, message);
            };

            if (mode == EosLoginMode.DeviceOnly || !SteamPlatform.IsRunning)
            {
                if (mode == EosLoginMode.SteamOnly)
                {
                    finish(false, "Steam must be running to play online.");
                    return;
                }

                LoginWithDevice(finish);
                return;
            }

            LoginWithSteam(ok =>
            {
                if (ok)
                {
                    finish(true, null);
                }
                else if (mode == EosLoginMode.SteamThenDevice)
                {
                    LoginWithDevice(finish);
                }
                else
                {
                    finish(false, "Could not sign in with Steam.");
                }
            });
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _busy = false;
        }

        private static bool TryStartPlatform()
        {
            if (Platform != null) return true;

            // EOSManager starts EOS from its config in StreamingAssets/EOS as it wakes.
            GameObject manager = new GameObject(nameof(EOSManager));
            Object.DontDestroyOnLoad(manager);
            manager.AddComponent<EOSManager>();
            if (Platform != null) return true;

            Debug.LogError("EOS did not start. Set it up under EOS Plugin > EOS Configuration.");
            Object.Destroy(manager);
            return false;
        }

        private static void LoginWithSteam(Action<bool> done)
        {
            SteamPlatform.RequestWebApiTicket(SteamIdentity, ticket =>
            {
                if (ticket == null)
                {
                    done(false);
                    return;
                }

                EOSManager.Instance.StartConnectLoginWithOptions(ExternalCredentialType.SteamSessionTicket, ticket,
                    DisplayName(), (Epic.OnlineServices.Connect.LoginCallbackInfo info) =>
                        Finish(info, "Steam", (ok, _) => done(ok)));
            });
        }

        private static void LoginWithDevice(Action<bool, string> done)
        {
            CreateDeviceIdOptions options = new CreateDeviceIdOptions { DeviceModel = SystemInfo.deviceModel };
            Platform.GetConnectInterface().CreateDeviceId(ref options, null, (ref CreateDeviceIdCallbackInfo created) =>
            {
                // A device id made on an earlier run is reused.
                if (created.ResultCode != Result.Success && created.ResultCode != Result.DuplicateNotAllowed)
                {
                    Debug.LogWarning($"EOS could not create a device id: {created.ResultCode}");
                    done(false, "Could not sign in to online play.");
                    return;
                }

                EOSManager.Instance.StartConnectLoginWithDeviceToken(DisplayName(),
                    (Epic.OnlineServices.Connect.LoginCallbackInfo info) => Finish(info, "device id", done));
            });
        }

        // A first sign-in is answered with a token to create the EOS user from.
        private static void Finish(Epic.OnlineServices.Connect.LoginCallbackInfo info, string method,
            Action<bool, string> done)
        {
            if (info.ResultCode == Result.Success)
            {
                done(true, null);
                return;
            }

            if (info.ResultCode != Result.InvalidUser || info.ContinuanceToken == null)
            {
                Debug.LogWarning($"EOS sign-in with {method} failed: {info.ResultCode}");
                done(false, "Could not sign in to online play.");
                return;
            }

            EOSManager.Instance.CreateConnectUserWithContinuanceToken(info.ContinuanceToken,
                (CreateUserCallbackInfo created) =>
                {
                    if (created.ResultCode != Result.Success)
                    {
                        Debug.LogWarning($"EOS could not create a user with {method}: {created.ResultCode}");
                    }

                    done(created.ResultCode == Result.Success, created.ResultCode == Result.Success
                        ? null
                        : "Could not create an online profile.");
                });
        }

        private static string DisplayName()
        {
            string name = SteamPlatform.PersonaName;
            if (string.IsNullOrWhiteSpace(name)) return FallbackName;

            return name.Length > MaxNameLength ? name.Substring(0, MaxNameLength) : name;
        }
    }
}
