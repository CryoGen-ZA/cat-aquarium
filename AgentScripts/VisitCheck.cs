using UnityEngine;
var v = Object.FindAnyObjectByType<CatQuarium.Environment.Npc.CollectorVisitor>();
var l = Object.FindAnyObjectByType<CatQuarium.Environment.Npc.FishRequestLedger>();
var acct = Object.FindAnyObjectByType<CatQuarium.Shop.Economy.BusinessAccount>();
return "visitor " + (v ? v.transform.position.ToString() : "gone") + " hasRequest " + l.HasRequest + " balance " + acct.Balance;
