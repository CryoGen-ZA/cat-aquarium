using System;
using FishNet.Connection;
using FishNet.Transporting;
using FishNet.Transporting.FishyEOSPlugin;
using UnityEngine;

namespace CatQuarium.Core.Net
{
    /// <summary>
    /// Who a player is, so a host's save can recognise them again. Online, the host reads it from the connection
    /// itself; in local play each machine keeps a random id and tells the host.
    /// </summary>
    public static class PlayerIdentity
    {
        private const string Key = "catQuarium.playerId";

        /// The random id kept on this machine.
        public static string Local
        {
            get
            {
                string id = PlayerPrefs.GetString(Key);
                if (string.IsNullOrEmpty(id))
                {
                    id = Guid.NewGuid().ToString("N");
                    PlayerPrefs.SetString(Key, id);
                    PlayerPrefs.Save();
                }

                return id;
            }
        }

        /// <summary>
        /// The id the transport vouches for, or null when the player must give their own. On EOS it is the
        /// player's Product User Id, which they cannot fake. Host only.
        /// </summary>
        public static string Verified(NetworkConnection connection)
        {
            FishyEOS eos = connection.NetworkManager.TransportManager.GetTransport<FishyEOS>();
            if (eos == null || eos.GetConnectionState(true) != LocalConnectionState.Started) return null;

            string id = connection.GetAddress();
            return string.IsNullOrEmpty(id) ? null : id;
        }
    }
}
