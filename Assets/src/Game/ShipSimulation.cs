using System;
using System.Collections.Generic;

namespace Glubina
{
    /// <summary>
    /// Чистая модель состояния корабля. Ни ссылок на GameObject, ни UI:
    /// только числа и флаги, поэтому её можно тестировать и сериализовать.
    /// </summary>
    public class ShipState
    {
        public float oxygen = 100f;
        public float pressure = 60f;
        public bool reactorOn;
        public bool valveOpen;
        public bool compressorOn;
        public bool breachOpen;
        public bool breachPatched;
        public float elapsed;
        public float reactorOnTime;

        public ShipState Clone()
        {
            return (ShipState)MemberwiseClone();
        }
    }

    public enum ShipEventType
    {
        OxygenLow,
        OxygenCritical,
        OxygenEmpty,
        PressureLow,
        ReactorStarted,
        ReactorStopped,
        ReactorDenied,
        BreachOpened,
        BreachSealed,
        SupplyUsed,
        SupplyEmpty
    }

    public struct ShipEvent
    {
        public ShipEventType type;
        public float value;
        public string message;

        public ShipEvent(ShipEventType type, string message, float value = 0f)
        {
            this.type = type;
            this.message = message;
            this.value = value;
        }
    }

    /// <summary>
    /// Логика центрального цикла. Все коэффициенты приходят из GameConfig,
    /// поэтому баланс меняется данными, а не правкой этого файла.
    /// </summary>
    public class ShipSimulation
    {
        private readonly GameConfig cfg;
        private bool lowFired;
        private bool criticalFired;
        private bool emptyFired;
        private bool pressureLowFired;

        public ShipSimulation(GameConfig config)
        {
            cfg = config;
        }

        public ShipState CreateInitialState()
        {
            return new ShipState
            {
                oxygen = cfg.ship.oxygen.start,
                pressure = cfg.ship.pressure.start
            };
        }

        /// <summary>Один шаг симуляции. Возвращает события, которые нужно показать игроку.</summary>
        public List<ShipEvent> Advance(ShipState s, float dt, bool puzzleSolved)
        {
            var events = new List<ShipEvent>();
            if (dt <= 0f) return events;
            if (dt > 0.25f) dt = 0.25f; // защита от длинного кадра/паузы редактора

            s.elapsed += dt;
            var oxy = cfg.ship.oxygen;
            var pres = cfg.ship.pressure;
            var reac = cfg.ship.reactor;

            // --- Утечка по таймеру: смена условий на середине ---
            if (!s.breachOpen && !s.breachPatched && s.elapsed >= cfg.session.breachAtSeconds)
            {
                s.breachOpen = true;
                events.Add(new ShipEvent(ShipEventType.BreachOpened,
                    "ПРОБОИНА! Давление падает, кислород уходит быстрее. Нужно закрыть пробоину."));
            }

            // --- Вентиль: даёт воздух, но съедает давление ---
            if (s.valveOpen)
            {
                s.oxygen += cfg.ship.valve.oxygenPerSecond * dt;
                s.pressure += cfg.ship.valve.pressurePerSecond * dt;
            }

            // --- Компрессор: поднимает давление, но тратит воздух ---
            if (s.compressorOn)
            {
                s.pressure += cfg.ship.compressor.pressurePerSecond * dt;
                s.oxygen += cfg.ship.compressor.oxygenPerSecond * dt;
            }

            // --- Реактор: требует давления, тратит кислород, даёт питание ---
            if (s.reactorOn)
            {
                s.reactorOnTime += dt;
                s.oxygen -= reac.oxygenCostPerSecond * dt;
                if (s.pressure < reac.shutdownPressure)
                {
                    s.reactorOn = false;
                    events.Add(new ShipEvent(ShipEventType.ReactorStopped,
                        "Реактор заглох: давление ниже " + reac.shutdownPressure.ToString("0") + "%."));
                }
            }

            // --- Естественный расход ---
            float drain = oxy.drainPerSecond;
            float pressureDecay = pres.decayPerSecond;
            if (s.breachOpen)
            {
                drain += oxy.breachDrain;
                pressureDecay += pres.breachDecay;
            }
            s.oxygen -= drain * dt;
            s.pressure -= pressureDecay * dt;

            s.oxygen = Clamp(s.oxygen, 0f, oxy.max);
            s.pressure = Clamp(s.pressure, 0f, pres.max);

            // --- Пороговые события ---
            if (!lowFired && s.oxygen <= oxy.lowWarning && s.oxygen > oxy.critical)
            {
                lowFired = true;
                events.Add(new ShipEvent(ShipEventType.OxygenLow,
                    "Кислород ниже " + oxy.lowWarning.ToString("0") + "%. Откройте вентиль.", s.oxygen));
            }
            if (!criticalFired && s.oxygen <= oxy.critical && s.oxygen > 0f)
            {
                criticalFired = true;
                events.Add(new ShipEvent(ShipEventType.OxygenCritical,
                    "КРИТИЧНО: кислород " + s.oxygen.ToString("0") + "%.", s.oxygen));
            }
            if (!emptyFired && s.oxygen <= 0f && !puzzleSolved)
            {
                emptyFired = true;
                events.Add(new ShipEvent(ShipEventType.OxygenEmpty, "Кислород закончился.", 0f));
            }
            if (!pressureLowFired && s.pressure <= reac.shutdownPressure)
            {
                pressureLowFired = true;
                events.Add(new ShipEvent(ShipEventType.PressureLow,
                    "Давление " + s.pressure.ToString("0") + "% — реактор не запустится.", s.pressure));
            }
            if (s.oxygen > oxy.lowWarning)
            {
                lowFired = false;
                criticalFired = false;
                emptyFired = false;
            }
            if (s.pressure > reac.shutdownPressure + 5f) pressureLowFired = false;

            return events;
        }

        /// <summary>Попытка запуска реактора. Возвращает null при успехе, иначе причину отказа.</summary>
        public string TryStartReactor(ShipState s)
        {
            if (s.reactorOn) return null;
            if (s.pressure < cfg.ship.reactor.minPressure)
            {
                return "Давление " + s.pressure.ToString("0") + "% — нужно не меньше " +
                       cfg.ship.reactor.minPressure.ToString("0") + "%. Поднимите давление компрессором.";
            }
            s.reactorOn = true;
            return null;
        }

        /// <summary>Проверка «граничного набора данных» без разрушения состояния.</summary>
        public static bool IsValidConfig(GameConfig config, out string reason)
        {
            reason = null;
            if (config == null) { reason = "конфиг пуст"; return false; }
            if (config.ship.oxygen.max <= 0f) { reason = "ship.oxygen.max должен быть > 0"; return false; }
            if (config.ship.pressure.max <= 0f) { reason = "ship.pressure.max должен быть > 0"; return false; }
            if (config.ship.reactor.minPressure <= config.ship.reactor.shutdownPressure)
            {
                reason = "minPressure должен быть больше shutdownPressure";
                return false;
            }
            if (config.documents.Count != config.safe.code.Length)
            {
                reason = "документов " + config.documents.Count + ", а код из " + config.safe.code.Length + " цифр";
                return false;
            }
            return true;
        }

        private static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);
    }
}
