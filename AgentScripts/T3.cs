using UnityEngine;
using CatQuarium.Shop.Stock;
var sd = Object.FindAnyObjectByType<StockDelivery>();
foreach (var c in Object.FindObjectsByType<StockCrate>())
    if (c.IsSpawned && c.transform.position.z < 264f && c.transform.position.x < 489.5f && c.transform.position.x > 486.5f) sd.ServerManager.Despawn(c.NetworkObject);
return "removed bed crates";
