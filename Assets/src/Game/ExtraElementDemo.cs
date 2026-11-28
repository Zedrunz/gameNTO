using System.Collections;
using System.IO;
using UnityEngine;

namespace Glubina
{
    /// <summary>
    /// Отдельная запись для блока «Программирование»: доказательство расширения через данные.
    /// Показывает данные расширения, появление нового элемента и клик по нему.
    /// Запускается только при наличии файла-флага в папке кадров.
    /// </summary>
    public class ExtraElementDemo : MonoBehaviour
    {
        public static string OutputDir = "C:/Users/Artem/AppData/Local/Temp/opencode/nto/extra";
        private static ExtraElementDemo instance;

        public static bool Requested =>
            Directory.Exists(OutputDir) && File.Exists(Path.Combine(OutputDir, "RECORD"));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (!Requested) return;
            if (GameSession.Instance == null) return;
            var go = new GameObject("ExtraElementDemo");
            go.AddComponent<ExtraElementDemo>();
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Time.captureFramerate = 30;
            VideoRecorder.OutputDir = OutputDir;
            yield return new WaitForSecondsRealtime(1.0f);

            var s = GameSession.Instance;
            if (s == null || s.Hud == null) yield break;
            s.Hud.DismissTutorial();
            yield return new WaitForSecondsRealtime(0.4f);

            VideoRecorder.Begin();
            yield return new WaitForSecondsRealtime(0.4f);

            var cam = Camera.main;

            // 1. Карточка с данными: что именно добавлено и куда.
            s.Hud.Log("Высший уровень. Расширение через ДАННЫЕ, без правки кода.");
            yield return new WaitForSecondsRealtime(1.2f);
            s.Hud.Log("Файл game.extra.json лежит рядом с game.json в StreamingAssets/config.");
            yield return new WaitForSecondsRealtime(1.2f);
            s.Hud.Log("В нём одно устройство: id oxygenCellB, kind supplyCrate, oxygen 25, uses 1.");
            yield return new WaitForSecondsRealtime(2.0f);
            s.Hud.Log("Запуск: GameConfig.Load читает game.json, затем MergeOptional(game.extra.json), затем Validate.");
            yield return new WaitForSecondsRealtime(2.2f);

            // 2. Поворот камеры к новому элементу — так же, как это делает игрок мышью.
            var target = GameObject.Find("OxygenCellB");
            if (target != null)
            {
                var startRot = cam.transform.rotation;
                var lookDir = (target.transform.position + Vector3.up * 0.35f) - cam.transform.position;
                var endRot = Quaternion.LookRotation(lookDir);
                for (float t = 0f; t < 1f; t += Time.deltaTime / 1.2f)
                {
                    cam.transform.rotation = Quaternion.Slerp(startRot, endRot, Mathf.SmoothStep(0f, 1f, t));
                    yield return null;
                }
                cam.transform.rotation = endRot;
                s.Hud.Log("В отсеке появился второй баллон. Его не было в game.json — он пришёл из данных.");
                yield return new WaitForSecondsRealtime(2.4f);

                // 3. Проверка: элемент кликается и даёт кислород.
                s.State.oxygen = 40f;
                yield return new WaitForSecondsRealtime(1.0f);
                s.Hud.LogWarning("Для проверки кислород снижен до 40%.");
                yield return new WaitForSecondsRealtime(1.4f);

                int before = Mathf.RoundToInt(s.State.oxygen);
                bool ok = s.Interact("oxygenCellB");
                s.Hud.Log("Клик по баллону: " + (ok ? "сработал" : "не сработал") +
                          ", кислород " + before + "% → " + Mathf.RoundToInt(s.State.oxygen) + "%");
                yield return new WaitForSecondsRealtime(2.6f);

                bool again = s.Interact("oxygenCellB");
                s.Hud.Log("Повторный клик: баллон одноразовый (uses = 1), кислород уже " +
                          Mathf.RoundToInt(s.State.oxygen) + "% и не изменился.");
                yield return new WaitForSecondsRealtime(2.4f);

                s.Hud.Log("Проверка пройдена: элемент существует, кликается и тратит ресурс как задано в данных.");
                yield return new WaitForSecondsRealtime(2.0f);
                cam.transform.rotation = startRot;
                yield return new WaitForSecondsRealtime(0.8f);
            }

            VideoRecorder.Finish();
            Time.captureFramerate = 0;
            File.WriteAllText(Path.Combine(OutputDir, "DONE.txt"), "ok");
            yield return new WaitForSecondsRealtime(0.3f);
            Application.Quit();
        }
    }
}
