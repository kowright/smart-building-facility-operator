using System;
using System.Linq;
using UnityEngine;

namespace Phoenix3D.Charts
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(UnityEngine.UI.Image))]
    [AddComponentMenu("UI/Phoenix3D Chart Theme Group")]
    public sealed class P3DChartThemeGroup : MonoBehaviour
    {
        [Tooltip("Installed dashboard preset applied to this background and descendant charts.")]
        [SerializeField] string themeId = "porcelain";
        bool dirty = true;
        ChartTheme current;
        public string ThemeId { get => themeId; set { themeId = value; ApplyTheme(); } }
        public ChartTheme CurrentTheme => current;
        public event Action<ChartTheme> ThemeChanged;
        public static ChartTheme[] AvailableThemes() => ChartThemeCatalog.AvailableThemes();
        void OnEnable() { dirty = true; }
        void OnValidate() { dirty = true; }
        void OnTransformChildrenChanged() { dirty = true; }
        void Update() { if (dirty) { dirty = false; ApplyTheme(); } }
        public bool Owns(Transform child) => child.GetComponentInParent<P3DChartThemeGroup>(true) == this;
        public void ApplyToChart(P3DChartUGUI chart)
        {
            if (chart == null || chart.IgnoreGroupTheme || !Owns(chart.transform)) return;
            var selected = current != null && current.Id == themeId ? current : AvailableThemes().FirstOrDefault(t => t.Id == themeId);
            if (selected == null) return;
            chart.Theme = selected;
        }
        public void ApplyTheme()
        {
            var themes = AvailableThemes();
            var selected = themes.FirstOrDefault(t => t.Id == themeId);
            if (selected == null) return;
            current = selected;
            var image = GetComponent<UnityEngine.UI.Image>();
            image.sprite = selected.DashboardBackground; image.color = selected.DashboardBackgroundColor; image.raycastTarget = false;
            foreach (var chart in GetComponentsInChildren<P3DChartUGUI>(true))
                ApplyToChart(chart);
            foreach (var graphic in GetComponentsInChildren<P3DThemeGraphic>(true))
                if (Owns(graphic.transform)) graphic.Apply(selected);
            foreach (var binding in GetComponentsInChildren<P3DChartSeriesColors>(true))
                if (Owns(binding.transform)) binding.Apply();
            ThemeChanged?.Invoke(selected);
        }
    }
}
