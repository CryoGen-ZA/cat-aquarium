using UnityEngine;
using UnityEngine.AI;
using System.Text;
var sb = new StringBuilder();
Physics.SyncTransforms();
foreach (var n in new[] { "Hardware", "Cafe", "Books", "Florist", "Toys", "Pawn Shop" })
{
    var b = GameObject.Find("Town/" + n).transform;
    var room = b.Find("Interior");
    float zFront = b.Find("Walls").localScale.z / 2;
    // capsule (r 0.4, h 1.8) walking from outside the door to the middle of the room
    Vector3 start = room.TransformPoint(new Vector3(0, 0.45f, zFront + 1.5f));
    Vector3 end = room.TransformPoint(new Vector3(0, 0.45f, zFront - 2.2f));
    Vector3 p1 = start + Vector3.up * 0.0f, p2 = start + Vector3.up * 1.3f;
    bool blocked = Physics.CapsuleCast(p1 + Vector3.up * 0.0f, p2, 0.4f, (end - start).normalized, out var hit, (end - start).magnitude, ~0, QueryTriggerInteraction.Ignore);
    Vector3 doorWorld = room.TransformPoint(new Vector3(0, 1, zFront - 0.2f));
    bool solidAtDoor = Physics.CheckSphere(doorWorld, 0.2f, ~0, QueryTriggerInteraction.Ignore);
    var navHit = NavMesh.SamplePosition(room.TransformPoint(new Vector3(0, 0, 0)), out var nh, 1f, NavMesh.AllAreas);
    sb.AppendLine(n + " blocked=" + blocked + (blocked ? " by " + hit.collider.name + "/" + hit.collider.transform.parent?.name + " at " + hit.distance : "") + " solidAtDoorCentre=" + solidAtDoor + " navInside=" + navHit + (navHit ? " area " + nh.mask : ""));
}
return sb.ToString();
