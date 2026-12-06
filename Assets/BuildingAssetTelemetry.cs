using Assets;
using Phoenix3D.Charts;
using System;
using System.Collections.Generic;
using UnityEditor.VersionControl;
using UnityEngine;

public class BuildingAssetTelemetry : MonoBehaviour
{
    [SerializeField] private List<AssetThresholdConfig> assetConfigs = new List<AssetThresholdConfig>();

    private readonly Dictionary<string, AssetTelemetryState> _statesById = new Dictionary<string, AssetTelemetryState>();
    private Dictionary<string, TelemetryRingBuffer> _telemetryBufferByAssetId = new();

    public event Action<string> OnAssetTelemetryUpdated;

    [SerializeField] private EventHub eventHub;
    private int historyCapacity = 128;

    private void OnEnable()
    {
        if (eventHub != null)
        {
            eventHub.OnTelemetryReceived += HandleTelemetryReceived;
        }

     
    }

    private void OnDisable()
    {
        if (eventHub != null)
        {
            eventHub.OnTelemetryReceived -= HandleTelemetryReceived;
        }
    }

    private void Awake()
    {
        foreach (AssetThresholdConfig cfg in assetConfigs)
        {
            if (string.IsNullOrEmpty(cfg.assetId)) continue;

            _statesById[cfg.assetId] = new AssetTelemetryState
            {
                AssetId = cfg.assetId,
                DisplayName = string.IsNullOrEmpty(cfg.displayName) ? cfg.assetId : cfg.displayName,
                MetricName = cfg.metricName,
                Unit = cfg.unit,
                Value = 0f,
                LastSeenUnscaledTime = -999f,
                WarningThreshold = cfg.warningThreshold,
                CriticalThreshold = cfg.criticalThreshold,
                StaleAfterSeconds = cfg.staleAfterSeconds,
                ReverseThreshold = cfg.reverseThreshold,
            };
        }
    }

    private void HandleTelemetryReceived(TelemetryReadingPayload reading)
    {
        RecordReading(
            reading.assetId,
            reading.value,
            reading.metricName,
            reading.unit
        );
    }

    public void RecordReading(string assetId, float value, string metricName = null, string unit = null)
    {
        if (string.IsNullOrEmpty(assetId)) return;

        if (!_statesById.TryGetValue(assetId, out AssetTelemetryState state))
        {
            state = new AssetTelemetryState
            {
                AssetId = assetId,
                DisplayName = assetId,
                MetricName = metricName ?? "Telemetry",
                Unit = unit ?? "",
                WarningThreshold = 10f,
                CriticalThreshold = 15f,
                StaleAfterSeconds = 10f, 
                ReverseThreshold = false
            };
            _statesById[assetId] = state;
        }

        if (!string.IsNullOrEmpty(metricName)) state.MetricName = metricName;
        if (!string.IsNullOrEmpty(unit)) state.Unit = unit;

        state.Value = value;
        state.LastSeenUnscaledTime = Time.unscaledTime;

        if (!_telemetryBufferByAssetId.TryGetValue(assetId, out TelemetryRingBuffer buffer))
        {
            buffer = new TelemetryRingBuffer(historyCapacity);
            _telemetryBufferByAssetId[assetId] = buffer;
        }

        buffer.Push(new TelemetryHistorySample
        {
            value = state.Value,
            timestamp = state.LastSeenUnscaledTime,
            severity = state.Severity,
            isStale = state.IsStale,
        });

        OnAssetTelemetryUpdated?.Invoke(assetId);
    }

    public bool TryGetState(string assetId, out AssetTelemetryState state)
    {
        if (string.IsNullOrEmpty(assetId))
        {
            state = null;
            return false;
        }
        return _statesById.TryGetValue(assetId, out state);
    }
    public int CopyHistory(string assetId, TelemetryHistorySample[] destination)
    {
        if (string.IsNullOrEmpty(assetId) || destination == null)
        {
            return 0;
        }

        if (_telemetryBufferByAssetId.TryGetValue(assetId, out TelemetryRingBuffer buffer))
        {
            return buffer.CopyChronological(destination);
        }

        return 0;
    }
}