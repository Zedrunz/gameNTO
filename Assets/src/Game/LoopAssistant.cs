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
            // Визуального дрона в отсеке нет: подсказки идут только в панель справа снизу.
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
            // Раньше прибор подсвечивался эмиссией — в тёмном отсеке это читалось как
            // «из ниоткуда появился свет». Подсказка теперь только текстом в панели.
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
        }
    }
}
