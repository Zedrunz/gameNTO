using UnityEngine;
using UnityEngine.InputSystem;

public class CameraFollow : MonoBehaviour
{
    public Transform target; // Сюда перетащим сферу
    public float distance = 5f; // Расстояние от камеры до сферы
    public float sensitivity = 0.2f; // Чувствительность мыши

    private float yaw = 0f;
    private float pitch = 20f;

    void Start()
    {
        // Скрываем и фиксируем курсор в центре экрана
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        if (target == null) return;

        // Считываем движение мыши через новую Input System
        if (Mouse.current != null)
        {
            Vector2 mouseDelta = Mouse.current.delta.ReadValue();
            yaw += mouseDelta.x * sensitivity;
            pitch -= mouseDelta.y * sensitivity;
            // Ограничиваем угол наклона вверх-вниз, чтобы камера не переворачивалась
            pitch = Mathf.Clamp(pitch, -20f, 80f);
        }

        // Вычисляем поворот и позицию камеры вокруг сферы
        Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
        Vector3 position = target.position - (rotation * Vector3.forward * distance);

        transform.rotation = rotation;
        transform.position = position;
    }
}
