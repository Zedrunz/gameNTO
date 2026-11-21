using UnityEngine;
using UnityEditor;
using System.IO;

public static class ReactorCheck
{
    public static void Run()
    {
        var objs = AssetDatabase.LoadAllAssetsAtPath("Assets/obj/реактор.fbx");
        GameObject root = null;
        foreach (var o in objs)
        {
            if (o is GameObject g && g.transform.parent == null) root = g;
            if (o is Material m)
                Debug.Log("MAT " + m.name + " shader=" + (m.shader ? m.shader.name : "null") +
                          " tex=" + (m.mainTexture ? m.mainTexture.name : "NULL") +
                          " color=" + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : m.color.ToString()));
        }
        if (root == null) { Debug.LogError("NO ROOT"); return; }
        var inst = Object.Instantiate(root);
        int n = 0, withTex = 0;
        foreach (var r in inst.GetComponentsInChildren<Renderer>())
        {
            foreach (var mm in r.sharedMaterials)
            {
                n++;
                Texture t = mm && mm.HasProperty("_BaseMap") ? mm.GetTexture("_BaseMap") : (mm ? mm.mainTexture : null);
                if (t != null) withTex++;
                Debug.Log("SLOT mat=" + (mm ? mm.name : "null") + " tex=" + (t ? t.name : "NULL"));
            }
        }
        Debug.Log("RENDERERS materials=" + n + " withTexture=" + withTex);
        var camGO = new GameObject("cam");
        var cam = camGO.AddComponent<Camera>();
        cam.farClipPlane = 10000;
        var b = new Bounds(inst.transform.position, Vector3.zero);
        foreach (var r in inst.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
        camGO.transform.position = b.center + new Vector3(1.2f, 0.7f, -1.2f).normalized * Mathf.Max(1f, b.size.magnitude) * 0.9f;
        camGO.transform.LookAt(b.center);
        var lightGO = new GameObject("l");
        var lt = lightGO.AddComponent<Light>();
        lt.type = LightType.Directional;
        lt.intensity = 1.2f;
        lightGO.transform.rotation = Quaternion.Euler(50, 30, 0);
        var rt = new RenderTexture(800, 600, 24);
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(800, 600, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 800, 600), 0, 0);
        tex.Apply();
        File.WriteAllBytes("D:/Unit/gameNTO/Tools/gltf_fix/reactor_check.png", tex.EncodeToPNG());
        Debug.Log("SHOT SAVED");
    }
}
