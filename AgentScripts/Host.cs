using UnityEngine;
var menu = Object.FindAnyObjectByType<CatQuarium.Core.Net.ConnectionMenu>();
menu.Host(3, true);
await Wait.Until(() => { var s = Object.FindAnyObjectByType<CatQuarium.Shop.Stock.StockDelivery>(); return s != null && s.IsSpawned; });
return "hosted; delivery spawned";
