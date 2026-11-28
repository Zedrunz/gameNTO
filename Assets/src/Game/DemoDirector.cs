using System.Collections;
using UnityEngine;

namespace Glubina
{
    /// <summary>
    /// Демонстрационный прогон: камера встаёт в заранее проверенные точки у каждого устройства
    /// и «нажимает» их через ту же точку входа, что и мышь игрока.
    /// </summary>
    public class DemoDirector : MonoBehaviour
    {
        public static bool Active { get; private set; }
        private static DemoDirector instance;

        private GameSession session;
        private Camera cam;
        private string caption = "";

        public static void StartDemo()
        {
            if (instance != null) return;
            var go = new GameObject("DemoDirector");
            instance = go.AddComponent<DemoDirector>();
            Active = true;
        }

        public static void StopDemo()
        {
            if (instance != null) Destroy(instance.gameObject);
            instance = null;
            Active = false;
        }

        private void Awake()
        {
            session = GameSession.Instance;
            cam = Camera.main;
            StartCoroutine(Run());
        }

        private void Update()
        {
            if (session == null) session = GameSession.Instance;
            if (session != null && session.Hud != null) session.Hud.SetDemoCaption(caption);
        }

        private IEnumerator Run()
        {
            yield return new WaitForSeconds(0.8f);

            caption = "1 / 7   Отсек «Глубина»: кислород уходит постоянно";
            yield return Move(new Vector3(1.9f, 3.15f, -4.9f), new Vector3(1.4f, 2.85f, -9.2f), 3.0f);

            caption = "2 / 7   Вентиль даёт воздух, но снижает давление";
            yield return Move(new Vector3(2.2f, 2.95f, -6.55f), new Vector3(2.2f, 2.6f, -9.2f), 2.2f);
            session.Interact("airValve");
            yield return new WaitForSeconds(2.2f);

            caption = "3 / 7   Компрессор поднимает давление, тратя кислород";
            yield return Move(new Vector3(1.05f, 2.85f, -2.85f), new Vector3(-1.3f, 2.4f, -2.85f), 2.0f);
            session.Interact("compressor");
            yield return new WaitForSeconds(3.0f);

            caption = "4 / 7   Реактор пускается только при давлении 50% и выше";
            yield return Move(new Vector3(1.05f, 2.85f, -4.55f), new Vector3(-1.3f, 2.4f, -4.55f), 2.0f);
            session.Interact("reactorSwitch");
            yield return new WaitForSeconds(2.2f);

            caption = "5 / 7   В каждом документе — одна цифра кода";
            yield return Move(new Vector3(1.45f, 3.75f, 4.55f), new Vector3(1.45f, 3.83f, 2.39f), 2.0f);
            Collect("list1");
            yield return new WaitForSeconds(0.7f);
            yield return Move(new Vector3(5.35f, 3.15f, 3.05f), new Vector3(7.08f, 3.25f, 1.12f), 1.9f);
            Collect("list2");
            yield return new WaitForSeconds(0.7f);
            yield return Move(new Vector3(3.37f, 3.30f, -6.95f), new Vector3(3.37f, 3.37f, -9.37f), 1.9f);
            Collect("list3");
            yield return new WaitForSeconds(1.5f);

            caption = "6 / 7   Сейф: код из документов — 472";
            yield return Move(new Vector3(5.10f, 2.60f, 3.30f), new Vector3(7.04f, 0.75f, 1.26f), 2.2f);
            var safe = session.GetDevice("documentSafe");
            if (safe != null)
            {
                session.Interact("documentSafe");
                yield return new WaitForSeconds(1.4f);
                session.SubmitCode(session.Code, safe);
                yield return new WaitForSeconds(2.4f);
            }

            caption = "7 / 7   Шлюз открыт — цикл замкнут";
            yield return Move(new Vector3(1.75f, 3.05f, -3.95f), new Vector3(-1.74f, 2.48f, -6.53f), 2.2f);
            session.TryExit();
            yield return new WaitForSeconds(1.8f);
            caption = "";
        }

        private void Collect(string name)
        {
            var p = GameObject.Find(name);
            if (p == null) return;
            var c = p.GetComponent<DocumentCollector>();
            if (c != null) c.Collect();
            var vap = p.GetComponent<InspectableVaporize>();
            if (vap != null) Destroy(vap);
            p.SetActive(false);
        }

        private IEnumerator Move(Vector3 from, Vector3 target, float seconds)
        {
            var startPos = cam.transform.position;
            var startRot = cam.transform.rotation;
            var endRot = Quaternion.LookRotation((target - from).normalized, Vector3.up);

            float k = 0f;
            while (k < 1f)
            {
                k += Time.deltaTime / Mathf.Max(0.15f, seconds * 0.6f);
                float e = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(k));
                cam.transform.position = Vector3.Lerp(startPos, from, e);
                cam.transform.rotation = Quaternion.Slerp(startRot, endRot, e);
                yield return null;
            }
            cam.transform.position = from;
            cam.transform.rotation = endRot;
            yield return new WaitForSeconds(seconds * 0.4f);
        }
    }
}
