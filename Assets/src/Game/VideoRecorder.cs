using UnityEngine;

namespace Glubina
{
    /// <summary>
    /// Записывает ролик основного цикла: рендерит кадры вместе с HUD в PNG-последовательность.
    /// Всё рисуется в 1280x720 при любом размере окна редактора: HUD переводится в режим
    /// Screen Space - Camera и попадает в тот же RenderTexture, что и сцена.
    /// </summary>
    public class VideoRecorder : MonoBehaviour
    {
        public static bool Recording { get; private set; }
        private static VideoRecorder instance;

        public static string OutputDir = "C:/Users/Artem/AppData/Local/Temp/opencode/nto/frames";
        private static readonly int Width = 1280;
        private static readonly int Height = 720;

        private Camera cam;
        private RenderTexture rt;
        private Canvas hudCanvas;
        private int frame;

        public static void Begin()
        {
            if (instance != null) return;
            var go = new GameObject("VideoRecorder");
            instance = go.AddComponent<VideoRecorder>();
            Recording = true;
        }

        public static void Finish()
        {
            if (instance == null) return;
            Destroy(instance.gameObject);
            instance = null;
            Recording = false;
        }

        private void Awake()
        {
            System.IO.Directory.CreateDirectory(OutputDir);
            foreach (var f in System.IO.Directory.GetFiles(OutputDir, "f_*.png")) System.IO.File.Delete(f);

            cam = Camera.main;
            if (cam == null) { Recording = false; return; }

            rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            frame = 0;
            Application.runInBackground = true;

            var s = GameSession.Instance;
            if (s != null && s.Hud != null) hudCanvas = s.Hud.Canvas;
            if (hudCanvas != null)
            {
                hudCanvas.renderMode = RenderMode.ScreenSpaceCamera;
                hudCanvas.worldCamera = cam;
                hudCanvas.planeDistance = 1f;
            }
        }

        private void LateUpdate()
        {
            if (!Recording || cam == null || rt == null) return;
            frame++;
            Capture();
        }

        private void Capture()
        {
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
            tex.Apply();
            RenderTexture.active = prev;
            System.IO.File.WriteAllBytes(
                System.IO.Path.Combine(OutputDir, "f_" + frame.ToString("D5") + ".png"),
                tex.EncodeToPNG());
            Destroy(tex);
        }

        private void OnDestroy()
        {
            if (cam != null) cam.targetTexture = null;
            if (hudCanvas != null)
            {
                hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                hudCanvas.worldCamera = null;
            }
            if (rt != null) Destroy(rt);
        }

        public int FrameCount => frame;
    }
}
