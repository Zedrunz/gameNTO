using UnityEngine;
using UnityEditor;
using System.IO;

public static class SolidCheck
{
    public static void Run()
    {
        string path = "Assets/obj/kolodeckakoyta.fbx";
        Object[] objs = AssetDatabase.LoadAllAssetsAtPath(path);
        GameObject root = null;
        foreach (var o in objs)
        {
            if (o is Mesh m)
                Debug.Log("MESH name=" + m.name + " verts=" + m.vertexCount + " tris=" + (m.triangles.Length / 3) + " sub=" + m.subMeshCount + " uv=" + (m.uv != null && m.uv.Length > 0) + " center=" + m.bounds.center + " size=" + m.bounds.size);
            if (o is GameObject g) { Debug.Log("GO " + g.name + " parent=" + (g.transform.parent ? g.transform.parent.name : "-")); if (root == null && g.transform.parent == null) root = g; }
        }
        if (root == null) { Debug.LogError("NO ROOT IMPORTED"); return; }
        Debug.Log("ROOT " + root.name + " children=" + root.transform.childCount);
        var roomT = root.transform.Find("Room");
        if (roomT != null)
        {
            var mesh = roomT.GetComponent<MeshFilter>().sharedMesh;
            var verts = mesh.vertices; var tris = mesh.triangles; var norms = mesh.normals;
            Vector3 center = new Vector3(3.5f, 3f, -3.5f);
            int away = 0, total = 0, geomMismatch = 0;
            for (int i = 0; i < tris.Length; i += 3)
            {
                Vector3 a = verts[tris[i]], b = verts[tris[i+1]], c = verts[tris[i+2]];
                Vector3 n = (norms[tris[i]] + norms[tris[i+1]] + norms[tris[i+2]]);
                Vector3 gn = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(n, gn) < 0f) geomMismatch++;
                Vector3 cen = (a + b + c) / 3f;
                if (cen.x < -1.6f || cen.x > 8.6f || cen.y < -0.05f || cen.y > 6.05f || cen.z < -9.6f || cen.z > 2.6f) continue;
                total++;
                if (Vector3.Dot(n, center - cen) < 0f) away++;
            }
            Debug.Log("NORMALS interior tris=" + total + " away-facing=" + away + " geom-vs-normal-mismatch=" + geomMismatch);
            int shown = 0;
            for (int i = 0; i < tris.Length && shown < 6; i += 3)
            {
                Vector3 a = verts[tris[i]], b = verts[tris[i+1]], c = verts[tris[i+2]];
                Vector3 cen = (a + b + c) / 3f;
                if (Mathf.Abs(cen.y - 6f) < 0.02f && cen.x > -1f && cen.x < 8f && cen.z > -9f && cen.z < 2f)
                {
                    Vector3 n = (norms[tris[i]] + norms[tris[i+1]] + norms[tris[i+2]]).normalized;
                    if (Mathf.Abs(n.y) > 0.9f && shown < 8)
                    {
                        Debug.Log("CEILHORIZ at " + cen + " normal " + n);
                        shown++;
                    }
                }
            }
        }
        var inst = Object.Instantiate(root);
        var rends = inst.GetComponentsInChildren<MeshRenderer>();
        if (rends.Length == 0) { Debug.LogError("NO RENDERERS"); return; }
        foreach (var r in rends)
        {
            var arr = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < arr.Length; i++)
            {
                var mm = r.sharedMaterials[i];
                Debug.Log("MAT " + (mm ? mm.name : "null"));
                var std = new Material(Shader.Find("Standard"));
                std.SetFloat("_Cull", 0f);
                string texPath = "Assets/obj/" + (mm ? mm.name : "none") + ".png";
                if (File.Exists(texPath))
                {
                    var tex = new Texture2D(2, 2);
                    tex.LoadImage(File.ReadAllBytes(texPath));
                    std.mainTexture = tex;
                }
                arr[i] = std;
            }
            r.sharedMaterials = arr;
        }
        var camGO = new GameObject("cam");
        var cam = camGO.AddComponent<Camera>();
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 100000f;
        camGO.transform.position = new Vector3(3.0f, 1.6f, -2.0f);
        camGO.transform.LookAt(new Vector3(0.5f, 5.4f, -3.5f));
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.02f, 0.02f, 0.03f);
        var lightGO = new GameObject("lamp");
        var lt = lightGO.AddComponent<Light>();
        lt.type = LightType.Point;
        lt.intensity = 4f;
        lt.range = 30f;
        lightGO.transform.position = new Vector3(0.5f, 5.4f, -3.5f);
        var rt = new RenderTexture(960, 600, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex2 = new Texture2D(960, 600, TextureFormat.RGB24, false);
        tex2.ReadPixels(new Rect(0, 0, 960, 600), 0, 0);
        tex2.Apply();
        File.WriteAllBytes("D:/Unit/gameNTO/Tools/gltf_fix/unity_after.png", tex2.EncodeToPNG());
        Debug.Log("SCREENSHOT SAVED");
    }
}