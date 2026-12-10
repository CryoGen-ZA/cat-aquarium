using System;
using UnityEngine;

namespace CatQuarium.Core.Net
{
    /// A random id kept on this machine, so a host's save can recognise the player again.
    public static class PlayerIdentity
    {
        private const string Key = "catQuarium.playerId";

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
    }
}
