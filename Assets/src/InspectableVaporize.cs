using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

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

    [Header("Уход под игрока")]
    [SerializeField] private float cameraHoldTime = 0.15f;
    [SerializeField] private float diveDuration = 0.45f;
    [SerializeField] private float underPlayerDepth = 2.2f;

    public static int ConsumedClickFrame { get; private set; } = -1;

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
        _worldSize = WorldSize(_collider);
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
        Quaternion startRot = transform.rotation;
        Vector3 startScale = transform.localScale;

        float halfHeight = approachDistance * Mathf.Tan(targetCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float biggestHalf = Mathf.Max(_worldSize.x, _worldSize.y, _worldSize.z) * 0.5f;
        _fit = Mathf.Clamp(halfHeight * screenFill / Mathf.Max(0.0001f, biggestHalf), 0.02f, 8f);
        Vector3 endScale = startScale * _fit;

        Transform cam = targetCamera.transform;
        for (float t = 0f; t < 1f; t += Time.deltaTime / approachDuration)
        {
            float p = EaseOut(t);
            transform.position = Vector3.Lerp(startPos, HeldPosition(cam), p);
            transform.rotation = Quaternion.Slerp(startRot, HeldRotation(cam), p);
            transform.localScale = Vector3.Lerp(startScale, endScale, p);
            yield return null;
        }

        transform.position = HeldPosition(cam);
        transform.rotation = HeldRotation(cam);
        transform.localScale = endScale;

        float hold = 0f;
        while (hold < cameraHoldTime)
        {
            hold += Time.deltaTime;
            transform.position = HeldPosition(cam);
            transform.rotation = HeldRotation(cam);
            yield return null;
        }

        Vector3 diveStart = transform.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, diveDuration))
        {
            float p = t * t;
            transform.position = Vector3.Lerp(diveStart, UnderPlayer(cam), p);
            yield return null;
        }

        Destroy(gameObject);
    }

    private Vector3 HeldPosition(Transform cam)
    {
        return cam.TransformPoint(0f, -0.04f, approachDistance);
    }

    private static Quaternion HeldRotation(Transform cam)
    {
        return cam.rotation;
    }

    private Vector3 UnderPlayer(Transform cam)
    {
        Vector3 forward = cam.forward;
        forward.y = 0f;
        forward = forward.sqrMagnitude > 0.001f ? forward.normalized : cam.right;
        return cam.position - Vector3.up * underPlayerDepth + forward * 0.25f;
    }

    private static Vector3 WorldSize(Collider col)
    {
        var mf = col.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
            return Vector3.Scale(mf.sharedMesh.bounds.size, col.transform.lossyScale);
        return col.bounds.size;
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

    private static float EaseOut(float t)
    {
        t = Mathf.Clamp01(t);
        return 1f - (1f - t) * (1f - t);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "Menu") return;

        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!IsPaperName(t.name) || t.GetComponent<InspectableVaporize>() != null) continue;

                if (t.GetComponent<Collider>() == null)
                {
                    var mf = t.GetComponent<MeshFilter>();
                    var bc = t.gameObject.AddComponent<BoxCollider>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        bc.center = mf.sharedMesh.bounds.center;
                        bc.size = mf.sharedMesh.bounds.size;
                    }
                }

                t.gameObject.AddComponent<InspectableVaporize>();
            }
        }
    }

    private static bool IsPaperName(string n)
    {
        if (n.StartsWith("list", System.StringComparison.OrdinalIgnoreCase)) return true;
        return n.IndexOf("paper", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
               n.IndexOf("бумаг", System.StringComparison.OrdinalIgnoreCase) >= 0;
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
