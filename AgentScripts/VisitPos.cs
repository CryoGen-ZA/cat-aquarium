using UnityEngine;
var v = Object.FindAnyObjectByType<CatQuarium.Environment.Npc.CollectorVisitor>();
var a = v.GetComponent<UnityEngine.AI.NavMeshAgent>();
var shop = Object.FindAnyObjectByType<CatQuarium.Shop.Building.BuildArea>();
return "pos " + v.transform.position + " dest " + a.destination + " remaining " + a.remainingDistance + " spot " + shop.PointAt(new Vector2(0.5f, 0.6f)) + " prompt " + v.GetPrompt(null);
