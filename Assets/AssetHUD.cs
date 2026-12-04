using UnityEngine;
using TMPro;
using Assets;

public class AssetHUD : MonoBehaviour
{
    [SerializeField] private BuildingSelectionController selectionController;
    [SerializeField] private BuildingAssetTelemetry telemetryStore;

    [Header("HUD Readouts")]
    [SerializeField] private GameObject inspectorContentRoot;
    [SerializeField] private TextMeshProUGUI titleText;
    [SerializeField] private TextMeshProUGUI metricText;
    [SerializeField] private TextMeshProUGUI statusText;
    [SerializeField] private TextMeshProUGUI freshnessText;

    private void OnEnable()
    {
        if (selectionController != null)
        {
            Debug.Log("subscribed to OnSelectionChanged in HUD");

            selectionController.OnSelectionChanged += HandleSelectionChanged;
        }
        if (telemetryStore != null)
        {
            Debug.Log("subscribed to OnAssetTelemetryUpdated in HUD");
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

    private void HandleSelectionChanged(string _)
    {
        Debug.Log("HUD HandleSelectionChanged");
        RefreshHUD();
    }

    private void HandleAssetTelemetryUpdated(string updatedAssetId)
    {
        Debug.Log("HUD HandleAssetTelemetryUpdated");
        if (selectionController != null && selectionController.SelectedAssetId == updatedAssetId)
        {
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
            if (metricText != null) metricText.text = "";
            if (statusText != null) statusText.text = "";
            if (freshnessText != null) freshnessText.text = "";
            return;
        }
 

        if (inspectorContentRoot != null) inspectorContentRoot.SetActive(true);

        float ageSeconds = state.LastSeenUnscaledTime < 0f
            ? -1f
            : Mathf.Max(0f, Time.unscaledTime - state.LastSeenUnscaledTime);

        if (titleText != null) titleText.text = $"{state.DisplayName} ({state.AssetId})";
        if (metricText != null) metricText.text = $"{state.MetricName}: {state.Value:0.0} {state.Unit}";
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
}