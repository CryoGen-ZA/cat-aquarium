using CatQuarium.Core.Net;
using CatQuarium.Core.Online;
using FishNet;
using UnityEngine;
// Hosts over the Editor's transport without choosing a save slot, so nothing is saved.
var network = InstanceFinder.NetworkManager;
var config = (CoopSO)typeof(ConnectionMenu).GetField("config", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(Object.FindAnyObjectByType<ConnectionMenu>());
var transport = new CoopTransport(network, config);
bool ok = transport.StartHost(out string error);
transport.Dispose();
return "usesEos=" + transport.UsesEos + " started=" + ok + " error=" + error;
