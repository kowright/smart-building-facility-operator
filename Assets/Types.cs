using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Assets
{

    #region Telemetry
    [Serializable]
    public struct TelemetryReadingPayload
    {
        public string assetId;
        public float value;
        public string metricName;
        public string unit;
    }

    [Serializable]
    public class AssetThresholdConfig
    {
        public string assetId;
        public string displayName;
        public string metricName = "Power";
        public string unit = "kW";
        public float warningThreshold = 10f;
        public float criticalThreshold = 15f;
        public float staleAfterSeconds = 10f;
        public bool reverseThreshold;
    }

    public class AssetTelemetryState
    {
        public string AssetId;
        public string DisplayName;
        public string MetricName;
        public string Unit;
        public float Value;
        public float LastSeenUnscaledTime;
        public float WarningThreshold;
        public float CriticalThreshold;
        public float StaleAfterSeconds;

        [Tooltip("By default, thresholds are in the normal range at the lower numbers. Reverse it to have normal range at the higher number")]
        public bool ReverseThreshold;

        public bool IsStale => (Time.unscaledTime - LastSeenUnscaledTime) > StaleAfterSeconds;

        public AlertLevel Severity
        {
            get
            {
                if (LastSeenUnscaledTime < 0f) return AlertLevel.Normal;

                if (ReverseThreshold)
                {

                    // Higher numbers are normal; lower numbers trigger warning/critical
                    if (Value <= CriticalThreshold) return AlertLevel.Critical;
                    if (Value <= WarningThreshold) return AlertLevel.Warning;
                }
                else
                {
                    // Lower numbers are normal; higher numbers trigger warning/critical
                    if (Value >= CriticalThreshold) return AlertLevel.Critical;
                    if (Value >= WarningThreshold) return AlertLevel.Warning;
                }

                return AlertLevel.Normal;
            }
        }
    }

    [Serializable]
    public struct TelemetryHistorySample
    {
        public float value;
        public float timestamp;
        public AlertLevel severity;
        public bool isStale;
    }

    #endregion

    public enum AssetCategory
    {
        Room,
        Equipment
    }
   
    public enum AlertLevel
    {
        Normal,
        Warning,
        Critical
    }
}
