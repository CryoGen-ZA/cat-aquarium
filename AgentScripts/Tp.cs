using UnityEngine;
// Put the player inside the Hardware shop, at the door, facing in.
var p = Object.FindAnyObjectByType<CatQuarium.Shop.Deliveries.PlayerDeliveries>();
var b = GameObject.Find("Town/Hardware").transform;
var room = b.Find("Interior");
var cc = p.GetComponent<CharacterController>(); if (cc) cc.enabled = false;
var world = room.TransformPoint(new Vector3(0, 0.1f, 9.0f));
p.transform.position = world;
p.transform.rotation = Quaternion.LookRotation(-b.forward);
if (cc) cc.enabled = true;
return "at " + p.transform.position + " facing " + p.transform.forward;
