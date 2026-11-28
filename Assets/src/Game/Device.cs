using UnityEngine;

namespace Glubina
{
    /// <summary>
    /// Р’РёР·СѓР°Р»СЊРЅР°СЏ РѕР±РѕР»РѕС‡РєР° РѕРґРЅРѕРіРѕ СѓСЃС‚СЂРѕР№СЃС‚РІР° РёР· РґР°РЅРЅС‹С…. РРіСЂРѕРІС‹С… РїСЂР°РІРёР» РЅРµС‚:
    /// С‡С‚Рѕ Р·РЅР°С‡РёС‚ РєР»РёРє, СЂРµС€Р°РµС‚ GameSession.
    /// </summary>
    public class Device : MonoBehaviour
    {
        public DeviceConfig Config { get; private set; }
        public GameSession Session { get; private set; }

        private Renderer[] renderers;
        private bool highlighted;

        public void Setup(GameSession session, DeviceConfig config)
        {
            Session = session;
            Config = config;
            renderers = GetComponentsInChildren<Renderer>(true);
            if (Session != null) Session.Register(config.id, this);
        }

        public void SetVisible(bool visible)
        {
            foreach (var r in renderers)
                if (r != null) r.enabled = visible;
            foreach (var c in GetComponentsInChildren<Collider>(true))
                if (c != null) c.enabled = visible;
        }

        public void SetHighlight(bool on)
        {
            if (highlighted == on) return;
            highlighted = on;
            foreach (var r in renderers)
            {
                if (r == null) continue;
                var mpb = new MaterialPropertyBlock();
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_EmissionColor", on ? new Color(0.35f, 0.6f, 0.25f) : Color.black);
                r.SetPropertyBlock(mpb);
            }
        }

        public void OpenVisual()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name.ToLowerInvariant().Contains("door"))
                    t.localRotation = Quaternion.Euler(0f, -95f, 0f);
            }
        }
    }

    /// <summary>
    /// РЎРѕР±РёСЂР°РµС‚ СѓСЃС‚СЂРѕР№СЃС‚РІР° РїРѕ РґР°РЅРЅС‹Рј. Р•СЃР»Рё РѕР±СЉРµРєС‚Р° СЃ С‚Р°РєРёРј РёРјРµРЅРµРј РЅРµС‚ РІ СЃС†РµРЅРµ,
    /// СЃРѕР·РґР°С‘С‚СЃСЏ РїСЂРёРјРёС‚РёРІ РёР· Р±Р»РѕРєР° spawn вЂ” С‚Р°Рє РЅРѕРІС‹Р№ СЌР»РµРјРµРЅС‚ РґРѕР±Р°РІР»СЏРµС‚СЃСЏ С‚РѕР»СЊРєРѕ РїСЂР°РІРєРѕР№ JSON.
    /// </summary>
    public static class DeviceFactory
    {
        public static void BuildAll(GameSession session)
        {
            var cfg = session.Config;
            var root = new GameObject("Devices").transform;

            foreach (var d in cfg.devices)
            {
                GameObject go = null;

                // 1) РЇРІРЅС‹Р№ РѕР±СЉРµРєС‚ СЃС†РµРЅС‹ СЃ СЌС‚РёРј РёРјРµРЅРµРј.
                if (!string.IsNullOrEmpty(d.objectName))
                {
                    var found = GameObject.Find(d.objectName);
                    if (found != null) go = found;
                }

                // 2) РЎРѕР±СЃС‚РІРµРЅРЅР°СЏ РєРѕРЅСЃРѕР»СЊ РёР· РґР°РЅРЅС‹С… (РґР»СЏ РЅРѕРІС‹С… СЌР»РµРјРµРЅС‚РѕРІ Рё РјРµР»РєРёС… РєРЅРѕРїРѕРє).
                if (go == null && d.spawn != null && d.spawn.sx > 0f)
                    go = DeviceVisuals.Build(d, root);

                if (go == null) continue;

                if (go.GetComponent<Collider>() == null)
                {
                    var bc = go.AddComponent<BoxCollider>();
                    var mf = go.GetComponent<MeshFilter>();
                    if (mf != null && mf.sharedMesh != null)
                    {
                        bc.center = mf.sharedMesh.bounds.center;
                        bc.size = mf.sharedMesh.bounds.size * 1.05f;
                    }
                }

                var dev = go.GetComponent<Device>();
                if (dev == null) dev = go.AddComponent<Device>();
                dev.Setup(session, d);

                if (d.kind == DeviceKinds.BreachPatch) dev.SetVisible(false);
            }
        }

    }
}
