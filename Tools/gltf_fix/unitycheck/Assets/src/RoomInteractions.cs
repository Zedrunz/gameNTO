using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class RoomInteractions : MonoBehaviour
{
    [SerializeField] private float pressDepth = 0.02f;
    [SerializeField] private float pressTime = 0.12f;
    [SerializeField] private float doorOpenAngle = -100f;
    [SerializeField] private float doorOpenTime = 0.7f;

    private Camera cam;
    private Transform roomCenterSource;
    private readonly Dictionary<Collider, Transform> pressables = new Dictionary<Collider, Transform>();
    private readonly Dictionary<Collider, Vector3> pressDirs = new Dictionary<Collider, Vector3>();
    private readonly HashSet<Transform> busy = new HashSet<Transform>();
    private Transform door;
    private Transform doorPivot;
    private Collider bodyCol;
    private bool doorOpen;
    private bool doorMoving;

    void Start()
    {
        cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        Debug.Log("RoomInteractions: cam=" + (cam != null ? cam.name : "NULL"));
        Transform root = null;
        foreach (var go in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
        {
            var t = FindDeep(go.transform, "Room");
            if (t != null) { root = go.transform; break; }
        }
        if (root == null)
        {
            Debug.LogWarning("RoomInteractions: room model not found in scene");
            return;
        }
        Debug.Log("RoomInteractions: model root=" + root.name);
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Room") roomCenterSource = t;
        }
        Vector3 center = roomCenterSource != null ? roomCenterSource.position : Vector3.zero;
        var mc = roomCenterSource != null ? roomCenterSource.GetComponent<MeshFilter>() : null;
        if (mc != null) center = mc.sharedMesh.bounds.center;

        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            if (IsPressableName(t.name))
            {
                var col = t.GetComponent<MeshCollider>();
                if (col == null)
                {
                    col = t.gameObject.AddComponent<MeshCollider>();
                    col.convex = false;
                }
                pressables[col] = t;
                pressDirs[col] = ComputePressDir(t, center);
            }
            else if (t.name == "LockerDoor")
            {
                door = t;
                var bc = t.GetComponent<BoxCollider>();
                if (bc == null) bc = t.gameObject.AddComponent<BoxCollider>();
                var mf = t.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    bc.center = mf.sharedMesh.bounds.center;
                    bc.size = mf.sharedMesh.bounds.size;
                }
                SetupDoorPivot(bc);
                Debug.Log("RoomInteractions: door pivot ready");
            }
            else if (t.name == "Locker")
            {
                var bc = t.GetComponent<BoxCollider>();
                if (bc == null) bc = t.gameObject.AddComponent<BoxCollider>();
                var mf = t.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null)
                {
                    bc.center = mf.sharedMesh.bounds.center;
                    bc.size = mf.sharedMesh.bounds.size;
                }
                bodyCol = bc;
            }
        }
    }

    static bool IsPressableName(string n)
    {
        return n.StartsWith("ButtonSwitch") || n.StartsWith("ValveBar") || n.StartsWith("SafeControl");
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var r = FindDeep(t.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    Vector3 ComputePressDir(Transform t, Vector3 roomCenter)
    {
        var mf = t.GetComponent<MeshFilter>();
        if (mf == null || mf.sharedMesh == null) return t.up * -pressDepth;
        Vector3 size = mf.sharedMesh.bounds.size;
        int thin = 0;
        if (size.y < size[thin]) thin = 1;
        if (size.z < size[thin]) thin = 2;
        Vector3 axisWorld = t.TransformDirection(thin == 0 ? Vector3.right : thin == 1 ? Vector3.up : Vector3.forward).normalized;
        float sign = Vector3.Dot(t.position - roomCenter, axisWorld) >= 0f ? 1f : -1f;
        Vector3 worldDir = axisWorld * sign;
        return t.InverseTransformDirection(worldDir) * pressDepth;
    }

    void SetupDoorPivot(Collider col)
    {
        Bounds b = col.bounds;
        Vector3 hinge = new Vector3(b.min.x, b.center.y, b.center.z);
        var go = new GameObject("LockerDoorPivot");
        go.transform.position = hinge;
        go.transform.rotation = Quaternion.identity;
        go.transform.SetParent(door.parent, true);
        doorPivot = go.transform;
        door.SetParent(doorPivot, true);
    }

    void Update()
    {
        if (cam == null) cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && cam != null)
        {
            Vector2 pos = Mouse.current.position.ReadValue();
            Debug.Log("RoomInteractions: click at " + pos);
            Ray ray = cam.ScreenPointToRay(pos);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f))
            {
                if (door != null && doorPivot != null &&
                    (hit.collider.transform.IsChildOf(doorPivot) || hit.collider == bodyCol))
                {
                    Debug.Log("RoomInteractions: door click");
                    if (!doorMoving) StartCoroutine(ToggleDoor());
                    return;
                }
                if (pressables.TryGetValue(hit.collider, out var part))
                {
                    if (!busy.Contains(part)) StartCoroutine(Press(part, pressDirs[hit.collider]));
                }
            }
        }
    }

    IEnumerator Press(Transform t, Vector3 localDir)
    {
        busy.Add(t);
        Vector3 p0 = t.localPosition;
        float half = Mathf.Max(0.02f, pressTime * 0.5f);
        float k = 0f;
        while (k < 1f)
        {
            k += Time.deltaTime / half;
            t.localPosition = p0 + localDir * Mathf.Clamp01(k);
            yield return null;
        }
        k = 0f;
        while (k < 1f)
        {
            k += Time.deltaTime / half;
            t.localPosition = p0 + localDir * (1f - Mathf.Clamp01(k));
            yield return null;
        }
        t.localPosition = p0;
        busy.Remove(t);
    }

    IEnumerator ToggleDoor()
    {
        doorMoving = true;
        float from = doorOpen ? doorOpenAngle : 0f;
        float to = doorOpen ? 0f : doorOpenAngle;
        var fromRot = Quaternion.Euler(0f, from, 0f);
        var toRot = Quaternion.Euler(0f, to, 0f);
        float k = 0f;
        while (k < 1f)
        {
            k += Time.deltaTime / Mathf.Max(0.1f, doorOpenTime);
            doorPivot.localRotation = Quaternion.Slerp(fromRot, toRot, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k)));
            yield return null;
        }
        doorPivot.localRotation = toRot;
        doorOpen = !doorOpen;
        doorMoving = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoBootstrap()
    {
        if (FindObjectOfType<RoomInteractions>() == null)
        {
            var go = new GameObject("Interactions");
            go.AddComponent<RoomInteractions>();
        }
    }
}