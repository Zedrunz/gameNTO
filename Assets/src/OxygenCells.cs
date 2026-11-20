using UnityEngine;

[ExecuteAlways]
public class OxygenCells : MonoBehaviour
{
    [SerializeField] private OxygenGauge gauge;
    [SerializeField] private Renderer[] cells;
    [SerializeField] private Color fullColor = new Color(0.22f, 0.85f, 0.35f, 1f);
    [SerializeField] private Color emptyColor = new Color(0.9f, 0.2f, 0.2f, 1f);

    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private MaterialPropertyBlock block;

    private void OnEnable()
    {
        EnsureBlock();
        if (gauge == null) return;
        gauge.OnOxygenChanged += UpdateCells;
        UpdateCells(gauge.Oxygen);
    }

    private void OnDisable()
    {
        if (gauge != null) gauge.OnOxygenChanged -= UpdateCells;
    }

    private void OnValidate()
    {
        EnsureBlock();
        if (gauge != null) UpdateCells(gauge.Oxygen);
    }

    private void EnsureBlock()
    {
        if (block == null) block = new MaterialPropertyBlock();
    }

    private void UpdateCells(float oxygen)
    {
        if (cells == null || cells.Length == 0) return;

        EnsureBlock();
        int redCount = Mathf.Clamp(Mathf.FloorToInt((100f - oxygen) / 25f), 0, cells.Length);
        for (int i = 0; i < cells.Length; i++)
        {
            if (cells[i] == null) continue;
            Color color = i < redCount ? emptyColor : fullColor;
            block.SetColor(BaseColorId, color);
            block.SetColor(EmissionColorId, color * 0.6f);
            cells[i].SetPropertyBlock(block);
        }
    }
}
