using UnityEngine;
using UnityEditor;
using System.Text;
using Unity.AI.Navigation;
public static class BackWallInspect
{
    public static string Run()
    {
        var sb = new StringBuilder();
        var shop = GameObject.Find("Town/Fish Shop").transform;
        foreach (Transform t in shop)
        {
            if (t.name != "BackWall" && t.name != "Lintel" && t.name != "Wall" && t.name != "Kit" && t.name != "InteriorKit" && t.name != "StaffOnly") continue;
            var c = t.GetComponent<Collider>(); var r = t.GetComponent<Renderer>(); var mf = t.GetComponent<MeshFilter>();
            sb.AppendLine(t.name + " local " + t.localPosition + " scale " + t.localScale + " layer " + t.gameObject.layer + " static " + t.gameObject.isStatic + " comps " + string.Join(",", System.Array.ConvertAll(t.GetComponents<Component>(), x => x.GetType().Name)) + (c ? " col " + c.bounds.size : "") + (r ? " mat " + r.sharedMaterial.name : "") + (mf && mf.sharedMesh ? " mesh " + mf.sharedMesh.name + " " + mf.sharedMesh.bounds.size : ""));
        }
        // ground behind the shop
        for (float z = 261f; z <= 270f; z += 1.5f)
        {
            Vector3 o = new Vector3(488f, 40f, z);
            if (Physics.Raycast(o, Vector3.down, out var hit, 60f)) sb.AppendLine("z " + z + " ground y " + hit.point.y + " " + hit.collider.name + " (" + hit.collider.transform.parent?.name + ")");
            else sb.AppendLine("z " + z + " no ground");
        }
        var surf = Object.FindAnyObjectByType<NavMeshSurface>();
        sb.AppendLine("surface at " + surf.transform.position + " size " + surf.size + " center " + surf.center);
        var so = GameObject.Find("Town/Fish Shop").transform.Find("StaffOnly");
        var mod = so ? so.GetComponent<NavMeshModifierVolume>() : null;
        if (mod) sb.AppendLine("StaffOnly vol size " + mod.size + " center " + mod.center);
        var bz = shop.Find("BreedingRoom/../NoRidingZone");
        return sb.ToString();
    }
}
