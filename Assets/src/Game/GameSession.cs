using UnityEngine;
using UnityEngine.SceneManagement;

namespace Glubina
{
    /// <summary>
    /// Владелец центрального цикла: читает данные, гоняет симуляцию, связывает устройства с состоянием.
    /// MonoBehaviour только ради тика и жизни сцены; правила лежат в ShipSimulation.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public class GameSession : MonoBehaviour
    {
        public static GameSession Instance { get; private set; }

        public GameConfig Config { get; private set; }
        public ShipState State { get; private set; }
        public GameHud Hud { get; private set; }
        public bool IsRunning { get; private set; }

        private readonly System.Collections.Generic.Dictionary<string, Device> devices =
            new System.Collections.Generic.Dictionary<string, Device>();
        private readonly System.Collections.Generic.HashSet<string> collectedObjects =
            new System.Collections.Generic.HashSet<string>();
        private readonly System.Collections.Generic.List<string> collectedOrder =
            new System.Collections.Generic.List<string>();
        private ShipSimulation sim;
        private OxygenGauge gauge;
        private int suppliesLeft;
        private bool exitOpened;
        private bool safeOpened;

        public System.Collections.Generic.IReadOnlyList<string> CollectedOrder => collectedOrder;
        public bool SafeOpened => safeOpened;
        public bool ExitOpened => exitOpened;
        public string Code => Config.safe.code;
        public int DigitsCollected => collectedOrder.Count;
        public int DocumentsTotal => Config.documents.Count;
        public bool IsDocumentCollected(string objectName) => collectedObjects.Contains(objectName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        // Игра запускается и без перехода из меню: Play прямо на сцене asd.
        // В этом случае sceneLoaded уже не сработает, поэтому проверяем активную сцену.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapCurrentScene()
        {
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == "Menu") return;
            if (FindAnyObjectByType<GameSession>() != null) return;
            new GameObject("GameSession").AddComponent<GameSession>();
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            Config = GameConfig.Load();
            sim = new ShipSimulation(Config);
            State = sim.CreateInitialState();

            suppliesLeft = 0;
            foreach (var d in Config.devices)
                if (d.kind == DeviceKinds.SupplyCrate)
                    suppliesLeft += Mathf.Max(1, Mathf.RoundToInt(d.@params.uses));

            Hud = gameObject.AddComponent<GameHud>();
            Hud.Build(this);
            LightingRig.Apply();
            DeviceFactory.BuildAll(this);
            AttachDocuments();
            new GameObject("LoopAssistant").AddComponent<LoopAssistant>().Setup(this);

            // Старый подсказчик и старый контроллер комнаты уступают место новой логике.
            var hints = FindAnyObjectByType<QuestHints>();
            if (hints != null) hints.enabled = false;
            var oldInteractions = FindAnyObjectByType<RoomInteractions>();
            if (oldInteractions != null) oldInteractions.enabled = false;

            // OxygenGauge рисует шкалу, но больше не тратит кислород сам: этим управляет симуляция.
            gauge = FindAnyObjectByType<OxygenGauge>();
            if (gauge != null)
            {
                gauge.enabled = false;
                gauge.SetOxygen(State.oxygen);
            }

            foreach (var e in Config.errors) Hud.LogError(e);
            foreach (var w in Config.warnings) Hud.LogWarning(w);

            IsRunning = true;
            Hud.Log("Отсек герметичен не полностью. Кислород уходит — откройте вентиль на щитке справа.");
            if (Config.session.tutorial) Hud.ShowTutorial();
        }

        private void AttachDocuments()
        {
            foreach (var doc in Config.documents)
            {
                if (string.IsNullOrEmpty(doc.objectName)) continue;
                var go = GameObject.Find(doc.objectName);
                if (go == null)
                {
                    Config.warnings.Add("Документ '" + doc.objectName + "' не найден в сцене.");
                    continue;
                }
                var dc = go.GetComponent<DocumentCollector>();
                if (dc == null) dc = go.AddComponent<DocumentCollector>();
                dc.Setup(doc.digit, doc.text);
            }
        }

        public void Register(string id, Device device)
        {
            devices[id] = device;
        }

        public Device GetDevice(string id)
        {
            devices.TryGetValue(id, out var d);
            return d;
        }

        private void Update()
        {
            if (!IsRunning || State == null) return;

            var events = sim.Advance(State, Time.deltaTime, exitOpened);
            foreach (var e in events) Handle(e);

            if (gauge != null) gauge.SetOxygen(State.oxygen);
            Hud.Tick(State, this);

            if (State.oxygen <= 0f)
                End("oxygen", "Кислород закончился",
                    "Вы потеряли сознание в темноте отсека. Порядок такой: вентиль даёт воздух, компрессор — давление, потом реактор.");
        }

        private void Handle(ShipEvent e)
        {
            switch (e.type)
            {
                case ShipEventType.BreachOpened:
                    Hud.LogError(e.message);
                    Hud.FlashScreen(new Color(0.9f, 0.2f, 0.2f, 0.28f), 0.6f);
                    var patch = GetDevice("breachPatch");
                    if (patch != null) patch.SetVisible(true);
                    break;
                case ShipEventType.ReactorStopped:
                    Hud.LogError(e.message);
                    break;
                case ShipEventType.OxygenLow:
                case ShipEventType.OxygenCritical:
                case ShipEventType.PressureLow:
                    Hud.LogWarning(e.message);
                    break;
                case ShipEventType.BreachSealed:
                    Hud.Log("Пробоина закрыта. Расход вернулся к норме.");
                    break;
                default:
                    if (!string.IsNullOrEmpty(e.message)) Hud.Log(e.message);
                    break;
            }
        }

        public bool Interact(string id)
        {
            if (!IsRunning) return false;
            var d = GetDevice(id);
            if (d == null) return false;
            if (d.Config.disabled)
            {
                Hud.LogWarning(d.Config.hint.Length > 0 ? d.Config.hint : "Устройство не работает.");
                return false;
            }

            switch (d.Config.kind)
            {
                case DeviceKinds.AirValve:
                    State.valveOpen = !State.valveOpen;
                    Hud.Log(State.valveOpen
                        ? "Вентиль открыт: воздух поступает, но давление падает."
                        : "Вентиль закрыт.");
                    Hud.Pulse(d);
                    return true;

                case DeviceKinds.ReactorSwitch:
                    if (State.reactorOn)
                    {
                        State.reactorOn = false;
                        Hud.Log("Реактор остановлен.");
                        return true;
                    }
                    string reason = sim.TryStartReactor(State);
                    if (reason != null)
                    {
                        Hud.LogWarning(reason);
                        return false;
                    }
                    Hud.Log("Реактор запущен. Свет есть, но он тратит кислород.");
                    Hud.FlashScreen(new Color(0.5f, 0.85f, 0.95f, 0.18f), 0.4f);
                    return true;

                case DeviceKinds.Compressor:
                    State.compressorOn = !State.compressorOn;
                    Hud.Log(State.compressorOn
                        ? "Компрессор включён: давление растёт, кислород тратится быстрее."
                        : "Компрессор выключен.");
                    return true;

                case DeviceKinds.SupplyCrate:
                    if (suppliesLeft <= 0)
                    {
                        Hud.LogWarning("Ящик пуст.");
                        return false;
                    }
                    suppliesLeft--;
                    float oxy = d.Config.@params.oxygen != 0f ? d.Config.@params.oxygen : 25f;
                    float pres = d.Config.@params.pressure;
                    State.oxygen = Mathf.Min(Config.ship.oxygen.max, State.oxygen + oxy);
                    State.pressure = Mathf.Min(Config.ship.pressure.max, State.pressure + pres);
                    Hud.Log("Баллон: +" + oxy.ToString("0") + "% кислорода. Осталось: " + suppliesLeft);
                    return true;

                case DeviceKinds.DocumentSafe:
                    if (safeOpened)
                    {
                        Hud.Log("Сейф уже открыт.");
                        return true;
                    }
                    Hud.OpenKeypad(this, d);
                    return true;

                case DeviceKinds.ExitDoor:
                    TryExit();
                    return true;

                case DeviceKinds.BreachPatch:
                    if (!State.breachOpen || State.breachPatched)
                        return false;
                    State.breachPatched = true;
                    State.breachOpen = false;
                    Hud.Log("Пробоина заварена. Расход стабилизирован.");
                    d.SetVisible(false);
                    return true;
            }
            return false;
        }

        public void CollectDocument(string objectName, string digit, string text)
        {
            if (collectedObjects.Contains(objectName)) return;
            collectedObjects.Add(objectName);
            collectedOrder.Add(digit);
            Hud.Log("Документ: «" + text + "» — цифра " + digit + " (" + collectedOrder.Count + "/" + DocumentsTotal + ")");
        }

        public void SubmitCode(string code, Device safeDevice)
        {
            if (code == Config.safe.code)
            {
                safeOpened = true;
                Hud.CloseKeypad();
                Hud.Log("Сейф открыт: папка с документами и ключ от шлюза у вас.");
                if (safeDevice != null) safeDevice.OpenVisual();
                var exit = GetDevice("exitDoor");
                if (exit != null) exit.SetHighlight(true);
            }
            else
            {
                Hud.CloseKeypad();
                Hud.LogWarning("Код " + code + " не подошёл. Сверьтесь с документами.");
                Hud.ShakeKeypad();
            }
        }

        public void TryExit()
        {
            if (!safeOpened)
            {
                Hud.LogWarning("Шлюз заблокирован: сначала откройте сейф с документами.");
                return;
            }
            if (!State.reactorOn)
            {
                Hud.LogWarning("Шлюз обесточен. Запустите реактор.");
                return;
            }
            exitOpened = true;
            End("escape", "Вы выбрались",
                "Документы у вас, отсек позади. Кислорода хватило в последний момент — но вы успели.");
        }

        public void End(string id, string title, string text)
        {
            if (!IsRunning) return;
            IsRunning = false;
            Hud.ShowEnding(title, text, this);
        }

        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }

        public float OxygenPercent =>
            Config == null ? 0f : Mathf.Clamp01(State.oxygen / Mathf.Max(1f, Config.ship.oxygen.max));

        public float PressurePercent =>
            Config == null ? 0f : Mathf.Clamp01(State.pressure / Mathf.Max(1f, Config.ship.pressure.max));
    }
}
