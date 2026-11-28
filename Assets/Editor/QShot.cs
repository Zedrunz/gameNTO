using System.IO;
using UnityEditor;
using UnityEngine;

namespace Glubina.EditorTools
{
    public static class QShot
    {
        [MenuItem("Tools/Glubina/QShot")]
        public static string Shot()
        {
            string dir = @"C:\Users\Artem\AppData\Local\Temp\opencode\qshots";
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "cell_" + System.DateTime.Now.ToString("HHmmss") + ".png");

            var cam = Camera.main;
            if (cam == null) return "no camera";
            var s = GameSession.Instance;
            if (s == null) return "no session";

            s.State.oxygen = 40f;
            s.Interact("oxygenCellB");

            var t = GameObject.Find("OxygenCellB");
            if (t != null)
            {
                Vector3 target = t.transform.position + new Vector3(0f, 0.1f, -0.9f);
                cam.transform.position = target + new Vector3(0f, 0.35f, 0f);
                cam.transform.LookAt(t.transform.position + Vector3.up * 0.1f);
            }

            ScreenCapture.CaptureScreenshot(file);
            return file + " | oxy=" + s.State.oxygen.ToString("0.0") + " | target=" + (t != null ? t.transform.position.ToString() : "none");
        }
    }
}
