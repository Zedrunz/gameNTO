using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Glubina.EditorTools
{
    /// <summary>
    /// Проверки цикла без запуска сцены: баланс, граничные данные, независимость от кода.
    /// Запуск: Glubina.EditorTools.AutoTest.RunAll().
    /// </summary>
    public static class AutoTest
    {
        public static string RunAll()
        {
            var sb = new StringBuilder();
            sb.AppendLine(Balance());
            sb.AppendLine(EdgeCases());
            sb.AppendLine(DataOnly());
            sb.AppendLine(Assistant());
            return sb.ToString();
        }

        private static GameConfig Load() => GameConfig.Load();

        [MenuItem("Tools/Glubina/AutoTest")]
        private static void RunFromMenu() => UnityEngine.Debug.Log(RunAll());

        /// <summary>Проходит игру «как игрок» и печатает таймлайн.</summary>
        public static string Balance()
        {
            var cfg = Load();
            var sim = new ShipSimulation(cfg);
            var s = sim.CreateInitialState();
            var sb = new StringBuilder();
            sb.AppendLine("=== БАЛАНС ===");

            float dt = 0.1f;
            int step = 0;
            bool valveOpened = false, compOn = false, reactorTried = false;
            int docs = 0;
            float startOxy = s.oxygen;
            while (s.oxygen > 0f && s.elapsed < 600f)
            {
                sim.Advance(s, dt, false);
                step++;

                if (!valveOpened && s.oxygen < 85f)
                {
                    s.valveOpen = true;
                    valveOpened = true;
                    sb.AppendLine(T(s, "открыт вентиль"));
                }
                if (!compOn && s.pressure < 62f)
                {
                    s.compressorOn = true;
                    compOn = true;
                    sb.AppendLine(T(s, "включён компрессор"));
                }
                if (!reactorTried && s.pressure >= 70f)
                {
                    string err = sim.TryStartReactor(s);
                    reactorTried = true;
                    sb.AppendLine(T(s, "пуск реактора: " + (err ?? "успех")));
                }
                if (!s.reactorOn && s.pressure >= 65f)
                {
                    string err2 = sim.TryStartReactor(s);
                    if (err2 == null) sb.AppendLine(T(s, "реактор перезапущен"));
                }
                if (docs < 3 && s.elapsed > 20f + docs * 12f)
                {
                    docs++;
                    sb.AppendLine(T(s, "документ " + docs + "/3"));
                }
                if (s.pressure > 80f) s.compressorOn = false;
                if (s.pressure < 60f) s.compressorOn = true;
                if (s.oxygen > 95f) s.valveOpen = false;
                if (s.oxygen < 78f) s.valveOpen = true;
                if (s.breachOpen && s.elapsed > cfg.session.breachAtSeconds + 8f)
                {
                    s.breachOpen = false;
                    s.breachPatched = true;
                    sb.AppendLine(T(s, "пробоина закрыта"));
                }
                if (docs >= 3 && s.reactorOn && !s.breachOpen)
                {
                    sb.AppendLine(T(s, "шлюз открыт — игрок ушёл"));
                    break;
                }
            }

            sb.AppendLine(T(s, "итог: кислород " + s.oxygen.ToString("0") + "%, давление " + s.pressure.ToString("0") +
                             "%, реактор " + (s.reactorOn ? "работает" : "выкл") + ", документов " + docs));
            sb.AppendLine("выжил=" + (s.oxygen > 0f) + " время=" + s.elapsed.ToString("0") + "с просадка кислорода=" +
                          (startOxy - s.oxygen).ToString("0"));
            return sb.ToString();
        }

        private static string T(ShipState s, string what) =>
            "  [" + s.elapsed.ToString("0.0") + "s] oxy=" + s.oxygen.ToString("0.0") +
            " pres=" + s.pressure.ToString("0.0") + "  " + what;

        private static string Assistant()
        {
            var cfg = Load();
            var sim = new ShipSimulation(cfg);
            var state = sim.CreateInitialState();
            Func<string, bool> none = _ => false;
            var checks = new List<string>();

            var advice = LoopAdvisor.Evaluate(cfg, state, 0, false, false, none);
            checks.Add("старт=" + advice.DeviceId + " " + (advice.DeviceId == "airValve" ? "PASS" : "FAIL"));

            state.elapsed = 30f;
            state.valveOpen = true;
            state.pressure = 40f;
            advice = LoopAdvisor.Evaluate(cfg, state, 0, false, false, none);
            checks.Add("низкое давление=" + advice.DeviceId + " " + (advice.DeviceId == "compressor" ? "PASS" : "FAIL"));

            state.pressure = 60f;
            advice = LoopAdvisor.Evaluate(cfg, state, 0, false, false, none);
            checks.Add("пуск реактора=" + advice.DeviceId + " " + (advice.DeviceId == "reactorSwitch" ? "PASS" : "FAIL"));

            state.reactorOn = true;
            advice = LoopAdvisor.Evaluate(cfg, state, 0, false, false, none);
            checks.Add("документ=" + advice.ObjectName + " " +
                (advice.ObjectName == cfg.documents[0].objectName ? "PASS" : "FAIL"));

            advice = LoopAdvisor.Evaluate(cfg, state, cfg.documents.Count, false, false, none);
            checks.Add("сейф=" + advice.DeviceId + " " + (advice.DeviceId == "documentSafe" ? "PASS" : "FAIL"));

            advice = LoopAdvisor.Evaluate(cfg, state, cfg.documents.Count, true, false, none);
            checks.Add("шлюз=" + advice.DeviceId + " " + (advice.DeviceId == "exitDoor" ? "PASS" : "FAIL"));

            state.breachOpen = true;
            advice = LoopAdvisor.Evaluate(cfg, state, cfg.documents.Count, true, false, none);
            checks.Add("пробоина=" + advice.DeviceId + " " + (advice.DeviceId == "breachPatch" ? "PASS" : "FAIL"));

            return "=== БОРТ-БОТ ===\n  " + string.Join("\n  ", checks);
        }

        /// <summary>Граничные и битые данные не должны ронять состояние.</summary>
        public static string EdgeCases()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== ГРАНИЧНЫЕ ДАННЫЕ ===");

            var cfg = Load();
            var sim = new ShipSimulation(cfg);
            var s = sim.CreateInitialState();
            s.pressure = 10f;
            string err = sim.TryStartReactor(s);
            sb.AppendLine("давление 10% -> " + (err ?? "ЗАПУСТИЛСЯ (плохо)") + ", состояние живо=" + (s.oxygen == cfg.ship.oxygen.start));

            s = sim.CreateInitialState();
            s.oxygen = 0.5f;
            var ev = sim.Advance(s, 0.2f, false);
            sb.AppendLine("кислород 0.5% -> " + s.oxygen.ToString("F2") + ", событий=" + ev.Count);

            s = sim.CreateInitialState();
            sim.Advance(s, 999f, false);
            sb.AppendLine("огромный dt=999 -> кислород " + s.oxygen.ToString("0") + "%, давление " + s.pressure.ToString("0") + "% (шаг ограничен)");

            s = sim.CreateInitialState();
            for (int i = 0; i < 20000; i++) sim.Advance(s, 0.1f, false);
            sb.AppendLine("20000 шагов -> oxygen=" + s.oxygen.ToString("F2") + " pressure=" + s.pressure.ToString("F2") +
                          " (в пределах 0..max: " + (s.oxygen >= 0f && s.oxygen <= cfg.ship.oxygen.max) + ")");

            var bad = new GameConfig();
            bad.ship.reactor.minPressure = 20f;
            bad.ship.reactor.shutdownPressure = 40f;
            sb.AppendLine("конфиг min<shutdown -> валиден=" + ShipSimulation.IsValidConfig(bad, out var why) + " причина=" + why);
            return sb.ToString();
        }

        /// <summary>Новый элемент подключается данными: в конфиге появляется устройство без правки кода.</summary>
        public static string DataOnly()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== РАСШИРЕНИЕ ДАННЫМИ ===");
            var cfg = Load();
            sb.AppendLine("устройств в конфиге: " + cfg.devices.Count + " (типов: " + DeviceKinds.All.Length + ")");
            var extra = new DeviceConfig
            {
                id = "spareCell",
                kind = DeviceKinds.SupplyCrate,
                objectName = "SpareCell",
                title = "Резервная ячейка",
                @params = new DeviceConfig.DeviceParams { oxygen = 40f, uses = 1 }
            };
            cfg.devices.Add(extra);
            sb.AppendLine("после добавления элемента данных: " + cfg.devices.Count + ", известный тип=" +
                          DeviceKinds.IsKnown(extra.kind));
            cfg.devices.Add(new DeviceConfig { id = "spareCell", kind = "supplyCrate" });
            cfg.Validate();
            sb.AppendLine("дубликат id -> ошибок: " + cfg.errors.Count + " (" + string.Join("; ", cfg.errors) + ")");
            return sb.ToString();
        }
    }
}
