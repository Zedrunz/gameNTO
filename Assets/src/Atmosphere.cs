using UnityEngine;
using UnityEngine.Rendering;

[ExecuteAlways]
[RequireComponent(typeof(Camera))]
public class Atmosphere : MonoBehaviour
{
    [ColorUsage(false)]
    [SerializeField] private Color fogColor = new Color(0.1686f, 0.1882f, 0.2196f, 1f);
    [SerializeField, Min(0f)] private float fogDensity = 0.035f;
    [SerializeField] private bool useAmbientTint = true;
    [ColorUsage(false)]
    [SerializeField] private Color ambientColor = new Color(0.298f, 0.314f, 0.345f, 1f);

    private void OnEnable() => Apply();

    private void OnValidate() => Apply();

    private void Apply()
    {
        var cam = GetComponent<Camera>();
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = fogColor;
        }

        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = fogColor;
        RenderSettings.fogDensity = fogDensity;

        if (!useAmbientTint) return;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = ambientColor;
    }
}
