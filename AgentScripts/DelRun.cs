using UnityEngine;
using System.Linq;
using CatQuarium.Shop.Deliveries;
using CatQuarium.Environment.Vehicles;
var board = Object.FindAnyObjectByType<DeliveryBoard>();
await Wait.Until(() => board.Count > 0);
var d = Object.FindAnyObjectByType<PlayerDeliveries>();
var job = board.Jobs[0];
var stop = DeliveryStop.Get(job.Stop);
bool ok = d.TryAccept(job);
var rider = d.GetComponent<PlayerRider>();
var bike = Object.FindAnyObjectByType<Bicycle>();
var sb = "jobs " + board.Count + " accepted " + ok + " stop " + stop.StopName + " pay " + job.Pay + " limit " + job.Limit + " bike " + (bike != null) + " hasJob " + d.HasJob;
// on foot at the door: no payout
d.transform.position = stop.transform.position;
return sb;
