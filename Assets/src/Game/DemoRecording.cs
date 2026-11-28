using System.Collections;
using System.IO;
using UnityEngine;

namespace Glubina
{
    /// <summary>
    /// Прогон для записи ролика: фиксированный шаг 30 fps, чтобы время в кадре совпадало
    /// со временем симуляции, затем автоматическая остановка.
    /// </summary>
    public class DemoRecording : MonoBehaviour
    {
        public static string OutputDir = "C:/Users/Artem/AppData/Local/Temp/opencode/nto/frames";
        private static DemoRecording instance;

        public static bool Requested =>
            Directory.Exists(OutputDir) && File.Exists(Path.Combine(OutputDir, "RECORD"));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (!Requested) return;
            var go = new GameObject("DemoRecording");
            go.AddComponent<DemoRecording>();
        }

        private IEnumerator Start()
        {
            Application.runInBackground = true;
            Time.captureFramerate = 30;
            yield return new WaitForSecondsRealtime(0.5f);
            yield return null;

            var s = GameSession.Instance;
            if (s != null && s.Hud != null) s.Hud.DismissTutorial();

            VideoRecorder.Begin();
            DemoDirector.StartDemo();

            // 100 секунд записи с запасом на титры.
            float limit = 100f;
            while (s != null && s.State != null && s.State.elapsed < limit)
                yield return null;

            yield return new WaitForSecondsRealtime(1.0f);
            VideoRecorder.Finish();
            DemoDirector.StopDemo();
            Time.captureFramerate = 0;

            File.WriteAllText(Path.Combine(OutputDir, "DONE.txt"),
                "frames=" + Directory.GetFiles(OutputDir, "f_*.png").Length + "\nelapsed=" + (s != null ? s.State.elapsed : 0f));
            yield return new WaitForSecondsRealtime(0.3f);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#endif
        }
    }
}
