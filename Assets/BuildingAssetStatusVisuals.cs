using System;
using System.Collections.Generic;
using System.Text;

namespace Assets
{
    using System.Collections.Generic;
    using UnityEngine;

    public class AssetTelemetryStatusVisuals : MonoBehaviour
    {
        [SerializeField] private BuildingAssetTelemetry telemetryStore;
        [SerializeField] private List<SelectableBuildingAsset> assets = new List<SelectableBuildingAsset>();

        private void Awake()
        {
            if (assets.Count == 0)
            {
                //assets.AddRange(FindObjectsByType<SelectableBuildingAsset>(FindObjectsSortMode.None));
                assets.AddRange(FindObjectsByType<SelectableBuildingAsset>(FindObjectsInactive.Exclude));
            }
        }

        private void OnEnable()
        {
            if (telemetryStore != null)
            {
                telemetryStore.OnAssetTelemetryUpdated += HandleAssetUpdated;
            }
            RefreshAllAssets();
        }

        private void OnDisable()
        {
            if (telemetryStore != null)
            {
                telemetryStore.OnAssetTelemetryUpdated -= HandleAssetUpdated;
            }
        }

        private void Update()
        {
            // Ensures STALE transitions appear even when no new packet arrives
            RefreshAllAssets();
        }

        private void HandleAssetUpdated(string assetId)
        {
            foreach (SelectableBuildingAsset asset in assets)
            {
                if (asset != null && asset.AssetId == assetId)
                {
                    RefreshAsset(asset);
                }
            }
        }

        private void RefreshAllAssets()
        {
            if (telemetryStore == null) return;

            foreach (SelectableBuildingAsset asset in assets)
            {
                if (asset != null)
                {
                    RefreshAsset(asset);
                }
            }
        }

        private void RefreshAsset(SelectableBuildingAsset asset)
        {
            if (telemetryStore == null || !telemetryStore.TryGetState(asset.AssetId, out AssetTelemetryState state))
            {
                asset.ApplyTelemetryVisuals(AlertLevel.Normal, isStale: false, hasData: false);
                return;
            }

            bool hasData = state.LastSeenUnscaledTime >= 0f;
            asset.ApplyTelemetryVisuals(state.Severity, state.IsStale, hasData);
        }
    }
}
