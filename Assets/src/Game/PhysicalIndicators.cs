using System.Collections.Generic;
using UnityEngine;

namespace Glubina
{
    /// <summary>
    /// Физические лампы приборов: сегменты шкалы кислорода на панели 3д,
    /// ряд ламп давления на компрессоре, лампы реактора и слоты документов на сейфе.
    /// Материал создаётся один раз, цвет меняется через MaterialPropertyBlock.
    /// </summary>
    public sealed class PhysicalIndicators : MonoBehaviour
    {
        private static readonly string[] OxygenSegmentNames =
        {
            "Oxy_Segment_1", "Oxy_Segment_2", "Oxy_Segment_3", "Oxy_Segment_4"
        };

        private static readonly Color Green = new Color(0.36f, 0.86f, 0.42f);
        private static readonly Color Amber = new Color(0.95f, 0.72f, 0.25f);
        private static readonly Color Red = new Color(0.9f, 0.3f, 0.28f);
        private static readonly Color Dark = new Color(0.035f, 0.045f, 0.05f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private GameSession session;
        private Renderer[] oxySegments = new Renderer[0];
        private readonly List<Lamp> pressureLamps = new List<Lamp>(4);
        private Lamp reactorPower;
        private Lamp reactorAlarm;
        private readonly List<Lamp> documentLamps = new List<Lamp>(3);
        private MaterialPropertyBlock block;

        private Material lampMaterial;
        private bool devicesBuilt;

        public void Setup(GameSession s)
        {
            session = s;
            block = new MaterialPropertyBlock();
            lampMaterial = MakeEmissiveMaterial();
            oxySegments = FindOxygenSegments();
            if (oxySegments.Length == 0) return;

            for (int i = 0; i < oxySegments.Length; i++)
            {
                if (oxySegments[i] == null) continue;
                oxySegments[i].sharedMaterial = lampMaterial;
            }
        }

        private static Renderer[] FindOxygenSegments()
        {
            var found = new List<Renderer>(4);
            for (int i = 0; i < OxygenSegmentNames.Length; i++)
            {
                var go = GameObject.Find(OxygenSegmentNames[i]);
                Renderer r = go != null ? go.GetComponent<Renderer>() : null;
                if (r == null)
                {
                    var all = Resources.FindObjectsOfTypeAll<Renderer>();
                    for (int k = 0; k < all.Length; k++)
                    {
                        if (all[k] != null && all[k].name == OxygenSegmentNames[i])
                        {
                            r = all[k];
                            break;
                        }
                    }
                }
                found.Add(r);
            }
            return found.ToArray();
        }

        /// <summary>Вызывается из GameHud.Tick каждый кадр.</summary>
        public void Tick(GameSession s, ShipState state)
        {
            if (session == null) session = s;
            if (session == null || state == null) return;

            // Приборы строятся в GameSession.Start уже после Hud.Build,
            // поэтому лампы вешаем при первом кадре, когда устройства зарегистрированы.
            if (!devicesBuilt) BuildDeviceLamps();

            ApplyOxygen(session);
            ApplyPressure(session);
            ApplyReactor(session, state);
            ApplyDocuments(session);
        }

        // ---------------- кислород: сегменты штатной панели 3д ----------------

        private void ApplyOxygen(GameSession s)
        {
            if (oxySegments == null || oxySegments.Length == 0) return;

            float level = Mathf.Clamp01(s.OxygenPercent);
            int litCount = Mathf.CeilToInt(level * 4f);
            Color lit = litCount >= 3 ? Green : litCount == 2 ? Amber : Red;

            bool critical = level < 0.15f && litCount > 0;
            bool blinkOff = critical && Mathf.PingPong(Time.time * 3f, 1f) > 0.5f;

            for (int i = 0; i < oxySegments.Length; i++)
            {
                if (oxySegments[i] == null) continue;
                bool on = i < litCount;
                if (on && i == 0 && blinkOff) on = false;
                SetRendererColor(oxySegments[i], on ? lit : Dark, on ? 2.2f : 0f);
            }
        }

        // ---------------- давление: ряд ламп на компрессоре ----------------

        private void ApplyPressure(GameSession s)
        {
            if (pressureLamps.Count == 0) return;

            float level = Mathf.Clamp01(s.PressurePercent);
            int litCount = Mathf.CeilToInt(level * pressureLamps.Count);
            Color lit = litCount >= 3 ? Green : litCount == 2 ? Amber : Red;
            bool critical = level < 0.15f && litCount > 0;
            bool blinkOff = critical && Mathf.PingPong(Time.time * 3f, 1f) > 0.5f;

            for (int i = 0; i < pressureLamps.Count; i++)
            {
                bool on = i < litCount;
                if (on && i == 0 && blinkOff) on = false;
                SetLamp(pressureLamps[i], on ? lit : Dark, on ? 2.2f : 0f);
            }
        }

        // ---------------- реактор: питание и авария ----------------

        private void ApplyReactor(GameSession s, ShipState state)
        {
            bool alarm = state.breachOpen || state.pressure <= s.Config.ship.reactor.shutdownPressure;
            SetLamp(reactorPower, state.reactorOn ? Green : Dark, state.reactorOn ? 2.0f : 0f);

            bool blink = alarm && Mathf.PingPong(Time.time * 2.4f, 1f) > 0.5f;
            SetLamp(reactorAlarm, alarm && !blink ? Red : Dark, alarm && !blink ? 2.2f : 0f);
        }

        // ---------------- документы: три слота на сейфе ----------------

        private void ApplyDocuments(GameSession s)
        {
            int collected = Mathf.Clamp(s.DigitsCollected, 0, documentLamps.Count);
            for (int i = 0; i < documentLamps.Count; i++)
                SetLamp(documentLamps[i], i < collected ? Green : Dark, i < collected ? 2.0f : 0f);
        }

        // ---------------- сборка ламп ----------------

        private void BuildDeviceLamps()
        {
            if (!BuildPressureLamps()) return; // ждём появления устройств

            BuildReactorLamps();
            BuildDocumentSlots();
            devicesBuilt = true;
        }

        private bool BuildPressureLamps()
        {
            var compressor = session.GetDevice("compressor");
            if (compressor == null) return false;

            float[] x = { -0.24f, -0.08f, 0.08f, 0.24f };
            for (int i = 0; i < x.Length; i++)
                pressureLamps.Add(CreateLamp(compressor.transform, "PressureLamp_" + (i + 1),
                    new Vector3(x[i], 0.32f, 0.10f), Quaternion.identity, 0.13f));
            return true;
        }

        private void BuildReactorLamps()
        {
            var reactor = session.GetDevice("reactorSwitch");
            if (reactor == null) return;

            reactorPower = CreateLamp(reactor.transform, "ReactorPowerLamp",
                new Vector3(-0.17f, 0.30f, 0.10f), Quaternion.identity, 0.15f);
            reactorAlarm = CreateLamp(reactor.transform, "ReactorAlarmLamp",
                new Vector3(0.17f, 0.30f, 0.10f), Quaternion.identity, 0.15f);
        }

        private void BuildDocumentSlots()
        {
            var safe = session.GetDevice("documentSafe");
            if (safe == null) return;

            Bounds bounds = default;
            bool hasBounds = false;
            foreach (var r in safe.GetComponentsInChildren<Renderer>())
            {
                if (r == null) continue;
                if (!hasBounds) { bounds = r.bounds; hasBounds = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (!hasBounds) return;

            var anchor = new GameObject("DocumentSlots");
            anchor.transform.SetParent(safe.transform, true);
            anchor.transform.SetPositionAndRotation(
                new Vector3(bounds.center.x, bounds.max.y + 0.06f, bounds.center.z),
                Quaternion.identity);

            var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            strip.name = "DocumentSlotStrip";
            strip.transform.SetParent(anchor.transform, false);
            strip.transform.localScale = new Vector3(0.42f, 0.02f, 0.13f);
            strip.GetComponent<Renderer>().sharedMaterial = MakeMaterial("IndicatorBezel", new Color(0.12f, 0.13f, 0.14f));
            Object.Destroy(strip.GetComponent<Collider>());

            for (int i = 0; i < 3; i++)
                documentLamps.Add(CreateLamp(anchor.transform, "DocumentLamp_" + (i + 1),
                    new Vector3((i - 1) * 0.13f, 0.02f, 0f), Quaternion.identity, 0.11f));
        }

        private Lamp CreateLamp(Transform parent, string name, Vector3 localPosition, Quaternion localRotation, float diameter)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPosition;
            root.transform.localRotation = localRotation;

            var bezel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bezel.name = "Bezel";
            bezel.transform.SetParent(root.transform, false);
            bezel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            bezel.transform.localScale = new Vector3(diameter * 1.35f, 0.012f, diameter * 1.35f);
            bezel.GetComponent<Renderer>().sharedMaterial = MakeMaterial("IndicatorBezel", new Color(0.12f, 0.13f, 0.14f));
            Object.Destroy(bezel.GetComponent<Collider>());

            var lens = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lens.name = "Lens";
            lens.transform.SetParent(root.transform, false);
            lens.transform.localPosition = new Vector3(0f, 0f, 0.012f);
            lens.transform.localScale = new Vector3(diameter, diameter, diameter * 0.55f);
            var lensRenderer = lens.GetComponent<Renderer>();
            lensRenderer.sharedMaterial = lampMaterial;
            Object.Destroy(lens.GetComponent<Collider>());

            var lamp = new Lamp { renderer = lensRenderer, block = new MaterialPropertyBlock() };
            SetLamp(lamp, Dark, 0f);
            return lamp;
        }

        private static void SetLamp(Lamp lamp, Color color, float emission)
        {
            if (lamp == null) return;
            if (lamp.block == null) lamp.block = new MaterialPropertyBlock();
            lamp.block.Clear();
            lamp.block.SetColor(BaseColorId, color);
            lamp.block.SetColor(ColorId, color);
            lamp.block.SetColor(EmissionColorId, color * emission);
            if (lamp.renderer != null) lamp.renderer.SetPropertyBlock(lamp.block);
        }

        private void SetRendererColor(Renderer r, Color color, float emission)
        {
            if (r == null) return;
            if (block == null) block = new MaterialPropertyBlock();
            block.Clear();
            block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);
            block.SetColor(EmissionColorId, color * emission);
            r.SetPropertyBlock(block);
        }

        private static Material MakeEmissiveMaterial()
        {
            var material = MakeMaterial("IndicatorLamp", Color.white);
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", Color.black);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return material;
        }

        private static Material MakeMaterial(string name, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var material = new Material(shader) { name = "ind_" + name };
            material.color = color;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.4f);
            return material;
        }

        private sealed class Lamp
        {
            public Renderer renderer;
            public MaterialPropertyBlock block;
        }
    }
}
