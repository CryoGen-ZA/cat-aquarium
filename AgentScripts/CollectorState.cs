using UnityEngine;
var n = Object.FindAnyObjectByType<CatQuarium.Environment.Npc.RequestNpc>();
await Wait.Until(() => n.Today >= 1 && n.HasRequest);
return "has " + n.HasRequest + " fish " + (n.Species ? n.Species.name : "none") + " due " + n.DueDay + " today " + n.Today + " canfill " + n.CanBeFilled + " prompt " + n.GetPrompt(null);
