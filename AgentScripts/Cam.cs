using UnityEditor; using UnityEngine;
var t = GameObject.Find("/Town/Books").transform;
var sv = SceneView.lastActiveSceneView;
var focus = t.TransformPoint(new Vector3(-6.87f, 3.5f, 5f));
sv.LookAt(focus, Quaternion.LookRotation(-t.forward + Vector3.down*0.15f), 9f, true);
sv.Repaint();
return "ok";
