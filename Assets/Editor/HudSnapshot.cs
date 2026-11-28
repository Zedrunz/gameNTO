using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Glubina.EditorTools
{
    /// <summary>
    /// Снимает кадр из запущенной игры по F12 или по команде меню.
    /// Нужен, чтобы показать текущее состояние интерфейса без записи видео.
    /// </summary>
    public static class HudSnapshot
    {
        private const string OutDir = "Screenshots";

        [MenuItem("Tools/Glubina/Snapshot Game View %F12")]
        public static void TakeSnapshot()
        {
            string root = Directory.GetParent(Application.dataPath).FullName;
            string dir = Path.Combine(root, OutDir);
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "hud_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");

            if (Application.isPlaying)
            {
                ScreenCapture.CaptureScreenshot(file);
                Debug.Log("[Glubina] snapshot queued: " + file);
                return;
            }

            var cam = Camera.main;
            if (cam == null)
            {
                Debug.LogWarning("[Glubina] no main camera");
                return;
            }

            const int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;

            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;

            File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            Debug.Log("[Glubina] snapshot written: " + file);
        }

        [MenuItem("Tools/Glubina/Open Scene")]
        public static void OpenScene()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/asd.unity");
        }
    }
}
