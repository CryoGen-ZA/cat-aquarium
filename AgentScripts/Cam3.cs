using UnityEditor; using UnityEngine; using System.Linq;
var town = GameObject.Find("/Town").transform;
var houses = town.Cast<Transform>().Where(t=>t.name=="House").ToList();
var cot = houses.First(t=>t.Find("Roof")); var blk = houses.First(t=>!t.Find("Roof"));
var sv = SceneView.lastActiveSceneView;
Transform tgt = blk;
var wc = tgt.Find("Walls").position;
sv.LookAt(wc + Vector3.up*0.5f, Quaternion.LookRotation(-tgt.forward + new Vector3(0,-0.35f,0)), 22f, false, true);
sv.Repaint(); return cot.name+" "+wc;
