using UnityEngine;

public class button : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }
    private bool busy;

    private void OnMouseDown()
    {
        Debug.Log("Нажали на 3D-кнопку!");
        if (!busy) StartCoroutine(PressAnim());

        // Здесь будет действие кнопки.
    }

    private System.Collections.IEnumerator PressAnim()
    {
        busy = true;
        Vector3 p0 = transform.localPosition;
        Vector3 camPos = Camera.main != null ? Camera.main.transform.position : transform.position + transform.forward;
        Vector3 dir = (transform.position - camPos).normalized * 0.02f;
        Vector3 d = transform.InverseTransformDirection(dir);
        float k = 0f;
        while (k < 1f)
        {
            k += Time.deltaTime / 0.06f;
            transform.localPosition = p0 + d * Mathf.Clamp01(k);
            yield return null;
        }
        k = 0f;
        while (k < 1f)
        {
            k += Time.deltaTime / 0.08f;
            transform.localPosition = p0 + d * (1f - Mathf.Clamp01(k));
            yield return null;
        }
        transform.localPosition = p0;
        busy = false;
    }
    // Update is called once per frame
    void Update()
    {
        
    }
}
