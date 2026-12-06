using Assets;
using Phoenix3D.Charts;
using UnityEngine;

public class TelemetryChart : MonoBehaviour
{
    [SerializeField] private P3DChartUGUI chart;
    [SerializeField] private BuildingAssetTelemetry telemetryStore;
    [SerializeField] private int maxPoints = 120;

    private readonly TelemetryHistorySample[] _historyScratch = new TelemetryHistorySample[256];
    private string _boundAssetId;

    private void Awake()
    {
        chart.RemoveSeries("default");
    }

    private void OnEnable()
    {
        if (telemetryStore != null)
        {
            telemetryStore.OnAssetTelemetryUpdated += HandleTelemetryUpdated;
        }

        if (!string.IsNullOrEmpty(_boundAssetId))
        {
            BindAsset(_boundAssetId);
        }
    }

    private void OnDisable()
    {
        if (telemetryStore != null)
        {
            telemetryStore.OnAssetTelemetryUpdated -= HandleTelemetryUpdated;
        }
    }

    public void BindAsset(string assetId)
    {
        _boundAssetId = assetId;
        if (chart == null) return;

        chart.ClearData();

        if (string.IsNullOrEmpty(assetId) || telemetryStore == null)
        {
            chart.Title = "No Asset Selected";
            chart.RefreshVisuals();
            return;
        }

        telemetryStore.TryGetState(assetId, out AssetTelemetryState state);

        int count = telemetryStore.CopyHistory(assetId, _historyScratch);
        if (count > 0)
        {
            int startIndex = maxPoints > 0 ? Mathf.Max(0, count - maxPoints) : 0;
            int sliceCount = count - startIndex;
            float[] values = new float[sliceCount];
            string[] labels = new string[sliceCount];

            for (int i = 0; i < sliceCount; i++)
            {
                TelemetryHistorySample sample = _historyScratch[startIndex + i];
                values[i] = sample.value;
                labels[i] = FormatTimeLabel(sample.timestamp);
            }

            chart.SetSeries(assetId, values, labels);
        }
        else if (state != null && state.LastSeenUnscaledTime >= 0f)
        {
            chart.SetSeries(
                assetId,
                new float[] { state.Value },
                new string[] { FormatTimeLabel(state.LastSeenUnscaledTime) }
            );
        }

        chart.Title = state != null && !string.IsNullOrEmpty(state.DisplayName)
            ? $"{state.DisplayName}"
            : assetId;

        chart.RefreshVisuals();
    }

    private void HandleTelemetryUpdated(string assetId)
    {
        if (chart == null || telemetryStore == null) return;
        if (string.IsNullOrEmpty(_boundAssetId) || assetId != _boundAssetId) return;
        if (!telemetryStore.TryGetState(assetId, out AssetTelemetryState state)) return;

        // If no series exists yet for this asset, create this single series first
        if (chart.Data.Series.Count == 0)
        {
            BindAsset(assetId);
            return;
        }

        chart.AppendPoint(_boundAssetId, state.Value, FormatTimeLabel(state.LastSeenUnscaledTime));
        chart.RefreshVisuals();
    }

    private static string FormatTimeLabel(float unscaledTime)
    {
        return unscaledTime < 0f ? "0.0s" : $"{unscaledTime:0.0}s";
    }

    private void EnsureBoundSeries(string assetId, AssetTelemetryState state)
    {
        if (chart == null || string.IsNullOrEmpty(assetId)) return;

        chart.RemoveSeries("default");

        int count = telemetryStore != null ? telemetryStore.CopyHistory(assetId, _historyScratch) : 0;
        if (count > 0)
        {
            int startIndex = maxPoints > 0 ? Mathf.Max(0, count - maxPoints) : 0;
            int sliceCount = count - startIndex;
            float[] values = new float[sliceCount];
            string[] labels = new string[sliceCount];

            for (int i = 0; i < sliceCount; i++)
            {
                TelemetryHistorySample sample = _historyScratch[startIndex + i];
                values[i] = sample.value;
                labels[i] = FormatTimeLabel(sample.timestamp);
            }

            chart.SetSeries(assetId, values, labels);
        }
        else if (state != null && state.LastSeenUnscaledTime >= 0f)
        {
            chart.SetSeries(
                assetId,
                new float[] { state.Value },
                new string[] { FormatTimeLabel(state.LastSeenUnscaledTime) }
            );
        }
    }

    public void OnTelemetryUpdatedForBoundAsset(string updatedAssetId)
    {
        if (chart == null || telemetryStore == null) return;
        if (string.IsNullOrEmpty(_boundAssetId) || updatedAssetId != _boundAssetId) return;
        if (!telemetryStore.TryGetState(updatedAssetId, out AssetTelemetryState state)) return;

        string label = FormatTimeLabel(state.LastSeenUnscaledTime);

        try
        {
            chart.AppendPoint(_boundAssetId, state.Value, label);
        }
        catch (System.ArgumentException)
        {
            // Series wasn't registered on the chart yet—seed it now, then append if needed
            EnsureBoundSeries(_boundAssetId, state);
        }

        chart.RefreshVisuals();
    }
}

