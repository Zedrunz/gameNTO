using System;
using System.Text;
using UnityEngine;

namespace Glubina
{
    /// <summary>
    /// Диагностика для плейтеста сборки: если exe запущен с аргументом -playtest,
    /// раз в секунду пишет состояние цикла и экранные координаты устройств в Player.log.
    /// Без аргумента ничего не делает и на игру не влияет.
    /// </summary>
    public class PlaytestLog : MonoBehaviour
    {
        private float next;
        private readonly StringBuilder sb = new StringBuilder(512);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!Requested) return;
            if (FindAnyObjectByType<PlaytestLog>() != null) return;
            var go = new GameObject("PlaytestLog");
            DontDestroyOnLoad(go);
            go.AddComponent<PlaytestLog>();
        }

        private static bool Requested
        {
            get
            {
                var args = Environment.GetCommandLineArgs();
                for (int i = 0; i < args.Length; i++)
                    if (string.Equals(args[i], "-playtest", StringComparison.OrdinalIgnoreCase))
                        return true;
                return false;
            }
        }

        private void Update()
        {
            var s = GameSession.Instance;
            if (s == null || s.State == null) return;
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + 1f;

            var st = s.State;
            Debug.Log("[PLAYTEST] t=" + st.elapsed.ToString("0.0") +
                      " oxy=" + st.oxygen.ToString("0.0") +
                      " pres=" + st.pressure.ToString("0.0") +
                      " valve=" + (st.valveOpen ? 1 : 0) +
                      " comp=" + (st.compressorOn ? 1 : 0) +
                      " reactor=" + (st.reactorOn ? 1 : 0) +
                      " docs=" + s.DigitsCollected + "/" + s.DocumentsTotal +
                      " safe=" + (s.SafeOpened ? 1 : 0) +
                      " breach=" + (st.breachOpen ? "open" : st.breachPatched ? "patched" : "none") +
                      " exit=" + (s.ExitOpened ? 1 : 0) +
                      " scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);

            var cam = Camera.main;
            if (cam == null) return;

            sb.Length = 0;
            sb.Append("[AIM] cam=").Append(cam.transform.position.ToString("F2"))
              .Append(" yaw=").Append(cam.transform.eulerAngles.y.ToString("F0"))
              .Append(" screen=").Append(Screen.width).Append("x").Append(Screen.height);
            Debug.Log(sb.ToString());

            string[] ids = { "airValve", "compressor", "reactorSwitch", "documentSafe", "exitDoor", "supplyCrate", "breachPatch" };
            string[] names = { "Console_AirValve", "Console_Compressor", "Console_Reactor", "Save", "door", "SupplyCrate", "BreachPatch" };
            for (int i = 0; i < ids.Length; i++)
            {
                var go = GameObject.Find(names[i]);
                if (go == null) continue;
                var v = cam.WorldToScreenPoint(go.transform.position);
                bool visible = v.z > 0f && v.x > 0f && v.y > 0f && v.x < Screen.width && v.y < Screen.height;
                Debug.Log("[AIM] " + ids[i] + " x=" + Mathf.RoundToInt(v.x) + " y=" + Mathf.RoundToInt(v.y) +
                          " visible=" + (visible ? 1 : 0));
            }

            foreach (var doc in new[] { "list1", "list2", "list3" })
            {
                var go = GameObject.Find(doc);
                if (go == null) continue;
                var v = cam.WorldToScreenPoint(go.transform.position);
                bool visible = v.z > 0f && v.x > 0f && v.y > 0f && v.x < Screen.width && v.y < Screen.height;
                Debug.Log("[AIM] " + doc + " x=" + Mathf.RoundToInt(v.x) + " y=" + Mathf.RoundToInt(v.y) +
                          " visible=" + (visible ? 1 : 0));
            }
        }
    }
}
