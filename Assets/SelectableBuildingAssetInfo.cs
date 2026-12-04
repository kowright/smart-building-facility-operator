using UnityEngine;

[CreateAssetMenu(fileName = "SelectableBuildingAssetInfo", menuName = "Scriptable Objects/SelectableBuildingAssetInfo")]

public class SelectableBuildingAssetInfo : ScriptableObject
{
    [SerializeField] public Color normalColor = new Color(0.20f, 0.75f, 0.45f, 1f);
    [SerializeField] public Color warningColor = new Color(0.95f, 0.72f, 0.15f, 1f);
    [SerializeField] public Color criticalColor = new Color(0.90f, 0.22f, 0.22f, 1f);
    [SerializeField] public Color staleColor = new Color(0.50f, 0.54f, 0.60f, 1f);
    [SerializeField] public Color noDataColor = new Color(0.32f, 0.35f, 0.40f, 1f);
    [SerializeField] public Sprite criticalSprite;
    [SerializeField] public Sprite warningSpite;
    [SerializeField] public Sprite staleSprite;
}
