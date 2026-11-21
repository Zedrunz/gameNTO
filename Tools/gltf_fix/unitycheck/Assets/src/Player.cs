using UnityEngine;
using UnityEngine.InputSystem; // 1. подключаем новую систему ввода

public class Player : MonoBehaviour
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private float edgeSize = 20f;      // ширина зоны у края в пикселях
    [SerializeField] private float angleup = 20f;
    [SerializeField] private float angledown = 20f;


    void Start()
    {
        Cursor.lockState = CursorLockMode.Confined;
    }

    // Update is called once per frame
    void Update()
    {
        Vector2 mousePos = Mouse.current.position.ReadValue();
        float pitch = Mathf.DeltaAngle(0f, transform.eulerAngles.x);

        if (mousePos.x <= edgeSize)
        {
            transform.Rotate(Vector3.up, -speed * Time.deltaTime, Space.World);
        }
        else if (mousePos.x >= Screen.width - edgeSize)
        {
            transform.Rotate(Vector3.up,speed * Time.deltaTime, Space.World);
        }
        if (mousePos.y <= edgeSize && pitch < angledown)
        {
            transform.Rotate(Vector3.right, speed * Time.deltaTime, Space.Self);
        }
        else if (mousePos.y >= Screen.height - edgeSize && pitch > -angleup)
        {
            transform.Rotate(Vector3.right, -speed * Time.deltaTime, Space.Self);
        }
    }
}
