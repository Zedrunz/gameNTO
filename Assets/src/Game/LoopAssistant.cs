using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Glubina
{
    public struct LoopAdvice
    {
        public string Text;
        public string DeviceId;
        public string ObjectName;

        public LoopAdvice(string text, string deviceId = "", string objectName = "")
        {
            Text = text;
            DeviceId = deviceId;
            ObjectName = objectName;
        }

        public string Signature => DeviceId + "|" + ObjectName + "|" + Text;
    }

    public static class LoopAdvisor
    {
        public static LoopAdvice Evaluate(GameConfig cfg, ShipState state, int digitsCollected,
            bool safeOpened, bool exitOpened, Func<string, bool> isCollected)
        {
            if (exitOpened)
                return new LoopAdvice("Цикл завершён: документы у вас, шлюз открыт.");

            if (state.breachOpen)
                return new LoopAdvice("Пробоина на правой стене. Закройте её заплаткой: кислород и давление уходят быстрее.", "breachPatch");

            if (state.oxygen <= cfg.ship.oxygen.critical)
            {
                if (!state.valveOpen)
                    return new LoopAdvice("Кислород на исходе. Срочно откройте вентиль на зелёной консоли.", "airValve");
                if (cfg.devices.Exists(d => d.id == "supplyCrate"))
                    return new LoopAdvice("Вентиль открыт. Если воздуха всё ещё мало, возьмите баллон из ящика.", "supplyCrate");
            }

            if (!state.reactorOn)
            {
                if (state.elapsed < 20f && !state.valveOpen)
                    return new LoopAdvice("Кислород уходит постоянно. Начните с вентиля на зелёной консоли.", "airValve");

                if (state.pressure < cfg.ship.reactor.minPressure)
                {
                    if (!state.compressorOn)
                        return new LoopAdvice("Давления мало для реактора. Включите компрессор и следите за кислородом.", "compressor");
                    return new LoopAdvice("Компрессор работает. Дождитесь давления " +
                        cfg.ship.reactor.minPressure.ToString("0") + "% и запускайте реактор.", "reactorSwitch");
                }

                return new LoopAdvice("Давления достаточно. Запустите реактор на бирюзовой консоли.", "reactorSwitch");
            }

            if (digitsCollected < cfg.documents.Count)
            {
                foreach (var doc in cfg.documents)
                {
                    if (doc == null || string.IsNullOrEmpty(doc.objectName) || isCollected(doc.objectName)) continue;
                    int left = cfg.documents.Count - digitsCollected;
                    return new LoopAdvice("Найдите документ с цифрой кода. Осталось: " + left + ".", "", doc.objectName);
                }
            }

            if (!safeOpened)
            {
                string code = string.Join("", cfg.documents.ConvertAll(d => d.digit).ToArray());
                return new LoopAdvice("Все цифры собраны. Введите в сейф код " + code + ".", "documentSafe");
            }

            return new LoopAdvice("Сейф открыт, реактор работает. Подойдите к шлюзу и завершите цикл.", "exitDoor");
        }
    }

    public class LoopAssistant : MonoBehaviour
    {
        public static LoopAssistant Instance { get; private set; }

        private GameSession session;
        private Func<string, bool> isCollected;
        private LoopAdvice current;
        private bool hasCurrent;
        private float refreshClock;
        private Vector3 baseLocalPosition;
        private Material eyeMaterial;
        private Device highlightedDevice;
        private GameObject highlightedObject;
        private Renderer[] highlightedRenderers;
        private Coroutine highlightRoutine;

        private void Awake()
        {
            Instance = this;
        }

        public void Setup(GameSession gameSession)
        {
            session = gameSession;
            isCollected = session.IsDocumentCollected;
            BuildDrone();
            Refresh(true);
        }

        private void Update()
        {
            if (session == null || session.State == null) return;

            refreshClock -= Time.deltaTime;
            if (refreshClock <= 0f)
            {
                refreshClock = 0.6f;
                Refresh(false);
            }

            float bob = Mathf.Sin(Time.time * 2.6f) * 0.025f;
            transform.localPosition = baseLocalPosition + new Vector3(0f, bob, 0f);
            transform.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.time * 1.3f) * 5f, 0f);
            if (eyeMaterial != null)
            {
                float pulse = 0.65f + Mathf.Sin(Time.time * 4f) * 0.2f;
                eyeMaterial.SetColor("_EmissionColor", new Color(0.25f * pulse, 0.85f * pulse, 1f * pulse));
            }
        }

        public void RequestHint()
        {
            Refresh(true);
        }

        private void Refresh(bool force)
        {
            if (session == null || session.State == null || session.Config == null) return;
            var advice = LoopAdvisor.Evaluate(session.Config, session.State, session.DigitsCollected,
                session.SafeOpened, session.ExitOpened, isCollected);
            if (!force && hasCurrent && advice.Signature == current.Signature) return;

            current = advice;
            hasCurrent = true;
            if (session.Hud != null) session.Hud.SetAssistantText(current.Text);
            PulseTarget(current);
        }

        private void BuildDrone()
        {
            var camera = Camera.main;
            if (camera == null) return;

            transform.SetParent(camera.transform, false);
            baseLocalPosition = new Vector3(0.58f, -0.34f, 1.55f);
            transform.localPosition = baseLocalPosition;
            transform.localScale = Vector3.one;

            var bodyMat = MakeMaterial("bot_body", new Color(0.12f, 0.15f, 0.17f));
            var trimMat = MakeMaterial("bot_trim", new Color(0.42f, 0.55f, 0.58f));
            eyeMaterial = MakeMaterial("bot_eye", new Color(0.2f, 0.75f, 0.9f));
            eyeMaterial.EnableKeyword("_EMISSION");
            eyeMaterial.SetColor("_EmissionColor", new Color(0.25f, 0.85f, 1f));

            Primitive(PrimitiveType.Sphere, Vector3.zero, new Vector3(0.2f, 0.13f, 0.16f), bodyMat);
            Primitive(PrimitiveType.Cube, new Vector3(-0.17f, 0f, 0f), new Vector3(0.12f, 0.045f, 0.08f), trimMat);
            Primitive(PrimitiveType.Cube, new Vector3(0.17f, 0f, 0f), new Vector3(0.12f, 0.045f, 0.08f), trimMat);
            Primitive(PrimitiveType.Cylinder, new Vector3(-0.17f, -0.065f, 0f), new Vector3(0.055f, 0.045f, 0.055f), trimMat);
            Primitive(PrimitiveType.Cylinder, new Vector3(0.17f, -0.065f, 0f), new Vector3(0.055f, 0.045f, 0.055f), trimMat);
            Primitive(PrimitiveType.Cube, new Vector3(0f, 0.1f, 0f), new Vector3(0.02f, 0.09f, 0.02f), trimMat);
            Primitive(PrimitiveType.Sphere, new Vector3(0f, 0f, -0.145f), new Vector3(0.075f, 0.05f, 0.025f), eyeMaterial);

            var collider = gameObject.AddComponent<SphereCollider>();
            collider.radius = 0.23f;
        }

        private Renderer Primitive(PrimitiveType type, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = "BotPart";
            go.transform.SetParent(transform, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.sharedMaterial = material;
            var collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            return renderer;
        }

        private static Material MakeMaterial(string name, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            material.color = color;
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.45f);
            return material;
        }

        private void PulseTarget(LoopAdvice advice)
        {
            ClearHighlight();
            if (highlightRoutine != null) StopCoroutine(highlightRoutine);

            if (!string.IsNullOrEmpty(advice.DeviceId) && session != null)
                highlightedDevice = session.GetDevice(advice.DeviceId);
            else if (!string.IsNullOrEmpty(advice.ObjectName))
            {
                highlightedObject = GameObject.Find(advice.ObjectName);
                if (highlightedObject != null)
                    highlightedRenderers = highlightedObject.GetComponentsInChildren<Renderer>(true);
            }

            if (highlightedDevice == null && highlightedObject == null) return;
            SetHighlight(true);
            highlightRoutine = StartCoroutine(HighlightFor(1.8f));
        }

        private IEnumerator HighlightFor(float seconds)
        {
            yield return new WaitForSeconds(seconds);
            ClearHighlight();
            highlightRoutine = null;
        }

        private void SetHighlight(bool on)
        {
            if (highlightedDevice != null)
            {
                highlightedDevice.SetHighlight(on);
                return;
            }
            if (highlightedRenderers == null) return;
            foreach (var renderer in highlightedRenderers)
            {
                if (renderer == null) continue;
                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                block.SetColor("_EmissionColor", on ? new Color(0.25f, 0.65f, 0.3f) : Color.black);
                renderer.SetPropertyBlock(block);
            }
        }

        private void ClearHighlight()
        {
            if (highlightedDevice != null || highlightedObject != null) SetHighlight(false);
            highlightedDevice = null;
            highlightedObject = null;
            highlightedRenderers = null;
        }

        private void OnDestroy()
        {
            ClearHighlight();
            if (Instance == this) Instance = null;
            if (eyeMaterial != null) Destroy(eyeMaterial);
        }
    }
}
