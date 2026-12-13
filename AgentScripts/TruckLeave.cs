using UnityEngine;
using CatQuarium.Shop.Stock;
var sd = Object.FindAnyObjectByType<StockDelivery>();
var log = new System.Text.StringBuilder();
async System.Threading.Tasks.Task Pause(float s) { float e = Time.realtimeSinceStartup + s; await Wait.Until(() => Time.realtimeSinceStartup > e); }
var crates = new System.Collections.Generic.List<StockCrate>(Object.FindObjectsByType<StockCrate>());
log.AppendLine("crates " + crates.Count + " status " + sd.Status);
sd.ServerManager.Despawn(crates[0].NetworkObject); sd.ServerManager.Despawn(crates[1].NetworkObject);
await Pause(2f);
log.AppendLine("after 2 of 3 removed: " + sd.Status);
// Move the last crate off the bed instead (as a player carrying it away would).
var last = crates[2];
last.PutDown(new Vector3(491f, 22.3f, 262.5f), 0f);
await Pause(2.5f);
log.AppendLine("after the last left the bed: " + sd.Status);
await Pause(14f);
var truck = Object.FindAnyObjectByType<DeliveryTruck>();
log.AppendLine("later: status " + sd.Status + " truck " + (truck ? truck.transform.position.ToString() : "gone"));
return log.ToString();
