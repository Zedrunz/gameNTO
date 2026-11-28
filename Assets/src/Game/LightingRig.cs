using UnityEngine;
using UnityEngine.Rendering;

namespace Glubina
{
    /// <summary>
    /// Только заполняющий ambient. Отдельные источники света в отсеке
    /// расставлены в сцене вручную и кодом не создаются.
    /// </summary>
    public static class LightingRig
    {
        public static void Apply()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.37f, 0.43f);
        }
    }
}
