using TMPro;
using UnityEngine;
using Assets;
using System.Collections.Generic;
using UnityEngine.UI;
public class SelectableBuildingAsset : MonoBehaviour
{
 

    [Header("Identity")]
    [SerializeField] private string assetId = "room_1";
    [SerializeField] private string displayName = "Room 1";
    [SerializeField] private AssetCategory category = AssetCategory.Room;


    [Header("Visual Highlight")]
    [SerializeField] private GameObject selectionIndicator;

    [Header("Telemetry Status Visuals")]
    [SerializeField] private List<Renderer> targetRenderers = new();
    [SerializeField] private string colorPropertyName = "_BaseColor"; // Use "_Color" for Built-in Standard shader
    [SerializeField] private GameObject statusBadgeRoot;
    [SerializeField] private TextMeshProUGUI statusBadgeLabel;

    [SerializeField] private SelectableBuildingAssetInfo assetInfo;

    [Header("Selection & Camera Focus")]
    [SerializeField] private Transform focusPoint;
    [SerializeField] private float focusDistanceMultiplier = 1.8f;

    private MaterialPropertyBlock _propBlock; // lets you override shader properties (like color, float, texture, or vector) on a specific Renderer or Graphics.RenderMesh call without instantiating a new Material or altering the shared material asset
    private int _colorPropertyId;



    public string AssetId => assetId;
    public string DisplayName => displayName;
    public AssetCategory Category => category;


    private void Awake()
    {
        _propBlock = new MaterialPropertyBlock();
        _colorPropertyId = Shader.PropertyToID(colorPropertyName);

        if (targetRenderers.Count > 0)
        {
            targetRenderers.Add(GetComponentInChildren<Renderer>());
        }
    }

    public void SetSelected(bool isSelected)
    {
        if (selectionIndicator != null)
        {

            selectionIndicator.SetActive(isSelected);
        }
    }

    public void ApplyTelemetryVisuals(AlertLevel severity, bool isStale, bool hasData)
    {
        bool shouldOverrideColor = false;
        Color overrideColor = Color.white;
        //string badgeText = "";
        bool showBadge = false;

        if (hasData && isStale)
        {
            shouldOverrideColor = true;
            overrideColor = assetInfo.staleColor;
            //badgeText = "STALE";
            showBadge = true;
            statusBadgeRoot.GetComponent<Image>().sprite = assetInfo.staleSprite;

        }
        else if (hasData && severity == AlertLevel.Critical)
        {
            shouldOverrideColor = true;
            overrideColor = assetInfo.criticalColor;
            //badgeText = "CRIT";
            showBadge = true;
            statusBadgeRoot.GetComponent<Image>().sprite = assetInfo.criticalSprite;

        }
        else if (hasData && severity == AlertLevel.Warning)
        {
            shouldOverrideColor = true;
            overrideColor = assetInfo.warningColor;
            //badgeText = "WARN";
            showBadge = true;
            statusBadgeRoot.GetComponent<Image>().sprite = assetInfo.warningSpite;
        }

        foreach (Renderer renderer in targetRenderers)
        {
            if (shouldOverrideColor)
            {

                renderer.GetPropertyBlock(_propBlock);
                _propBlock.SetColor(_colorPropertyId, overrideColor);
                renderer.SetPropertyBlock(_propBlock);
                statusBadgeRoot.GetComponent<Image>().color = overrideColor;
            }
            else
            {
                // Clears the property block override so the original material renders as-is
                renderer.SetPropertyBlock(null);

            }

        }

        if (statusBadgeRoot != null)
        {
            statusBadgeRoot.SetActive(showBadge);
        }

        //if (statusBadgeLabel != null)
        //{
        //    statusBadgeLabel.text = badgeText;
        //}
    }

    public Vector3 GetFocusWorldPosition()
    {
        if (focusPoint != null)
        {
            return focusPoint.position;
        }

        if (TryGetComponent<Collider>(out Collider col))
        {
            return col.bounds.center;
        }

        Renderer rend = GetComponentInChildren<Renderer>();
        return rend != null ? rend.bounds.center : transform.position;
    }

    public float GetRecommendedFocusDistance()
    {
        float radius = 2.0f;

        if (TryGetComponent<Collider>(out Collider col))
        {
            radius = Mathf.Max(col.bounds.extents.magnitude, 0.5f);
        }
        else
        {
            Renderer rend = GetComponentInChildren<Renderer>();
            if (rend != null)
            {
                radius = Mathf.Max(rend.bounds.extents.magnitude, 0.5f);
            }
        }

        return radius * focusDistanceMultiplier;
    }
}
