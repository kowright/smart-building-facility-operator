using UnityEngine;

namespace Phoenix3D.Charts
{
    [ExecuteAlways, RequireComponent(typeof(P3DChartUGUI))]
    public sealed class P3DChartSeriesColors : MonoBehaviour
    {
        [Tooltip("Palette index for each series in data order. Zero selects the first color.")]
        public int[] PaletteIndices = { 0, 1 };
        P3DChartUGUI chart;
        bool applying;
        void OnEnable() { chart = GetComponent<P3DChartUGUI>(); chart.Data.Changed += Apply; Apply(); }
        void OnDisable() { if (chart != null) chart.Data.Changed -= Apply; }
        public void Apply()
        {
            if (applying || chart == null || chart.Theme == null) return;
            applying = true;
            try
            {
                for (int i = 0; i < chart.Data.Series.Count && PaletteIndices != null && i < PaletteIndices.Length; i++)
                    chart.SetSeriesColor(chart.Data.Series[i].Id, ChartPalette.Resolve(chart.Theme.Palette, Mathf.Max(0, PaletteIndices[i])));
            }
            finally { applying = false; }
        }
    }
}
