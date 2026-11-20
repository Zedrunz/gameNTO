using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class OxyCheck
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/asd.unity");

        var oxy = GameObject.Find("oxy");
        Debug.Log("CHECK oxy=" + (oxy != null ? "OK children=" + oxy.transform.childCount : "MISSING"));
        Debug.Log("CHECK old canvas gone=" + (GameObject.Find("Oxygen") == null));

        var gauge = oxy.GetComponent<OxygenGauge>();
        var cells = oxy.GetComponent<OxygenCells>();
        Debug.Log("CHECK gauge=" + (gauge != null ? "OK" : "MISSING") + " cells=" + (cells != null ? "OK" : "MISSING"));

        var so = new SerializedObject(gauge);
        Debug.Log("CHECK gauge refs fill=" + so.FindProperty("fillImage").objectReferenceValue + " label=" + so.FindProperty("label").objectReferenceValue);

        var cellsProp = new SerializedObject(cells).FindProperty("cells");
        Debug.Log("CHECK cells count=" + cellsProp.arraySize + " names=" +
            string.Join(",", Enumerable.Range(0, cellsProp.arraySize).Select(i => ((Renderer)cellsProp.GetArrayElementAtIndex(i).objectReferenceValue).gameObject.name)));

        var big = oxy.transform.GetChild(0).GetComponent<MeshRenderer>();
        Debug.Log("CHECK big material=" + big.sharedMaterial.name + " color=" + big.sharedMaterial.GetColor("_BaseColor") + " metallic=" + big.sharedMaterial.GetFloat("_Metallic"));

        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        typeof(OxygenCells).GetMethod("Awake", flags).Invoke(cells, null);
        typeof(OxygenCells).GetMethod("UpdateCells", flags).Invoke(cells, new object[] { 40f });

        var block = new MaterialPropertyBlock();
        foreach (var r in Enumerable.Range(0, cellsProp.arraySize).Select(i => (Renderer)cellsProp.GetArrayElementAtIndex(i).objectReferenceValue))
        {
            r.GetPropertyBlock(block);
            Debug.Log("CHECK cell " + r.gameObject.name + " color=" + block.GetColor("_BaseColor"));
        }
    }
}
