using UnityEngine;
using CatQuarium.Environment.Npc;
using CatQuarium.Aquatics.Fishing;
using UnityEngine.UIElements;
var ledger = Object.FindAnyObjectByType<FishRequestLedger>();
var bucket = Object.FindAnyObjectByType<PlayerFishBucket>();
var rp = bucket.GetComponentInChildren<RequestPanel>();
var button = rp.GetComponent<UIDocument>().rootVisualElement.Q<Button>("requestAccept");
using (var e = NavigationSubmitEvent.GetPooled()) { e.target = button; button.SendEvent(e); }
await Wait.Until(() => ledger.Accepted, 5000);
var v = Object.FindAnyObjectByType<CollectorVisitor>();
return "accepted, due day " + ledger.DueDay + ", visitor " + (v ? v.GetComponent<UnityEngine.AI.NavMeshAgent>().destination.ToString() : "gone");
