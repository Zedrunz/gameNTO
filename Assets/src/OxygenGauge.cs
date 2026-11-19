using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public class OxygenGauge : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Image с Image Type = Filled, Fill Method = Vertical, Fill Origin = Bottom")]
    [SerializeField] private Image fillImage;
    [SerializeField] private Text label;
    [SerializeField] private bool showPercentage = true;

    [Header("Oxygen")]
    [Range(0f, 100f)]
    [SerializeField] private float oxygen = 100f;
    public float Oxygen => oxygen;

    [Header("Drain Settings")]
    [SerializeField] private float minInterval = 15f;
    [SerializeField] private float maxInterval = 20f;
    [SerializeField] private float decreasePerTick = 1f;

    [Header("Color (optional)")]
    [SerializeField] private bool useColorGradient = true;
    [SerializeField] private Gradient colorGradient;

    [Header("Events")]
    public UnityEvent onOxygenChanged;
    public UnityEvent onOxygenEmpty;

    public event Action<float> OnOxygenChanged;
    public event Action OnOxygenEmpty;

    private float timer;
    private float nextInterval;
    private bool emptyFired;

    private void Awake()
    {
        if (colorGradient == null || colorGradient.colorKeys.Length == 0)
        {
            colorGradient = new Gradient();
            colorGradient.SetKeys(
                new GradientColorKey[]
                {
                    new GradientColorKey(new Color(0.90f, 0.20f, 0.20f), 0.00f),
                    new GradientColorKey(new Color(1.00f, 0.80f, 0.10f), 0.40f),
                    new GradientColorKey(new Color(0.20f, 0.90f, 0.40f), 1.00f)
                },
                new GradientAlphaKey[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f)
                }
            );
        }
    }

    private void Start()
    {
        ScheduleNext();
        UpdateUI();
    }

    private void Update()
    {
        if (oxygen <= 0f) return;

        timer += Time.deltaTime;
        if (timer >= nextInterval)
        {
            ScheduleNext();
            Decrease();
        }
    }

    private void ScheduleNext()
    {
        timer = 0f;
        nextInterval = UnityEngine.Random.Range(minInterval, maxInterval);
    }

    private void Decrease()
    {
        oxygen = Mathf.Max(0f, oxygen - decreasePerTick);
        UpdateUI();
        OnOxygenChanged?.Invoke(oxygen);
        onOxygenChanged?.Invoke();

        if (oxygen <= 0f && !emptyFired)
        {
            emptyFired = true;
            OnOxygenEmpty?.Invoke();
            onOxygenEmpty?.Invoke();
        }
    }

    private void UpdateUI()
    {
        if (fillImage != null)
        {
            fillImage.fillAmount = oxygen / 100f;
            if (useColorGradient)
                fillImage.color = colorGradient.Evaluate(oxygen / 100f);
        }

        if (label != null)
            label.text = showPercentage ? $"O2 {Mathf.RoundToInt(oxygen)}%" : "O2";
    }

    /// <summary>Добавить кислород (аптечка, бонус и т.п.)</summary>
    public void AddOxygen(float amount)
    {
        oxygen = Mathf.Clamp(oxygen + amount, 0f, 100f);
        if (oxygen > 0f) emptyFired = false;
        UpdateUI();
        OnOxygenChanged?.Invoke(oxygen);
        onOxygenChanged?.Invoke();
    }
}