using UnityEngine;

[RequireComponent(typeof(Light))]
public class FlickerLight : MonoBehaviour
{
    [SerializeField] private float minIntensity = 0.12f;
    [SerializeField] private float maxIntensity = 0.45f;
    [SerializeField, Min(0.1f)] private float period = 4f;

    private Light targetLight;

    private void Awake()
    {
        targetLight = GetComponent<Light>();
        targetLight.intensity = maxIntensity;
    }

    private void Update()
    {
        float phase = Mathf.PingPong(Time.time * 2f / period, 1f);
        float t = Mathf.SmoothStep(0f, 1f, phase);
        targetLight.intensity = Mathf.Lerp(minIntensity, maxIntensity, t);
    }
}
