using UnityEngine;
var d = Object.FindAnyObjectByType<CatQuarium.Shop.Deliveries.PlayerDeliveries>();
var acct = Object.FindAnyObjectByType<CatQuarium.Shop.Economy.BusinessAccount>();
return "hasJob " + d.HasJob + " balance " + acct.Balance;
