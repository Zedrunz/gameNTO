using UnityEngine;
using UnityEditor;
using System.Reflection;
using System.IO;

public static class RuntimeCheck
{
    public static void Run()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/obj/kolodeckakoyta.fbx");
        var inst = Object.Instantiate(prefab);
        var go = new GameObject("Interactions");
        var comp = go.AddComponent<RoomInteractions>();
        var mi = typeof(RoomInteractions).GetMethod("Start", BindingFlags.NonPublic | BindingFlags.Instance);
        mi.Invoke(comp, null);
        var door = GameObject.Find("LockerDoor");
        var pivot = GameObject.Find("LockerDoorPivot");
        Debug.Log("DOOR " + (door != null) + " pivot " + (pivot != null));
        if (door != null)
        {
            var col = door.GetComponent<MeshCollider>();
            Debug.Log("DOOR collider " + (col != null) + " colliders total " + Object.FindObjectsOfType<MeshCollider>().Length);
        }

        foreach (var r in Object.FindObjectsOfType<MeshRenderer>())
        {
            var arr = new Material[r.sharedMaterials.Length];
            for (int i = 0; i < arr.Length; i++)
            {
                var mm = r.sharedMaterials[i];
                var std = new Material(Shader.Find("Standard"));
                std.SetFloat("_Cull", 0f);
                string tp = "Assets/obj/" + (mm ? mm.name : "none") + ".png";
                if (System.IO.File.Exists(tp))
                {
                    var t = new Texture2D(2, 2);
                    t.LoadImage(System.IO.File.ReadAllBytes(tp));
                    std.mainTexture = t;
                }
                arr[i] = std;
            }
            r.sharedMaterials = arr;
        }
        var camGO = new GameObject("cam");
        var cam = camGO.AddComponent<Camera>();
        cam.tag = "MainCamera";
        {
            Vector3 eye = new Vector3(1.45f, 2.2f, -7.2f);
            Vector3 target = door != null ? door.GetComponent<Renderer>().bounds.center : Vector3.zero;
            Ray r = new Ray(eye, (target - eye).normalized);
            if (Physics.Raycast(r, out RaycastHit h, 200f))
                Debug.Log("RAY DOOR hit=" + h.collider.name + " dist=" + h.distance.ToString("F2"));
            else
                Debug.Log("RAY DOOR miss");
            var locker = GameObject.Find("Locker");
            if (locker != null)
            {
                Vector3 lc = locker.GetComponent<Renderer>().bounds.center;
                Ray r2 = new Ray(eye, (lc - eye).normalized);
                if (Physics.Raycast(r2, out RaycastHit h2, 200f))
                    Debug.Log("RAY LOCKER hit=" + h2.collider.name + " dist=" + h2.distance.ToString("F2"));
                else
                    Debug.Log("RAY LOCKER miss");
            }
        }
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 1000f;
        camGO.transform.position = new Vector3(1.45f, 2.2f, -7.2f);
        camGO.transform.LookAt(new Vector3(1.45f, 2.35f, -9.45f));
        if (pivot != null)
        {
            Vector3 eye2 = new Vector3(1.45f, 2.2f, -7.2f);
            Vector3 t2 = door.GetComponent<Renderer>().bounds.center;
            var hits = Physics.RaycastAll(new Ray(eye2, (t2 - eye2).normalized), 200f);
            foreach (var hh in hits) Debug.Log("BEFORE hit=" + hh.collider.name + " d=" + hh.distance.ToString("F2"));
            pivot.transform.localRotation = Quaternion.Euler(0f, -100f, 0f);
        }
        var lightGO = new GameObject("light");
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
        File.WriteAllBytes("D:/Unit/gameNTO/Tools/gltf_fix/door_unity.png", tex.EncodeToPNG());
        Debug.Log("DOOR SCREENSHOT SAVED");
    }
}