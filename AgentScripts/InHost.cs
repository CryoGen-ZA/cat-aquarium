using UnityEngine;
var menu = Object.FindAnyObjectByType<CatQuarium.Core.Net.ConnectionMenu>();
menu.Host(3, true);
await Wait.Until(() => Object.FindAnyObjectByType<CatQuarium.Shop.Deliveries.PlayerDeliveries>() != null && Object.FindAnyObjectByType<CatQuarium.Shop.Deliveries.PlayerDeliveries>().IsSpawned);
return "hosted";
