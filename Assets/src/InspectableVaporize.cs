using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-50)]
[RequireComponent(typeof(Collider))]
public class InspectableVaporize : MonoBehaviour
{
    [Header("Клик")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private float maxDistance = 30f;
    [SerializeField] private LayerMask raycastMask = ~0;
    [SerializeField] private string[] clickThroughNames = { "ValveFrame" };

    [Header("Приближение")]
    [SerializeField] private float approachDistance = 0.5f;
    [SerializeField] private float approachDuration = 1f;
    [Range(0.1f, 1f)] [SerializeField] private float screenFill = 0.8f;

    [Header("Испарение")]
    [SerializeField] private float vaporDelay = 0.35f;
    [SerializeField] private float vaporDuration = 1.2f;

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    public static int ConsumedClickFrame { get; private set; } = -1;

    private readonly Dictionary<Renderer, Color> _baseColors = new Dictionary<Renderer, Color>();
    private Collider _collider;
    private Vector3 _worldSize;
    private float _fit = 1f;
    private bool _triggered;

    private void Awake()
    {
        _collider = GetComponent<Collider>();
        if (!targetCamera) targetCamera = Camera.main;
    }

    private void Start()
    {
        _worldSize = _collider.bounds.size;
        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            Material mat = r.sharedMaterial;
            if (!mat) continue;
            _baseColors[r] = mat.HasProperty(BaseColorId) ? mat.GetColor(BaseColorId) : mat.color;
        }
    }

    private void Update()
    {
        if (_triggered || !targetCamera || !Clicked()) return;
        if (!HitThisObject(targetCamera.ScreenPointToRay(PointerPosition()))) return;

        ConsumedClickFrame = Time.frameCount;
        StartCoroutine(Sequence());
    }

    public bool HitThisObject(Ray ray)
    {
        var hits = Physics.RaycastAll(ray, maxDistance, raycastMask, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (var hit in hits)
        {
            if (IsClickThrough(hit.collider.transform)) continue;
            return hit.collider.transform.IsChildOf(transform);
        }

        return false;
    }

    private bool IsClickThrough(Transform t)
    {
        for (; t != null; t = t.parent)
            for (int i = 0; i < clickThroughNames.Length; i++)
                if (t.name == clickThroughNames[i]) return true;

        return false;
    }

    private IEnumerator Sequence()
    {
        _triggered = true;
        QuestHints.DocumentCollected();
        var collector = GetComponent<Glubina.DocumentCollector>();
        if (collector != null) collector.Collect();
        Release();

        Vector3 startPos = transform.position;
        Vector3 startScale = transform.localScale;

        float halfHeight = approachDistance * Mathf.Tan(targetCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float biggestHalf = Mathf.Max(_worldSize.x, _worldSize.y, _worldSize.z) * 0.5f;
        _fit = Mathf.Clamp(halfHeight * screenFill / Mathf.Max(0.0001f, biggestHalf), 0.02f, 8f);
        Vector3 endScale = startScale * _fit;

        Transform cam = targetCamera.transform;
        for (float t = 0f; t < 1f; t += Time.deltaTime / approachDuration)
        {
            float p = EaseOut(t);
            transform.position = Vector3.Lerp(startPos, cam.TransformPoint(0f, 0f, approachDistance), p);
            transform.localScale = Vector3.Lerp(startScale, endScale, p);
            yield return null;
        }

        transform.position = cam.TransformPoint(0f, 0f, approachDistance);
        transform.localScale = endScale;

        yield return new WaitForSeconds(vaporDelay);
        yield return Evaporate();
    }

    private IEnumerator Evaporate()
    {
        Vector3 startPos = transform.position;
        Vector3 startScale = transform.localScale;
        float visualHeight = Mathf.Max(0.1f, _worldSize.y * _fit);
        float visualWidth = Mathf.Max(0.1f, _worldSize.x * _fit);
        float rise = visualHeight * 1.5f + 0.2f;
        float jitter = visualWidth * 0.08f;
        float seed = Random.value * 100f;

        for (float t = 0f; t < 1f; t += Time.deltaTime / vaporDuration)
        {
            float e = Mathf.Clamp01(t);
            Vector3 wobble = new Vector3(
                Mathf.PerlinNoise(seed, Time.time * 3f) - 0.5f,
                0f,
                Mathf.PerlinNoise(seed + 7f, Time.time * 3f) - 0.5f) * (jitter * (1f - e));

            transform.position = startPos + Vector3.up * (rise * e * e) + wobble;
            transform.localScale = startScale * (1f - e * 0.9f);
            SetFade(e);
            yield return null;
        }

        Destroy(gameObject);
    }

    private void Release()
    {
        _collider.enabled = false;
        transform.SetParent(null, true);

        var body = GetComponent<Rigidbody>();
        if (body)
        {
            body.isKinematic = true;
            body.detectCollisions = false;
        }

        foreach (var animator in GetComponentsInChildren<Animator>())
            animator.enabled = false;
    }

    private void SetFade(float fade)
    {
        var block = new MaterialPropertyBlock();
        foreach (var pair in _baseColors)
        {
            if (!pair.Key) continue;
            Color c = pair.Value;
            c.a *= 1f - Mathf.Clamp01(fade);
            block.Clear();
            block.SetColor(BaseColorId, c);
            block.SetColor(ColorId, c);
            pair.Key.SetPropertyBlock(block);
        }
    }

    private static float EaseOut(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - (1f - t) * (1f - t);
    }

    private static bool Clicked()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var mouse = UnityEngine.InputSystem.Mouse.current;
        return mouse != null && mouse.leftButton.wasPressedThisFrame;
#else
        return Input.GetMouseButtonDown(0);
#endif
    }

    private static Vector3 PointerPosition()
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        var mouse = UnityEngine.InputSystem.Mouse.current;
        return mouse != null ? mouse.position.ReadValue() : Vector3.zero;
#else
        return Input.mousePosition;
#endif
    }
}
