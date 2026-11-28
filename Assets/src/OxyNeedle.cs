using UnityEngine;

/// <summary>
/// Крутит стрелку аналогового датчика кислорода по значению OxygenGauge.
/// Стрелка — отдельный объект модели OxyGauge (pivot в центре циферблата).
/// </summary>
[ExecuteAlways]
public class OxyNeedle : MonoBehaviour
{
    [SerializeField] private Transform needle;
    [SerializeField] private OxygenGauge gauge;

    [Tooltip("Угол стрелки при 0% кислорода (0 = вверх).")]
    [SerializeField] private float emptyAngle = 70f;
    [Tooltip("Угол стрелки при 100% кислорода.")]
    [SerializeField] private float fullAngle = -70f;
    [Tooltip("Сглаживание хода стрелки, градусов в секунду. 0 — мгновенно.")]
    [SerializeField] private float degreesPerSecond = 90f;

    private float targetAngle;
    private float currentAngle;

    public void Configure(Transform needleTransform, OxygenGauge oxygenGauge)
    {
        needle = needleTransform;
        gauge = oxygenGauge;
        currentAngle = targetAngle = AngleFor(gauge != null ? gauge.Oxygen : 100f);
        Apply();
    }

    private void OnEnable()
    {
        if (gauge == null) gauge = GetComponentInParent<OxygenGauge>();
        if (needle == null)
        {
            var t = transform.Find("Oxy_Needle");
            if (t != null) needle = t;
        }

        if (gauge != null)
        {
            gauge.OnOxygenChanged += OnOxygenChanged;
            currentAngle = targetAngle = AngleFor(gauge.Oxygen);
        }
        Apply();
    }

    private void OnDisable()
    {
        if (gauge != null) gauge.OnOxygenChanged -= OnOxygenChanged;
    }

    private void OnValidate()
    {
        if (needle == null)
        {
            var t = transform.Find("Oxy_Needle");
            if (t != null) needle = t;
        }
        if (gauge == null) gauge = GetComponentInParent<OxygenGauge>();
        targetAngle = AngleFor(gauge != null ? gauge.Oxygen : 100f);
        currentAngle = targetAngle;
        Apply();
    }

    private void OnOxygenChanged(float oxygen)
    {
        targetAngle = AngleFor(oxygen);
    }

    private float AngleFor(float oxygen)
    {
        float t = Mathf.Clamp01(oxygen / 100f);
        return Mathf.Lerp(emptyAngle, fullAngle, t);
    }

    private void Update()
    {
        if (needle == null) return;

        if (degreesPerSecond <= 0f || Mathf.Approximately(currentAngle, targetAngle))
        {
            currentAngle = targetAngle;
        }
        else
        {
            currentAngle = Mathf.MoveTowards(currentAngle, targetAngle, degreesPerSecond * Time.deltaTime);
        }
        Apply();
    }

    private void Apply()
    {
        if (needle == null) return;
        var e = needle.localEulerAngles;
        needle.localEulerAngles = new Vector3(e.x, currentAngle, e.z);
    }
}
