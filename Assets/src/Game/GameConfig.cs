using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Glubina
{
    /// <summary>
    /// Данные конфигурации. Ни один параметр геймплея не зашит в код систем:
    /// всё приходит из game.json (StreamingAssets/config).
    /// </summary>
    [Serializable]
    public class GameConfig
    {
        public string version = "0";
        public ShipConfig ship = new ShipConfig();
        public SessionConfig session = new SessionConfig();
        public SafeConfig safe = new SafeConfig();
        public List<DocumentConfig> documents = new List<DocumentConfig>();
        public List<DeviceConfig> devices = new List<DeviceConfig>();
        public List<EndingConfig> endings = new List<EndingConfig>();

        [NonSerialized] public List<string> warnings = new List<string>();
        [NonSerialized] public List<string> errors = new List<string>();

        public static string ConfigDirectory =>
            Path.Combine(Application.streamingAssetsPath, "config");

        public static GameConfig Load(string fileName = "game.json")
        {
            GameConfig cfg = null;
            string path = Path.Combine(ConfigDirectory, fileName);
            if (!File.Exists(path))
            {
                cfg = new GameConfig();
                cfg.errors.Add("Файл конфигурации не найден: " + path + ". Используются значения по умолчанию.");
                return cfg;
            }

            try
            {
                string json = File.ReadAllText(path);
                cfg = JsonUtility.FromJson<GameConfig>(json);
            }
            catch (Exception e)
            {
                cfg = new GameConfig();
                cfg.errors.Add("Ошибка разбора " + fileName + ": " + e.Message + ". Используются значения по умолчанию.");
                return cfg;
            }

            if (cfg == null)
            {
                cfg = new GameConfig();
                cfg.errors.Add("Пустой конфиг " + fileName + ". Используются значения по умолчанию.");
                return cfg;
            }

            cfg.MergeOptional("game.extra.json");
            cfg.Validate();
            return cfg;
        }

        /// <summary>Дополнительный файл данных: расширение игры без правки кода.</summary>
        private void MergeOptional(string fileName)
        {
            string path = Path.Combine(ConfigDirectory, fileName);
            if (!File.Exists(path)) return;
            try
            {
                var extra = JsonUtility.FromJson<GameConfig>(File.ReadAllText(path));
                if (extra == null) return;
                if (extra.devices != null)
                {
                    foreach (var d in extra.devices)
                    {
                        int existing = devices.FindIndex(x => x != null && x.id == d.id);
                        if (existing >= 0) devices[existing] = d;
                        else devices.Add(d);
                    }
                }
                if (extra.documents != null && extra.documents.Count > 0) documents.AddRange(extra.documents);
                warnings.Add("Подключён файл расширения: " + fileName + " (элементов добавлено: " +
                             (extra.devices != null ? extra.devices.Count : 0) + ")");
            }
            catch (Exception e)
            {
                errors.Add("Ошибка разбора " + fileName + ": " + e.Message);
            }
        }

        public void Validate()
        {
            ship ??= new ShipConfig();
            session ??= new SessionConfig();
            safe ??= new SafeConfig();
            devices ??= new List<DeviceConfig>();
            documents ??= new List<DocumentConfig>();
            endings ??= new List<EndingConfig>();

            ship.oxygen = ship.oxygen ?? new OxygenConfig();
            ship.pressure = ship.pressure ?? new PressureConfig();
            ship.reactor = ship.reactor ?? new ReactorConfig();
            ship.valve = ship.valve ?? new ValveConfig();
            ship.compressor = ship.compressor ?? new CompressorConfig();

            ship.oxygen.start = Clamp(ship.oxygen.start, 0f, 100f, "ship.oxygen.start", 100f, true);
            ship.oxygen.max = Clamp(ship.oxygen.max, 1f, 100f, "ship.oxygen.max", 100f, false);
            ship.oxygen.drainPerSecond = Clamp(ship.oxygen.drainPerSecond, 0f, 20f, "ship.oxygen.drainPerSecond", 0.45f, true);
            ship.oxygen.breachDrain = Clamp(ship.oxygen.breachDrain, 0f, 40f, "ship.oxygen.breachDrain", 0.9f, false);
            ship.pressure.start = Clamp(ship.pressure.start, 0f, 100f, "ship.pressure.start", 60f, true);
            ship.pressure.max = Clamp(ship.pressure.max, 1f, 100f, "ship.pressure.max", 100f, false);
            ship.pressure.decayPerSecond = Clamp(ship.pressure.decayPerSecond, 0f, 20f, "ship.pressure.decayPerSecond", 0.4f, true);
            ship.pressure.breachDecay = Clamp(ship.pressure.breachDecay, 0f, 40f, "ship.pressure.breachDecay", 2.2f, false);
            ship.reactor.minPressure = Clamp(ship.reactor.minPressure, 0f, 100f, "ship.reactor.minPressure", 55f, true);
            ship.reactor.shutdownPressure = Clamp(ship.reactor.shutdownPressure, 0f, 100f, "ship.reactor.shutdownPressure", 40f, true);
            ship.reactor.oxygenCostPerSecond = Clamp(ship.reactor.oxygenCostPerSecond, 0f, 10f, "ship.reactor.oxygenCostPerSecond", 0.35f, true);
            ship.valve.oxygenPerSecond = Clamp(ship.valve.oxygenPerSecond, 0f, 50f, "ship.valve.oxygenPerSecond", 3f, true);
            ship.valve.pressurePerSecond = Clamp(ship.valve.pressurePerSecond, -50f, 50f, "ship.valve.pressurePerSecond", -2.5f, true);
            ship.compressor.pressurePerSecond = Clamp(ship.compressor.pressurePerSecond, -50f, 50f, "ship.compressor.pressurePerSecond", 2f, true);
            ship.compressor.oxygenPerSecond = Clamp(ship.compressor.oxygenPerSecond, -50f, 50f, "ship.compressor.oxygenPerSecond", -1.5f, true);
            session.breachAtSeconds = Clamp(session.breachAtSeconds, 1f, 3600f, "session.breachAtSeconds", 75f, false);
            safe.code = string.IsNullOrEmpty(safe.code) ? "472" : safe.code;
            safe.code = SanitizeCode(safe.code);

            if (documents.Count != safe.code.Length)
            {
                warnings.Add("Количество документов (" + documents.Count + ") не совпадает с длиной кода (" +
                             safe.code.Length + "). Код будет применён как есть.");
            }

            var seen = new HashSet<string>();
            for (int i = devices.Count - 1; i >= 0; i--)
            {
                var d = devices[i];
                if (d == null || string.IsNullOrEmpty(d.id) || string.IsNullOrEmpty(d.kind))
                {
                    errors.Add("Устройство #" + i + " без id/kind удалено.");
                    devices.RemoveAt(i);
                    continue;
                }
                if (!seen.Add(d.id))
                {
                    errors.Add("Дублирующийся id устройства '" + d.id + "': элемент удалён.");
                    devices.RemoveAt(i);
                    continue;
                }
                if (!DeviceKinds.IsKnown(d.kind))
                {
                    errors.Add("Неизвестный kind '" + d.kind + "' у устройства '" + d.id + "': элемент отключён.");
                    d.disabled = true;
                }
            }

            if (endings.Count == 0)
            {
                endings.Add(new EndingConfig { id = "win", title = "Спасение", text = "Вы выбрались с документами." });
            }
        }

        private static string SanitizeCode(string code)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in code) if (char.IsDigit(c)) sb.Append(c);
            return sb.Length == 0 ? "472" : sb.ToString();
        }

        private float Clamp(float value, float min, float max, string field, float fallback, bool allowZero)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                errors.Add(field + ": нечисловое значение, применено " + fallback.ToString(CultureInfo.InvariantCulture));
                return fallback;
            }
            if (!allowZero && value <= 0f)
            {
                errors.Add(field + " <= 0, применено " + fallback.ToString(CultureInfo.InvariantCulture));
                return fallback;
            }
            if (value < min) { warnings.Add(field + " < " + min + ", поднято до минимума"); return min; }
            if (value > max) { warnings.Add(field + " > " + max + ", снижено до максимума"); return max; }
            return value;
        }
    }

    [Serializable] public class ShipConfig
    {
        public OxygenConfig oxygen = new OxygenConfig();
        public PressureConfig pressure = new PressureConfig();
        public ReactorConfig reactor = new ReactorConfig();
        public ValveConfig valve = new ValveConfig();
        public CompressorConfig compressor = new CompressorConfig();
    }

    [Serializable] public class OxygenConfig
    {
        public float start = 100f;
        public float max = 100f;
        public float drainPerSecond = 0.45f;
        public float breachDrain = 0.9f;
        public float lowWarning = 30f;
        public float critical = 15f;
    }

    [Serializable] public class PressureConfig
    {
        public float start = 60f;
        public float max = 100f;
        public float decayPerSecond = 0.4f;
        public float breachDecay = 2.2f;
    }

    [Serializable] public class ReactorConfig
    {
        public float minPressure = 55f;
        public float shutdownPressure = 40f;
        public float oxygenCostPerSecond = 0.35f;
    }

    [Serializable] public class ValveConfig
    {
        public float oxygenPerSecond = 3f;
        public float pressurePerSecond = -2.5f;
    }

    [Serializable] public class CompressorConfig
    {
        public float pressurePerSecond = 2f;
        public float oxygenPerSecond = -1.5f;
    }

    [Serializable] public class SessionConfig
    {
        public float breachAtSeconds = 75f;
        public bool tutorial = true;
    }

    [Serializable] public class SafeConfig
    {
        public string code = "472";
        public string lockedMessage = "Сейф закрыт. Нужен код из документов.";
    }

    [Serializable] public class DocumentConfig
    {
        public string objectName = "";
        public string digit = "";
        public string text = "";
    }

    [Serializable] public class DeviceConfig
    {
        public string id = "";
        public string kind = "";
        public string objectName = "";
        public string title = "";
        public string hint = "";
        public bool disabled;
        public DeviceParams @params = new DeviceParams();
        public SpawnConfig spawn;

        [Serializable]
        public class DeviceParams
        {
            public float oxygen;
            public float pressure;
            public float uses;
            public string message = "";
        }

        [Serializable]
        public class SpawnConfig
        {
            public float x, y, z;
            public float yaw;
            public float sx = 0.4f, sy = 0.4f, sz = 0.4f;
            public string primitive = "Cube";
            public string color = "#7FA65A";
        }
    }

    [Serializable] public class EndingConfig
    {
        public string id = "";
        public string title = "";
        public string text = "";
    }

    /// <summary>Реестр типов устройств: единственное место, где перечислены допустимые kind.</summary>
    public static class DeviceKinds
    {
        public const string AirValve = "airValve";
        public const string ReactorSwitch = "reactorSwitch";
        public const string Compressor = "compressor";
        public const string DocumentSafe = "documentSafe";
        public const string ExitDoor = "exitDoor";
        public const string SupplyCrate = "supplyCrate";
        public const string BreachPatch = "breachPatch";

        private static readonly string[] all =
        {
            AirValve, ReactorSwitch, Compressor, DocumentSafe, ExitDoor, SupplyCrate, BreachPatch
        };

        public static bool IsKnown(string kind)
        {
            foreach (var k in all) if (k == kind) return true;
            return false;
        }

        public static string[] All => all;
    }
}
