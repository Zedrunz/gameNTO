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
        camGO.transform.position = new Vector3(6.5f, 2.6f, -1.5f);
        camGO.transform.LookAt(new Vector3(-1.5f, 2.2f, -9.5f));
        var lightGO = new GameObject("light");
        var lt = lightGO.AddComponent<Light>();
        lt.type = LightType.Directional;
        lt.intensity = 1.2f;
        lightGO.transform.rotation = Quaternion.Euler(50, 30, 0);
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