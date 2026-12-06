using UnityEngine;
using TMPro;
using Assets;
using UnityEngine.UI;

public class AssetHUD : MonoBehaviour
{
    [SerializeField] private BuildingSelectionController selectionController;
    [SerializeField] private BuildingAssetTelemetry telemetryStore;
    [SerializeField] private TelemetryChart telemetryChart;

    [Header("HUD Readouts")]
    [SerializeField] private GameObject inspectorContentRoot;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI valueText;
    [SerializeField] private TextMeshProUGUI infoText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI freshnessText;
    [SerializeField] private SelectableBuildingAssetInfo assetInfo;

    [SerializeField] private Image leftImage;
    [SerializeField] private Image rightImage;

    private void OnEnable()
    {
        Debug.Log("Enable AssetHUD");
        if (selectionController != null)
        {
            Debug.Log("AssetHID subscrubed");
            selectionController.OnSelectionChanged += HandleSelectionChanged;
        }
        if (telemetryStore != null)
        {
            telemetryStore.OnAssetTelemetryUpdated += HandleAssetTelemetryUpdated;
        }
        RefreshHUD();
    }

    private void OnDisable()
    {
        if (selectionController != null)
        {
            selectionController.OnSelectionChanged -= HandleSelectionChanged;
        }
        if (telemetryStore != null)
        {
            telemetryStore.OnAssetTelemetryUpdated -= HandleAssetTelemetryUpdated;
        }
    }

    private void Update()
    {
        // Keeps age ("stale") current even when no new packet arrives 
        RefreshHUD();
    }

    private void HandleSelectionChanged(string id)
    {
        if (telemetryChart != null)
        {
            Debug.Log("BindAsset");
            telemetryChart.BindAsset(id);
        }
        RefreshHUD();
    }

    private void HandleAssetTelemetryUpdated(string updatedAssetId)
    {
        if (selectionController != null && selectionController.SelectedAssetId == updatedAssetId)
        {
            if (telemetryChart != null)
            {
                telemetryChart.OnTelemetryUpdatedForBoundAsset(updatedAssetId);
            }
            RefreshHUD();
        }
    }

    private void RefreshHUD()
    {

        string selectedId = selectionController != null ? selectionController.SelectedAssetId : null;
        
        if (string.IsNullOrEmpty(selectedId) || telemetryStore == null || !telemetryStore.TryGetState(selectedId, out AssetTelemetryState state))
        {
     
            if (inspectorContentRoot != null) inspectorContentRoot.SetActive(false);
            if (titleText != null) titleText.text = "Select a room or equipment asset";
            if (valueText != null) valueText.text = "";
            if (infoText != null) infoText.text = ""; 
            if (statusText != null) statusText.text = "";
            if (freshnessText != null) freshnessText.text = "";
            return;
        }
 

        if (inspectorContentRoot != null) inspectorContentRoot.SetActive(true);

        float ageSeconds = state.LastSeenUnscaledTime < 0f
            ? -1f
            : Mathf.Max(0f, Time.unscaledTime - state.LastSeenUnscaledTime);

        if (titleText != null) titleText.text = $"{state.DisplayName} ({state.AssetId})";
        if (valueText != null) valueText.text = $"{state.Value:0.0} {state.Unit}";
        if (infoText != null) infoText.text = $"Unit: {state.MetricName}\nWarning Threshold: {state.WarningThreshold} {state.Unit}\nCritical Threshold: {state.CriticalThreshold} {state.Unit}";
        bool hasData = state.LastSeenUnscaledTime >= 0f;
        ApplyStatusVisuals(state.Severity, state.IsStale, hasData);
        if (statusText != null) statusText.text = $"Status: {state.Severity}";
        if (freshnessText != null)
        {
            if (ageSeconds < 0f)
            {
                freshnessText.text = "Feed: No data yet";
            }
            else if (state.IsStale)
            {
                freshnessText.text = $"Feed: STALE ({ageSeconds:0.0}s ago)";
            }
            else
            {
                freshnessText.text = $"Feed: Live ({ageSeconds:0.0}s ago)";
            }
        }
    }

    public void ApplyStatusVisuals(AlertLevel severity, bool isStale, bool hasData)
    {
        bool shouldOverrideColor = false;
        Color overrideColor = Color.white;
        bool showBadge = false;

        if (hasData && isStale)
        {
            shouldOverrideColor = true;
            overrideColor = assetInfo.staleColor;
            //badgeText = "STALE";
            showBadge = true;
            leftImage.sprite = rightImage.sprite = assetInfo.staleSprite;

        }
        else if (hasData && severity == AlertLevel.Critical)
        {
            shouldOverrideColor = true;
            overrideColor = assetInfo.criticalColor;
            //badgeText = "CRIT";
            showBadge = true;
            leftImage.sprite = rightImage.sprite = assetInfo.criticalSprite;

        }
        else if (hasData && severity == AlertLevel.Warning)
        {
            shouldOverrideColor = true;
            overrideColor = assetInfo.warningColor;
            //badgeText = "WARN";
            showBadge = true;
            leftImage.sprite = rightImage.sprite = assetInfo.warningSpite;
        }

        //foreach (Renderer renderer in targetRenderers)
        //{
            if (shouldOverrideColor)
            {

             
          
                leftImage.color = rightImage.color = overrideColor;
            }

        //}

        if (leftImage != null)
        {
            leftImage.gameObject.SetActive(showBadge);
            rightImage.gameObject.SetActive(showBadge);
        }

        //if (statusBadgeLabel != null)
        //{
        //    statusBadgeLabel.text = badgeText;
        //}
    }
}