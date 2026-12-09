using UnityEditor; using UnityEngine; using System.Linq;
var st = GameObject.Find("/Streets").transform;
var tree = st.Cast<Transform>().First(c=>c.name=="Tree");
var sv = SceneView.lastActiveSceneView;
var focus = tree.position + new Vector3(-2.5f,1.8f,0);
sv.LookAt(focus, Quaternion.LookRotation(new Vector3(0.5f,-0.12f,-0.85f)), 6f, false, true);
sv.Repaint(); return tree.position.ToString();
