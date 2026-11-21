using UnityEngine;
using UnityEditor;
using System.Reflection;
using System.IO;

public static class RuntimeCheck
{
    public static void Run()
    {
        var roomPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/obj/kolodeckakoyta.fbx");
        var lampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/obj/Лампа.fbx");
        var room = Object.Instantiate(roomPrefab);
        var lamp = Object.Instantiate(lampPrefab);
        lamp.transform.position = new Vector3(3.5f, 5.4f, -3.0f);
        var lightGO = new GameObject("LampLight");
        lightGO.transform.SetParent(lamp.transform, false);
        var lt = lightGO.AddComponent<Light>();
        lt.type = LightType.Point;
        lt.intensity = 2.62f; lt.range = 6400f;
        var interactions = new GameObject("Interactions").AddComponent<RoomInteractions>();
        typeof(RoomInteractions).GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Instance).Invoke(interactions, null);
        var glass = GameObject.Find("LampGlass");
        var glassR = glass != null ? glass.GetComponent<MeshRenderer>() : null;
        Debug.Log("GLASS found=" + (glass != null) + " shadows=" + (glassR != null ? glassR.shadowCastingMode.ToString() : "n/a"));
        var lampLight = lamp.GetComponentInChildren<Light>();
        Debug.Log("LAMP light at " + (lampLight != null ? lampLight.transform.position.ToString() : "none") + " range=" + (lampLight != null ? lampLight.range : 0) + " shadows=" + (lampLight != null ? lampLight.shadows.ToString() : "-"));
        var vd = GameObject.Find("ValveDoorPivot");
        Debug.Log("VALVEDOOR pivot found=" + (vd != null));
        if (vd != null)
            vd.transform.localRotation = Quaternion.AngleAxis(95f, vd.transform.InverseTransformDirection(Vector3.up));
        foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
        {
            var arr = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < arr.Length; i++)
            {
                var mm = r.sharedMaterials[i];
                var std = new Material(Shader.Find("Standard"));
                std.SetFloat("_Cull", 0f);
                string tp = "Assets/obj/" + (mm ? mm.name : "none") + ".png";
                if (File.Exists(tp))
                {
                    var t = new Texture2D(2, 2);
                    t.LoadImage(File.ReadAllBytes(tp));
                    std.mainTexture = t;
                }
                std.color = new Color(0.8f, 0.8f, 0.8f);
                arr[i] = std;
            }
            r.sharedMaterials = arr;
        }
        var frame = GameObject.Find("ValveFrame");
        Vector3 cpos = frame != null ? frame.GetComponent<Renderer>().bounds.center : Vector3.zero;
        Vector3 camPos = cpos + new Vector3(0f, 0.1f, 1.9f);
        var camGO = new GameObject("cam");
        var cam = camGO.AddComponent<Camera>();
        cam.tag = "MainCamera";
        cam.nearClipPlane = 0.05f; cam.farClipPlane = 1000f;
        camGO.transform.position = camPos;
        camGO.transform.LookAt(cpos);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.15f, 0.15f, 0.17f);
        var sun = new GameObject("sun").AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 1f;
        sun.transform.rotation = Quaternion.Euler(50, 30, 0);
        var rt = new RenderTexture(900, 650, 24);
        cam.targetTexture = rt; cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(900, 650, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 900, 650), 0, 0);
        tex.Apply();
        File.WriteAllBytes("D:/Unit/gameNTO/Tools/gltf_fix/valve_open_unity.png", tex.EncodeToPNG());
        Debug.Log("VALVE SCREENSHOT SAVED");
    }
}
