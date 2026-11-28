using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Рендеры объектов отсека для артбука.
/// Каждый объект снимается в изоляции: остальная сцена скрывается, свет ставится
/// от размера объекта, кадр 4:3 в высоком разрешении.
/// Меню: Tools/Art Book/Render Object Sheet
/// </summary>
public static class ArtBookRenders
{
    const string OutDir = "ArtBook/renders";
    const int Width = 2800;
    const int Height = 2100;

    struct Target
    {
        public string root;     // имя корневого объекта в сцене
        public string file;     // имя файла
        public float yaw;       // поворот камеры вокруг объекта
        public float pitch;     // наклон камеры
        public float pad;       // запас вокруг объекта
    }

    static readonly Target[] Targets =
    {
        new Target { root = "oxy",     file = "obj_oxygen_gauge", yaw = -16f, pitch = 7f,  pad = 1.22f },
        new Target { root = "Save",    file = "obj_safe",         yaw = 215f, pitch = 9f,  pad = 1.20f },
        new Target { root = "Лампа",   file = "obj_lamp",         yaw = 200f, pitch = -11f, pad = 1.25f },
    };

    [MenuItem("Tools/Art Book/Render Object Sheet")]
    public static void RenderObjects()
    {
        if (EditorApplication.isPlaying) { Debug.LogError("ArtBook: остановите Play mode"); return; }

        string abs = Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutDir));
        Directory.CreateDirectory(abs);

        var oldMode = RenderSettings.ambientMode;
        var oldAmbient = RenderSettings.ambientLight;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.26f, 0.29f, 0.33f);

        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var hidden = new List<GameObject>();
        var camGo = new GameObject("__artbook_cam");
        var cam = camGo.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.060f, 0.068f, 0.080f);
        cam.fieldOfView = 26f;

        int done = 0;
        foreach (var t in Targets)
        {
            var root = GameObject.Find(t.root);
            if (root == null) { Debug.LogWarning("ArtBook: не найден объект " + t.root); continue; }

            // прячем всё, кроме объекта
            foreach (var g in scene.GetRootGameObjects())
            {
                if (g == root || g.name.StartsWith("__")) continue;
                if (g.activeSelf) { g.SetActive(false); hidden.Add(g); }
            }

            if (RenderOne(cam, root, t, Path.Combine(abs, t.file + ".png"))) done++;

            foreach (var g in hidden) if (g != null) g.SetActive(true);
            hidden.Clear();
        }

        Object.DestroyImmediate(camGo);
        RenderSettings.ambientMode = oldMode;
        RenderSettings.ambientLight = oldAmbient;

        AssetDatabase.Refresh();
        Debug.Log("ArtBook: отрендерено " + done + " кадров в " + abs);
    }

    static bool RenderOne(Camera cam, GameObject root, Target t, string path)
    {
        var rends = root.GetComponentsInChildren<Renderer>();
        if (rends.Length == 0) { Debug.LogWarning("ArtBook: нет рендереров у " + root.name); return false; }

        var b = rends[0].bounds;
        foreach (var r in rends) b.Encapsulate(r.bounds);

        float rad = Mathf.Max(b.extents.magnitude, 0.15f);
        var q = Quaternion.Euler(t.pitch, t.yaw, 0f);

        // вписываем по вертикали: FOV 26°, соотношение 4:3
        float halfFov = cam.fieldOfView * 0.5f * Mathf.Deg2Rad;
        float dist = b.extents.y / Mathf.Sin(halfFov) * t.pad;

        cam.transform.position = b.center + q * Vector3.forward * dist;
        cam.transform.LookAt(b.center);

        float baseI = 0.85f * dist * dist;

        var key = MakeLight("__artbook_key", cam.transform.position + new Vector3(-rad * 0.55f, rad * 0.65f, 0f),
                            baseI, new Color(1f, 0.95f, 0.88f), dist * 4f);
        var fill = MakeLight("__artbook_fill", cam.transform.position + new Vector3(rad * 0.85f, rad * 0.2f, 0f),
                             baseI * 0.40f, new Color(0.66f, 0.78f, 1f), dist * 3f);

        var rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 4;
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;

        var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
        tex.Apply();
        File.WriteAllBytes(path, tex.EncodeToPNG());

        RenderTexture.active = null;
        cam.targetTexture = null;
        Object.DestroyImmediate(rt);
        Object.DestroyImmediate(tex);
        Object.DestroyImmediate(key);
        Object.DestroyImmediate(fill);
        return true;
    }

    static GameObject MakeLight(string name, Vector3 pos, float intensity, Color color, float range)
    {
        var go = new GameObject(name);
        var l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.intensity = intensity;
        l.color = color;
        l.range = range;
        l.shadows = LightShadows.None;
        go.transform.position = pos;
        return go;
    }
}
