using UnityEngine;
using CatQuarium.Shop.Stock;
var sd = Object.FindAnyObjectByType<StockDelivery>();
sd.TryOrder(3); sd.TryOrder(4); sd.DispatchNow();
return "sent " + sd.Status;
