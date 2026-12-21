using System;
using System.Threading.Tasks;
using CatQuarium.Core.Net;
using Epic.OnlineServices;
using Epic.OnlineServices.Connect;
using PlayEveryWare.EpicOnlineServices;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CatQuarium.Core.Online
{
    /// <summary>
    /// Starts EOS and signs the player in to EOS Connect, through Steam or with a device id, and renews the sign-in
    /// before it runs out, about every hour. EOS only starts when first asked, so the Editor's local play never needs
    /// its config.
    /// </summary>
    // Statics are reset by hand on entering Play Mode.
    [NoAutoStaticsCleanup]
    public static class EosLogin
    {
        // The identity EOS expects on a Steam web API ticket.
        private const string SteamIdentity = "epiconlineservices";
        private const string FallbackName = "Cat";
        // EOS display names are at most 32 characters.
        private const int MaxNameLength = 32;
        // EOS warns about ten minutes before a sign-in runs out, which leaves room for every attempt.
        private const int RefreshAttempts = 3;
        private const int RefreshRetryMilliseconds = 60000;

        private enum Method
        {
            None,
            Steam,
            Device
        }

        private static bool _busy;
        private static bool _refreshing;
        private static Method _method;
        private static ulong _expiryHandle = Common.INVALID_NOTIFICATIONID;
        private static ulong _statusHandle = Common.INVALID_NOTIFICATIONID;

        /// Raised when the sign-in is lost, after every attempt to renew it failed. Online play has ended.
        public static event Action SignedOut;

        /// The signed-in EOS user, or null.
        public static ProductUserId LocalUserId => Connect?.GetLoggedInUserByIndex(0);

        private static ConnectInterface Connect =>
            EOSManager.Instance?.GetEOSPlatformInterface()?.GetConnectInterface();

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
            _refreshing = false;
            _method = Method.None;
            _expiryHandle = Common.INVALID_NOTIFICATIONID;
            _statusHandle = Common.INVALID_NOTIFICATIONID;
            SignedOut = null;
        }

        private static bool TryStartPlatform()
        {
            if (Connect == null)
            {
                // EOSManager starts EOS from its config in StreamingAssets/EOS as it wakes.
                GameObject manager = new GameObject(nameof(EOSManager));
                Object.DontDestroyOnLoad(manager);
                manager.AddComponent<EOSManager>();
                if (Connect == null)
                {
                    Debug.LogError("EOS did not start: check the product version and ids under "
                        + "EOS Plugin > EOS Configuration.");
                    Object.Destroy(manager);
                    return false;
                }
            }

            Watch();
            return true;
        }

        // Registered before the first sign-in, as EOS expects.
        private static void Watch()
        {
            if (_expiryHandle != Common.INVALID_NOTIFICATIONID) return;

            ConnectInterface connect = Connect;
            AddNotifyAuthExpirationOptions expiry = new AddNotifyAuthExpirationOptions();
            _expiryHandle = connect.AddNotifyAuthExpiration(ref expiry, null,
                (ref AuthExpirationCallbackInfo info) => Refresh());
            AddNotifyLoginStatusChangedOptions status = new AddNotifyLoginStatusChangedOptions();
            _statusHandle = connect.AddNotifyLoginStatusChanged(ref status, null,
                (ref LoginStatusChangedCallbackInfo info) =>
                {
                    if (info.PreviousStatus == LoginStatus.LoggedIn && info.CurrentStatus == LoginStatus.NotLoggedIn)
                    {
                        Debug.LogWarning("The EOS sign-in ran out.");
                        SignedOut?.Invoke();
                    }
                });
        }

        // Signs in again the same way, so the Product User Id stays the same.
        private static async void Refresh()
        {
            if (_refreshing || _method == Method.None) return;

            _refreshing = true;
            for (int attempt = 1; attempt <= RefreshAttempts; attempt++)
            {
                TaskCompletionSource<bool> signedIn = new TaskCompletionSource<bool>();
                if (_method == Method.Steam)
                {
                    LoginWithSteam(signedIn.SetResult);
                }
                else
                {
                    LoginWithDevice((ok, _) => signedIn.SetResult(ok));
                }

                if (await signedIn.Task)
                {
                    Debug.Log("Renewed the EOS sign-in.");
                    _refreshing = false;
                    return;
                }

                if (attempt == RefreshAttempts) break;

                // Real time: the pause menu can stop scaled time.
                await Task.Delay(RefreshRetryMilliseconds);
                await Awaitable.MainThreadAsync();
                // Signed out meanwhile, or the game reset on leaving Play Mode.
                if (!_refreshing || Connect == null) return;
            }

            Debug.LogWarning("Could not renew the EOS sign-in; online play ends when it runs out.");
            _refreshing = false;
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

                StartLogin(ExternalCredentialType.SteamSessionTicket, ticket, Method.Steam, (ok, _) => done(ok));
            });
        }

        private static void LoginWithDevice(Action<bool, string> done)
        {
            CreateDeviceIdOptions options = new CreateDeviceIdOptions { DeviceModel = SystemInfo.deviceModel };
            Connect.CreateDeviceId(ref options, null, (ref CreateDeviceIdCallbackInfo created) =>
            {
                // A device id made on an earlier run is reused.
                if (created.ResultCode != Result.Success && created.ResultCode != Result.DuplicateNotAllowed)
                {
                    Debug.LogWarning($"EOS could not create a device id: {created.ResultCode}");
                    done(false, "Could not sign in to online play.");
                    return;
                }

                StartLogin(ExternalCredentialType.DeviceidAccessToken, null, Method.Device, done);
            });
        }

        // Straight to EOS rather than through EOSManager, whose own renewal would resend an old Steam ticket.
        private static void StartLogin(ExternalCredentialType type, string token, Method method,
            Action<bool, string> done)
        {
            LoginOptions options = new LoginOptions
            {
                Credentials = new Credentials { Type = type, Token = token },
                // EOS takes a display name only for a device id; a Steam account brings its own.
                UserLoginInfo = type == ExternalCredentialType.DeviceidAccessToken
                    ? new UserLoginInfo { DisplayName = DisplayName() }
                    : (UserLoginInfo?)null
            };
            Connect.Login(ref options, null, (ref LoginCallbackInfo info) => Finish(info, method, done));
        }

        // A first sign-in is answered with a token to create the EOS user from.
        private static void Finish(LoginCallbackInfo info, Method method, Action<bool, string> done)
        {
            if (info.ResultCode == Result.Success)
            {
                _method = method;
                done(true, null);
                return;
            }

            if (info.ResultCode != Result.InvalidUser || info.ContinuanceToken == null)
            {
                Debug.LogWarning($"EOS sign-in with {method} failed: {info.ResultCode}");
                done(false, "Could not sign in to online play.");
                return;
            }

            CreateUserOptions options = new CreateUserOptions { ContinuanceToken = info.ContinuanceToken };
            Connect.CreateUser(ref options, null, (ref CreateUserCallbackInfo created) =>
            {
                bool ok = created.ResultCode == Result.Success;
                if (ok)
                {
                    _method = method;
                }
                else
                {
                    Debug.LogWarning($"EOS could not create a user with {method}: {created.ResultCode}");
                }

                done(ok, ok ? null : "Could not create an online profile.");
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
