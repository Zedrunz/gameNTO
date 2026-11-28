using UnityEngine;
using UnityEngine.Rendering;

namespace Glubina
{
    /// <summary>
    /// Мягкий свет для читаемости отсека: заполняющий ambient и лампы у интерактивных объектов.
    /// Данные (цвет, интенсивность) — константы сцены, не геймплея.
    /// </summary>
    public static class LightingRig
    {
        public static void Apply()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.37f, 0.43f);

            Add(new Vector3(3.4f, 3.9f, -8.0f), new Color(0.75f, 0.85f, 1f), 0.9f, 9f, "Light_Valve");
            Add(new Vector3(-0.9f, 3.9f, -3.2f), new Color(1f, 0.86f, 0.65f), 0.8f, 8f, "Light_Switches");
            Add(new Vector3(6.9f, 2.8f, 2.2f), new Color(1f, 0.9f, 0.72f), 0.9f, 9f, "Light_Safe");
            Add(new Vector3(-1.2f, 3.6f, -6.0f), new Color(0.85f, 0.9f, 1f), 0.8f, 8f, "Light_Door");
            Add(new Vector3(4.2f, 4.4f, 0.6f), new Color(0.92f, 0.94f, 1f), 0.7f, 16f, "Light_Center");
            Add(new Vector3(8.4f, 2.4f, 3.6f), new Color(1f, 0.82f, 0.6f), 0.6f, 7f, "Light_Crate");
        }

        private static void Add(Vector3 pos, Color color, float intensity, float range, string name)
        {
            var existing = GameObject.Find(name);
            var go = existing != null ? existing : new GameObject(name);
            go.transform.position = pos;
            var l = go.GetComponent<Light>();
            if (l == null) l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
            l.shadows = LightShadows.None;
            l.renderMode = LightRenderMode.ForcePixel;
        }
    }
}
