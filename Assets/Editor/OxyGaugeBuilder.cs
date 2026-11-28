using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Собирает новый датчик кислорода из Assets/Models/OxyGauge.fbx:
/// материалы на текстурах комнаты, префаб и замену старой панели в сцене.
/// Меню: Tools/Oxygen Gauge/Rebuild In Scene
/// </summary>
public static class OxyGaugeBuilder
{
    const string FbxPath = "Assets/Models/OxyGauge.fbx";
    const string MatDir = "Assets/Models/OxyGaugeMats";
    const string PrefabPath = "Assets/Prefabs/OxyGaugePanel.prefab";
    const string TexDir = "Assets/Models/Textures";

    [MenuItem("Tools/Oxygen Gauge/Rebuild In Scene")]
    public static void RebuildInScene()
    {
        var prefab = BuildPrefab();
        if (prefab == null) { Debug.LogError("OxyGauge: prefab build failed"); return; }
        SwapInScene(prefab);
        Debug.Log("OxyGauge: rebuilt in scene");
    }

    [MenuItem("Tools/Oxygen Gauge/Build Prefab Only")]
    public static void BuildPrefabOnly() => BuildPrefab();

    // ------------------------------------------------------------------ materials
    static Material MakeMat(string name, string tex, Color tint, float smooth, float metallic, Color? emission = null)
    {
        if (!AssetDatabase.IsValidFolder(MatDir)) AssetDatabase.CreateFolder("Assets/Models", "OxyGaugeMats");
        string path = MatDir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        if (m == null)
        {
            m = new Material(shader);
            AssetDatabase.CreateAsset(m, path);
        }
        else
        {
            m.shader = shader;
        }

        m.SetColor("_BaseColor", tint);
        m.color = tint;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);

        if (!string.IsNullOrEmpty(tex))
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>(TexDir + "/" + tex);
            if (t != null && m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
        }
        else if (m.HasProperty("_BaseMap"))
        {
            // иначе остаётся тёмная карта от прошлой сборки и перекрывает цвет
            m.SetTexture("_BaseMap", null);
        }

        if (emission.HasValue)
        {
            m.EnableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission.Value);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        else
        {
            m.DisableKeyword("_EMISSION");
            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", Color.black);
        }

        EditorUtility.SetDirty(m);
        return m;
    }

    static Dictionary<string, Material> BuildMaterials()
    {
        var d = new Dictionary<string, Material>();
        // светлый крашеный металл в тон консолям комнаты
        d["Oxy_Paint"]       = MakeMat("Oxy_Paint", null, new Color(0.70f, 0.73f, 0.74f), 0.55f, 0.12f);
        d["Oxy_Bakelite"]    = MakeMat("Oxy_Bakelite", null, new Color(0.13f, 0.14f, 0.15f), 0.42f, 0.0f);
        d["Oxy_Metal"]       = MakeMat("Oxy_Metal", null, new Color(0.72f, 0.76f, 0.78f), 0.45f, 0.55f);
        d["Oxy_PlateSteel"]  = MakeMat("Oxy_PlateSteel", null, new Color(0.40f, 0.44f, 0.46f), 0.55f, 0.25f);
        d["Oxy_Red"]         = MakeMat("Oxy_Red", null, new Color(0.55f, 0.17f, 0.13f), 0.6f, 0.05f);
        // гладкие
        d["Oxy_DialFace"]    = MakeMat("Oxy_DialFace", null, new Color(0.80f, 0.78f, 0.66f), 0.5f, 0.0f,
                                        new Color(0.10f, 0.09f, 0.06f));
        d["Oxy_Ink"]         = MakeMat("Oxy_Ink", null, new Color(0.07f, 0.07f, 0.07f), 0.55f, 0.0f);
        d["Oxy_Stencil"]     = MakeMat("Oxy_Stencil", null, new Color(0.13f, 0.13f, 0.12f), 0.62f, 0.0f);
        d["Oxy_SegmentLens"] = MakeMat("Oxy_SegmentLens", null, new Color(0.22f, 0.55f, 0.28f), 0.35f, 0.0f,
                                        new Color(0.18f, 0.70f, 0.30f));
        AssetDatabase.SaveAssets();
        return d;
    }

    // ------------------------------------------------------------------ prefab
    static GameObject BuildPrefab()
    {
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
        if (fbx == null) { Debug.LogError("OxyGauge: " + FbxPath + " not found"); return null; }

        var mats = BuildMaterials();
        var inst = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        inst.name = "OxyGaugePanel";
        inst.transform.SetPositionAndRotation(Vector3.zero, Quaternion.Euler(270f, 0f, 0f));
        inst.transform.localScale = Vector3.one;

        // переназначаем материалы по именам из FBX на наши
        foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
        {
            var list = new List<Material>();
            foreach (var m in r.sharedMaterials)
            {
                if (m != null && mats.ContainsKey(m.name)) list.Add(mats[m.name]);
                else list.Add(m);
            }
            r.sharedMaterials = list.ToArray();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
        }

        // коллайдер по габаритам панели
        var bc = inst.GetComponent<BoxCollider>();
        if (bc == null) bc = inst.AddComponent<BoxCollider>();
        var rends = inst.GetComponentsInChildren<Renderer>();
        if (rends.Length > 0)
        {
            var b = rends[0].bounds;
            foreach (var r in rends) b.Encapsulate(r.bounds);
            Vector3 ls = inst.transform.lossyScale;
            bc.center = inst.transform.InverseTransformPoint(b.center);
            bc.size = new Vector3(b.size.x / Mathf.Max(1e-4f, ls.x),
                                  b.size.y / Mathf.Max(1e-4f, ls.y),
                                  b.size.z / Mathf.Max(1e-4f, ls.z));
        }

        var prefab = PrefabUtility.SaveAsPrefabAsset(inst, PrefabPath);
        Object.DestroyImmediate(inst);
        AssetDatabase.SaveAssets();
        return prefab;
    }

    // ------------------------------------------------------------------ scene swap
    static void SwapInScene(GameObject prefab)
    {
        var oxy = GameObject.Find("oxy");
        if (oxy == null) { Debug.LogError("OxyGauge: 'oxy' root not found"); return; }

        Transform old = oxy.transform.Find("OxyPanel");
        if (old == null)
        {
            foreach (var t in oxy.GetComponentsInChildren<Transform>(true))
                if (t.name == "OxyPanel") { old = t; break; }
        }
        if (old == null) { Debug.LogError("OxyGauge: old OxyPanel not found"); return; }

        Vector3 pos = old.position;
        Quaternion rot = old.rotation;
        Vector3 scale = old.localScale;
        Vector3 localPos = old.localPosition;

        var gauge = oxy.GetComponent<OxygenGauge>();
        var cells = oxy.GetComponent<OxygenCells>();

        Object.DestroyImmediate(old.gameObject);

        var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, oxy.transform);
        inst.name = "OxyPanel";
        inst.transform.localPosition = localPos;
        inst.transform.localScale = scale;
        // в префабе модель уже повёрнута так, что лицевая сторона смотрит в +Z,
        // поэтому берём поворот префаба, а не старой панели
        inst.transform.localRotation = Quaternion.Euler(270f, 0f, 0f);

        // сегменты шкалы -> OxygenCells
        if (cells != null)
        {
            var segments = new List<Renderer>();
            foreach (var r in inst.GetComponentsInChildren<MeshRenderer>(true))
                if (r.name.StartsWith("Oxy_Segment")) segments.Add(r);
            segments.Sort((a, b) => b.transform.position.y.CompareTo(a.transform.position.y));

            var so = new SerializedObject(cells);
            var arr = so.FindProperty("cells");
            arr.arraySize = segments.Count;
            for (int i = 0; i < segments.Count; i++)
                arr.GetArrayElementAtIndex(i).objectReferenceValue = segments[i];
            var gaugeProp = so.FindProperty("gauge");
            if (gaugeProp != null && gauge != null) gaugeProp.objectReferenceValue = gauge;
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("OxyGauge: wired " + segments.Count + " segments to OxygenCells");
        }

        // стрелка
        var needle = inst.transform.Find("Oxy_Needle");
        if (needle != null && gauge != null)
        {
            var driver = inst.GetComponent<OxyNeedle>();
            if (driver == null) driver = inst.AddComponent<OxyNeedle>();
            driver.Configure(needle, gauge);
            // диапазон шкалы: 0% слева, 100% справа (модель повёрнута на 270° по X,
            // поэтому знак угла в локальных координатах обратный)
            var dso = new SerializedObject(driver);
            var emptyProp = dso.FindProperty("emptyAngle");
            var fullProp = dso.FindProperty("fullAngle");
            if (emptyProp != null) emptyProp.floatValue = 70f;
            if (fullProp != null) fullProp.floatValue = -70f;
            dso.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorUtility.SetDirty(inst);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
            UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());
    }

    [MenuItem("Tools/Oxygen Gauge/Check Wiring")]
    public static void CheckWiring()
    {
        var oxy = GameObject.Find("oxy");
        if (oxy == null) { Debug.Log("OXYCHECK: no oxy"); return; }
        var cells = oxy.GetComponent<OxygenCells>();
        var gauge = oxy.GetComponent<OxygenGauge>();
        Debug.Log("OXYCHECK gauge=" + (gauge != null) + " cells=" + (cells != null));
        if (cells == null) return;
        var so = new SerializedObject(cells);
        var arr = so.FindProperty("cells");
        Debug.Log("OXYCHECK cells count=" + arr.arraySize);
        for (int i = 0; i < arr.arraySize; i++)
        {
            var r = arr.GetArrayElementAtIndex(i).objectReferenceValue as Renderer;
            Debug.Log("OXYCHECK cell " + i + " = " + (r != null ? r.name : "NULL"));
        }
        var panel = oxy.transform.Find("OxyPanel");
        Debug.Log("OXYCHECK panel=" + (panel != null ? panel.name + " kids " + panel.childCount : "MISSING"));
    }
}
