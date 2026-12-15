using UnityEngine;
using CatQuarium.Environment.Npc;
var v = Object.FindAnyObjectByType<CollectorVisitor>();
var l = Object.FindAnyObjectByType<FishRequestLedger>();
var cycle = Object.FindAnyObjectByType<CatQuarium.Environment.Day.DayCycle>();
var sign = Object.FindAnyObjectByType<CatQuarium.Shop.ShopSign>();
var acct = Object.FindAnyObjectByType<CatQuarium.Shop.Economy.BusinessAccount>();
return "day " + l.Today + " night " + cycle.IsNight + " shopOpen " + sign.IsOpen + " request " + l.HasRequest + " accepted " + l.Accepted + " due " + l.DueDay + " visitor " + (v ? v.transform.position.ToString() : "none") + " balance " + acct.Balance;
