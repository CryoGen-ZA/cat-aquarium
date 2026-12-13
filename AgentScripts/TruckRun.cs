using UnityEngine;
using CatQuarium.Shop.Stock;
var sd = Object.FindAnyObjectByType<StockDelivery>();
var log = new System.Text.StringBuilder();
log.AppendLine("orders: " + sd.TryOrder(0) + " " + sd.TryOrder(1) + " " + sd.TryOrder(2) + " pending " + sd.PendingCount + " status " + sd.Status);
sd.DispatchNow();
float t = 0; DeliveryStatus last = (DeliveryStatus)(-1);
var truck = (DeliveryTruck)null;
while (t < 40f)
{
    await Wait.Until(() => true);
    t += Time.deltaTime;
    if (sd.Status != last) { last = sd.Status; log.AppendLine("t=" + t.ToString("0.0") + " status " + last); }
    truck = Object.FindAnyObjectByType<DeliveryTruck>();
    if (sd.Status == DeliveryStatus.Parked) break;
}
int crates = 0; foreach (var c in Object.FindObjectsByType<StockCrate>()) if (c.IsSpawned && !c.IsEmpty) crates++;
log.AppendLine("parked: truck at " + (truck ? truck.transform.position.ToString() : "none") + " rot " + (truck ? truck.transform.eulerAngles.ToString() : "") + " crates " + crates);
return log.ToString();
