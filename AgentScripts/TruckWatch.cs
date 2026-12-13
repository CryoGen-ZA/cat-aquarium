using UnityEngine;
using CatQuarium.Shop.Stock;
var sd = Object.FindAnyObjectByType<StockDelivery>();
var log = new System.Text.StringBuilder();
float end = Time.realtimeSinceStartup + 45f;
DeliveryStatus last = (DeliveryStatus)(-1);
while (Time.realtimeSinceStartup < end && sd.Status != DeliveryStatus.Parked)
{
    float next = Time.realtimeSinceStartup + 0.25f;
    await Wait.Until(() => Time.realtimeSinceStartup > next);
    if (sd.Status != last) { last = sd.Status; log.AppendLine("status " + last); }
}
var truck = Object.FindAnyObjectByType<DeliveryTruck>();
await Wait.Until(() => Time.realtimeSinceStartup > end - 40f + 1f);
int crates = 0; var spots = new System.Text.StringBuilder();
foreach (var c in Object.FindObjectsByType<StockCrate>()) if (c.IsSpawned) { crates++; spots.Append(c.transform.position.ToString("0.0") + " "); }
log.AppendLine("status " + sd.Status + " truck " + (truck ? truck.transform.position.ToString() + " rot " + truck.transform.eulerAngles : "none") + " crates " + crates + " " + spots);
return log.ToString();
