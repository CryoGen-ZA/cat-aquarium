using UnityEditor; using UnityEngine;
var t = GameObject.Find("/Town/Cafe").transform;
var sv = SceneView.lastActiveSceneView;
var focus = t.position + Vector3.up*3;
sv.LookAt(focus, Quaternion.LookRotation(-t.forward + Vector3.down*0.2f), 14f, false, true);
sv.Repaint(); return t.position.ToString();
