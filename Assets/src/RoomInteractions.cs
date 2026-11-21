using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class RoomInteractions : MonoBehaviour
{
    [SerializeField] private float pressDepth = 0.02f;
    [SerializeField] private float pressTime = 0.12f;
    [SerializeField] private float valveDoorAngle = 95f;
    [SerializeField] private float valveDoorTime = 0.7f;
    [SerializeField] private float focusTime = 0.55f;
    [SerializeField] private float focusDistance = 1.8f;

    private Camera cam;
    private readonly Dictionary<Collider, Transform> pressables = new Dictionary<Collider, Transform>();
    private readonly Dictionary<Collider, Vector3> pressDirs = new Dictionary<Collider, Vector3>();
    private readonly HashSet<Transform> busy = new HashSet<Transform>();
    private Transform valveDoorPivot;
    private Collider valveFrameCol;
    private float valveDoorSign = 1f;
    private bool valveDoorOpen;
    private bool valveDoorMoving;

    private Collider safeCol;
    private Vector3 safeFocusPoint;

    private enum CamState { Idle, MovingFocus, Focused, MovingBack }
    private CamState camState = CamState.Idle;
    private Vector3 savedCamPos;
    private Quaternion savedCamRot;
    private Vector3 fromPos, toPos;
    private Quaternion fromRot, toRot;
    private float camT;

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
        Transform roomCenterSource = null;
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name == "Room") roomCenterSource = t;
        Vector3 center = roomCenterSource != null ? roomCenterSource.position : Vector3.zero;
        var mc = roomCenterSource != null ? roomCenterSource.GetComponent<MeshFilter>() : null;
        if (mc != null) center = mc.sharedMesh.bounds.center;

        bool focusPointSet = false;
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
                if (t.name.StartsWith("SafeControl"))
                {
                    var r = t.GetComponent<Renderer>();
                    if (r != null)
                    {
                        if (!focusPointSet) { safeFocusPoint = r.bounds.center; focusPointSet = true; }
                        else safeFocusPoint = (safeFocusPoint + r.bounds.center) * 0.5f;
                    }
                }
            }
            else if (t.name == "Safe")
            {
                safeCol = AddBoxCollider(t);
            }
            else if (t.name == "ValveFrame")
            {
                valveFrameCol = AddBoxCollider(t);
                Debug.Log("RoomInteractions: valve frame collider ready");
            }
            else if (t.name == "ValveDoor")
            {
                var bc = AddBoxCollider(t);
                var pivot = MakeDoorPivot(t, bc);
                valveDoorPivot = pivot.pivot;
                valveDoorSign = pivot.sign;
                Debug.Log("RoomInteractions: valve door pivot ready");
            }
        }
        if (!focusPointSet && safeCol != null) safeFocusPoint = safeCol.bounds.center;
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

    static BoxCollider AddBoxCollider(Transform t)
    {
        var bc = t.GetComponent<BoxCollider>();
        if (bc == null) bc = t.gameObject.AddComponent<BoxCollider>();
        var mf = t.GetComponent<MeshFilter>();
        if (mf != null && mf.sharedMesh != null)
        {
            bc.center = mf.sharedMesh.bounds.center;
            bc.size = mf.sharedMesh.bounds.size;
        }
        return bc;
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

    (Transform pivot, float sign) MakeDoorPivot(Transform door, Collider col)
    {
        Bounds b = col.bounds;
        Transform frame = null;
        foreach (var t in door.parent.GetComponentsInChildren<Transform>(true))
            if (t.name == "ValveFrame") { frame = t; break; }
        Vector3 frameCenter = frame != null ? frame.GetComponent<Renderer>().bounds.center : b.center;
        float innerX = Mathf.Abs(b.min.x - frameCenter.x) < Mathf.Abs(b.max.x - frameCenter.x) ? b.min.x : b.max.x;
        Vector3 hinge = new Vector3(innerX, b.center.y, b.center.z);
        Vector3 axis = Vector3.up;
        Vector3 desired = (b.center - frameCenter).normalized;
        Vector3 r = b.center - hinge;
        float sign = Vector3.Dot(Vector3.Cross(axis, r), desired) >= 0f ? 1f : -1f;
        var go = new GameObject(door.name + "Pivot");
        go.transform.position = hinge;
        go.transform.rotation = door.parent.rotation;
        go.transform.SetParent(door.parent, true);
        door.SetParent(go.transform, true);
        Debug.Log("RoomInteractions: door hinge " + hinge + " sign " + sign);
        return (go.transform, sign);
    }

    bool IsFocusedOrMoving
    {
        get { return camState == CamState.MovingFocus || camState == CamState.Focused; }
    }

    void StartFocus()
    {
        if (cam == null) return;
        if (safeFocusPoint == Vector3.zero && safeCol != null) safeFocusPoint = safeCol.bounds.center;
        savedCamPos = cam.transform.position;
        savedCamRot = cam.transform.rotation;

        Vector3 look = safeFocusPoint;
        Vector3 dir = look - savedCamPos;
        dir.y = 0f;
        if (dir.sqrMagnitude < 0.01f) dir = cam.transform.forward;
        dir.Normalize();
        Vector3 target = look - dir * focusDistance;
        target.y = Mathf.Clamp(look.y, savedCamPos.y - 0.6f, savedCamPos.y + 0.6f);
        Quaternion targetRot = Quaternion.LookRotation(look - target, Vector3.up);

        fromPos = cam.transform.position;
        fromRot = cam.transform.rotation;
        toPos = target;
        toRot = targetRot;
        camT = 0f;
        camState = CamState.MovingFocus;
        Debug.Log("RoomInteractions: focus on safe");
    }

    void StartUnfocus()
    {
        if (cam == null) return;
        fromPos = cam.transform.position;
        fromRot = cam.transform.rotation;
        toPos = savedCamPos;
        toRot = savedCamRot;
        camT = 0f;
        camState = CamState.MovingBack;
        Debug.Log("RoomInteractions: unfocus");
    }

    void Update()
    {
        if (cam == null) cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();

        if (camState == CamState.Focused)
        {
            bool esc = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            bool rmb = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
            if (esc || rmb) { StartUnfocus(); return; }
        }

        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && cam != null &&
            (camState == CamState.Idle || camState == CamState.Focused))
        {
            if (InspectableVaporize.ConsumedClickFrame == Time.frameCount) return;
            Vector2 pos = Mouse.current.position.ReadValue();
            Debug.Log("RoomInteractions: click at " + pos);
            Ray ray = cam.ScreenPointToRay(pos);
            if (Physics.Raycast(ray, out RaycastHit hit, 200f))
            {
                if (safeCol != null && hit.collider == safeCol)
                {
                    if (camState == CamState.Focused) StartUnfocus();
                    else StartFocus();
                    return;
                }
                if (valveDoorPivot != null &&
                    (hit.collider == valveFrameCol || hit.collider.transform.IsChildOf(valveDoorPivot)))
                {
                    Debug.Log("RoomInteractions: valve door click");
                    if (!valveDoorMoving) StartCoroutine(ToggleValveDoor());
                    return;
                }
                if (pressables.TryGetValue(hit.collider, out var part))
                {
                    if (part.name.StartsWith("SafeControl") && camState != CamState.Focused)
                    {
                        StartFocus();
                        return;
                    }
                    if (!busy.Contains(part)) StartCoroutine(Press(part, pressDirs[hit.collider]));
                }
            }
        }
    }

    void LateUpdate()
    {
        if (cam == null) return;
        switch (camState)
        {
            case CamState.MovingFocus:
            case CamState.MovingBack:
                camT += Time.deltaTime / Mathf.Max(0.1f, focusTime);
                float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(camT));
                cam.transform.position = Vector3.Lerp(fromPos, toPos, s);
                cam.transform.rotation = Quaternion.Slerp(fromRot, toRot, s);
                if (camT >= 1f)
                {
                    cam.transform.position = toPos;
                    cam.transform.rotation = toRot;
                    camState = camState == CamState.MovingFocus ? CamState.Focused : CamState.Idle;
                }
                break;
            case CamState.Focused:
                cam.transform.position = toPos;
                cam.transform.rotation = toRot;
                break;
        }
    }

    void OnDisable()
    {
        if ((camState == CamState.MovingFocus || camState == CamState.Focused) && cam != null)
        {
            cam.transform.position = savedCamPos;
            cam.transform.rotation = savedCamRot;
            camState = CamState.Idle;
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

    IEnumerator ToggleValveDoor()
    {
        valveDoorMoving = true;
        float start = valveDoorOpen ? valveDoorAngle * valveDoorSign : 0f;
        float target = valveDoorOpen ? 0f : valveDoorAngle * valveDoorSign;
        Vector3 localAxis = valveDoorPivot != null ? valveDoorPivot.InverseTransformDirection(Vector3.up) : Vector3.up;
        float k = 0f;
        while (k < 1f)
        {
            k += Time.deltaTime / Mathf.Max(0.1f, valveDoorTime);
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k));
            if (valveDoorPivot != null)
                valveDoorPivot.localRotation = Quaternion.AngleAxis(Mathf.Lerp(start, target, t), localAxis);
            yield return null;
        }
        if (valveDoorPivot != null)
            valveDoorPivot.localRotation = Quaternion.AngleAxis(target, localAxis);
        valveDoorOpen = !valveDoorOpen;
        valveDoorMoving = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoBootstrap()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        if (scene.name == "Menu") return;
        if (FindAnyObjectByType<RoomInteractions>() != null) return;
        var go = new GameObject("Interactions");
        go.AddComponent<RoomInteractions>();
    }
}