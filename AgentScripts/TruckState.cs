using UnityEngine;
using CatQuarium.Shop.Stock;
var sd = Object.FindAnyObjectByType<StockDelivery>();
var truck = Object.FindAnyObjectByType<DeliveryTruck>();
int crates = 0; foreach (var c in Object.FindObjectsByType<StockCrate>()) if (c.IsSpawned) crates++;
return "status " + sd.Status + " truck " + (truck ? truck.transform.position.ToString() + " " + truck.State : "gone") + " crates " + crates;
