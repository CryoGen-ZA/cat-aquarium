using UnityEngine;
var menu = Object.FindAnyObjectByType<CatQuarium.Core.Net.ConnectionMenu>();
menu.Host(3, true);
await Wait.Until(() => { var s = Object.FindAnyObjectByType<CatQuarium.Environment.Npc.RequestNpc>(); return s != null && s.IsSpawned; });
var n = Object.FindAnyObjectByType<CatQuarium.Environment.Npc.RequestNpc>();
return "has " + n.HasRequest + " fish " + (n.Species ? n.Species.name : "none") + " due " + n.DueDay + " today " + n.Today + " canfill " + n.CanBeFilled;
