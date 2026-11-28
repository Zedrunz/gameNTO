using System.Collections.Generic;
using UnityEngine;

namespace Glubina
{
    /// <summary>
    /// Строит видимые консоли устройств из примитивов.
    /// Геометрия задаётся данными устройства (spawn), поэтому новый элемент появляется
    /// без правки этого файла.
    /// </summary>
    public static class DeviceVisuals
    {
        public static GameObject Build(DeviceConfig d, Transform parent)
        {
            var sp = d.spawn;
            if (sp == null) return null;

            var root = new GameObject(string.IsNullOrEmpty(d.objectName) ? "Device_" + d.id : d.objectName);
            root.transform.SetParent(parent, false);
            root.transform.position = new Vector3(sp.x, sp.y, sp.z);
            root.transform.rotation = Quaternion.Euler(0f, sp.yaw, 0f);

            Color accent;
            if (!ColorUtility.TryParseHtmlString(sp.color, out accent)) accent = new Color(0.6f, 0.8f, 0.4f);

            var panelMat = MakeMaterial("Panel", new Color(0.13f, 0.14f, 0.16f));
            var accentMat = MakeMaterial("Accent", accent);
            var trimMat = MakeMaterial("Trim", new Color(0.55f, 0.58f, 0.6f));

            // Панель на стене и рамка.
            var panel = Primitive(PrimitiveType.Cube, root.transform, new Vector3(0f, 0f, 0.03f),
                new Vector3(sp.sx, sp.sy, 0.06f), panelMat, "Panel");
            var frame = Primitive(PrimitiveType.Cube, root.transform, new Vector3(0f, 0f, 0.06f),
                new Vector3(sp.sx * 0.94f, sp.sy * 0.9f, 0.03f), trimMat, "Frame");
            frame.transform.localScale = new Vector3(sp.sx * 0.94f, sp.sy * 0.9f, 0.03f);

            switch (d.kind)
            {
                case DeviceKinds.AirValve:
                    Primitive(PrimitiveType.Cylinder, root.transform, new Vector3(0f, 0.02f, 0.16f),
                        new Vector3(0.34f, 0.06f, 0.34f), accentMat, "Wheel")
                        .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Primitive(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.02f, 0.20f),
                        new Vector3(0.7f, 0.05f, 0.04f), trimMat, "SpokeH");
                    Primitive(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.02f, 0.20f),
                        new Vector3(0.05f, 0.7f, 0.04f), trimMat, "SpokeV");
                    break;

                case DeviceKinds.ReactorSwitch:
                    Primitive(PrimitiveType.Cylinder, root.transform, new Vector3(0f, -0.02f, 0.17f),
                        new Vector3(0.16f, 0.05f, 0.16f), accentMat, "Button")
                        .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    Primitive(PrimitiveType.Cylinder, root.transform, new Vector3(0f, -0.02f, 0.13f),
                        new Vector3(0.22f, 0.04f, 0.22f), trimMat, "Bezel")
                        .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    break;

                case DeviceKinds.Compressor:
                    Primitive(PrimitiveType.Cube, root.transform, new Vector3(0f, -0.05f, 0.16f),
                        new Vector3(0.07f, 0.34f, 0.07f), trimMat, "Lever");
                    Primitive(PrimitiveType.Sphere, root.transform, new Vector3(0f, 0.14f, 0.16f),
                        new Vector3(0.12f, 0.12f, 0.12f), accentMat, "LeverKnob");
                    Primitive(PrimitiveType.Cube, root.transform, new Vector3(0f, -0.02f, 0.11f),
                        new Vector3(0.26f, 0.42f, 0.03f), panelMat, "Slot");
                    break;

                case DeviceKinds.SupplyCrate:
                    root.transform.rotation = Quaternion.identity;
                    Primitive(PrimitiveType.Cube, root.transform, new Vector3(0f, 0f, 0f),
                        new Vector3(0.72f, 0.86f, 0.72f), panelMat, "CrateBody");
                    Primitive(PrimitiveType.Cube, root.transform, new Vector3(0f, 0.22f, 0f),
                        new Vector3(0.74f, 0.12f, 0.74f), accentMat, "Stripe");
                    break;

                case DeviceKinds.BreachPatch:
                    Primitive(PrimitiveType.Cube, root.transform, new Vector3(0f, 0f, 0.05f),
                        new Vector3(sp.sx * 1.4f, sp.sy, 0.08f), accentMat, "Crack");
                    break;
            }

            return root;
        }

        private static GameObject Primitive(PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, string name)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            var c = go.GetComponent<Collider>();
            if (c != null) Object.DestroyImmediate(c);
            return go;
        }

        private static Material MakeMaterial(string name, Color color)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            var m = new Material(shader) { name = "dev_" + name };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            m.color = color;
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.35f);
            return m;
        }
    }
}
