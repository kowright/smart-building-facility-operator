using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Phoenix3D.Charts
{
    /// <summary>Canvas wrapper around the same ChartElement. Data supplied before initialization is retained.</summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    [AddComponentMenu("UI/Phoenix3D Chart")]
    public sealed class P3DChartUGUI : MonoBehaviour
    {
        [Tooltip("Chart type to draw. Unknown types remain saved so an optional extension can restore them.")]
        [SerializeField, ChartKind] string kind = "line";
        [Tooltip("Heading displayed inside the panel above the plot.")]
        [SerializeField] string title = "Chart";
        [Tooltip("Optional smaller text below the title.")]
        [SerializeField] string subtitle = "";
        [Tooltip("Place the legend below the plot, beside the header, or to the left or right of the plot.")]
        [SerializeField] ChartLegendPlacement legendPlacement;
        [Tooltip("Header Above places the heading over the plot. Header Beside puts the heading and legend on the left, giving the plot full height. Falls back above when the content width is below 400 UI pixels.")]
        [SerializeField] ChartPanelLayout panelLayout;
        public ChartPanelLayout PanelLayout { get => panelLayout; set { panelLayout = value; Changed(); } }
        public string Subtitle { get => subtitle; set { subtitle = value; Changed(); } }
        public ChartLegendPlacement LegendPlacement { get => legendPlacement; set { legendPlacement = value; Changed(); } }
        [Tooltip("Controls colors, fonts, artwork, and spacing. None leaves the outer background transparent. Duplicate a theme to customize it. A parent theme group can assign this unless Ignore Group Theme is enabled.")]
        [SerializeField] ChartTheme theme;
        [Tooltip("Optional fixed horizontal axis range. Disabled uses the data range.")]
        [SerializeField] ChartAxisRange xRange;
        [Tooltip("Optional fixed vertical axis range. Disabled uses the data range.")]
        [SerializeField] ChartAxisRange yRange;
        [Tooltip("Draw bars horizontally instead of vertically. Applies only to bar charts.")]
        [SerializeField] bool horizontalBars;
        [Tooltip("Draw grid lines at the axis ticks.")]
        [SerializeField] bool showGrid = true;
        [Tooltip("Show series names or pie category names and their colors.")]
        [SerializeField] bool showLegend = true;
        [Tooltip("Allow pointer hover, tooltips, and selection.")]
        [SerializeField] bool interactive = true;
        [Tooltip("Show each slice's percentage inside the pie.")]
        [SerializeField] bool showPiePercentages = true;
        [Tooltip("Use supplied category labels such as Jan and Feb on a line chart's horizontal axis.")]
        [SerializeField] bool useCategoryLabels;
        [Tooltip("Vertical tick interval, such as 100. Zero chooses automatically. Crowded labels may be skipped.")]
        [SerializeField, Min(0)] float yTickStep;
        [Tooltip("Keep this chart's own theme when its parent theme group changes.")]
        [SerializeField] bool ignoreGroupTheme;
        [Tooltip("Render at one to two times the projected Canvas size. Higher values use more texture memory.")]
        [SerializeField, Range(1, 2)] float resolutionScale = 1;
        [Tooltip("Optional configuration asset for an installed chart extension.")]
        [SerializeField] ChartExtensionSettings extensionSettings;
        [SerializeField, HideInInspector] RawImage output;
        ChartData data;
        ChartPanelHost host;
        Material displayMaterial;
        bool dirty = true;
        readonly Vector3[] corners = new Vector3[4];
        readonly List<CanvasGroup> groups = new List<CanvasGroup>();
        Func<float, string> valueFormatter, xFormatter;
        Func<ChartHit, string> tooltipFormatter;
        /// <summary>Inspector configuration error; rendering retains the last valid configuration.</summary>
        public string ConfigurationError { get; private set; }
        public static event Action<P3DChartUGUI> EditorPreviewRequested;
        public static event Action<P3DChartUGUI> EditorCreationRequested;
        /// <summary>Owned validated data storage; its collections are exposed as read-only views.</summary>
        public ChartData Data { get { if (data == null) { data = new ChartData(); data.Kind = kind; } return data; } }
        /// <summary>Initialized shared control, or null while inactive or before host creation.</summary>
        public ChartElement RuntimeChart => host?.Chart;
        /// <summary>Stable installed renderer ID; line by default. Unknown IDs remain available for restoration.</summary>
        public string Kind { get => kind; set { Data.Kind = value; kind = value; Changed(); } }
        /// <summary>Chart title displayed above the plot.</summary>
        public string Title { get => title; set { title = value; Changed(); } }
        /// <summary>Read-only shared theme asset; assigning it updates the chart appearance.</summary>
        public ChartTheme Theme { get => theme; set { theme = value; Changed(); } }
        /// <summary>Optional finite manual horizontal range; default uses automatic limits.</summary>
        public ChartAxisRange XRange { get => xRange; set { value.Validate(); xRange = value; Changed(); } }
        /// <summary>Optional finite manual vertical range; default uses automatic limits.</summary>
        public ChartAxisRange YRange { get => yRange; set { value.Validate(); yRange = value; Changed(); } }
        /// <summary>Use horizontal category bars; ignored for other installed kinds.</summary>
        public bool HorizontalBars { get => horizontalBars; set { horizontalBars = value; Changed(); } }
        /// <summary>Whether numeric-axis grid lines are visible.</summary>
        public bool ShowGrid { get => showGrid; set { showGrid = value; Changed(); } }
        /// <summary>Whether series or pie-category legend entries are visible.</summary>
        public bool ShowLegend { get => showLegend; set { showLegend = value; Changed(); } }
        public bool ShowPiePercentages { get => showPiePercentages; set { showPiePercentages = value; Changed(); } }
        public bool UseCategoryLabels { get => useCategoryLabels; set { useCategoryLabels = value; Changed(); } }
        public float YTickStep { get => yTickStep; set { if (!ChartData.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value)); yTickStep = value; Changed(); } }
        public bool IgnoreGroupTheme { get => ignoreGroupTheme; set => ignoreGroupTheme = value; }
        /// <summary>Enable hover and selection; the Canvas output only accepts raycasts when enabled.</summary>
        public bool Interactive { get => interactive; set { interactive = value; Changed(); } }
        /// <summary>Render quality multiplier from one to two, applied to projected Canvas pixel dimensions.</summary>
        public float ResolutionScale { get => resolutionScale; set { if (!ChartData.IsFinite(value) || value < 1 || value > 2) throw new ArgumentOutOfRangeException(nameof(value)); resolutionScale = value; Changed(); } }
        /// <summary>Optional read-only settings asset owned by an installed extension.</summary>
        public ChartExtensionSettings ExtensionSettings { get => extensionSettings; set { extensionSettings = value; Changed(); } }
        public Func<float, string> ValueFormatter { get => valueFormatter; set { valueFormatter = value; Changed(); } }
        public Func<float, string> XFormatter { get => xFormatter; set { xFormatter = value; Changed(); } }
        public Func<ChartHit, string> TooltipFormatter { get => tooltipFormatter; set { tooltipFormatter = value; Changed(); } }
        /// <summary>Raised with the selected original sample identity, or null when cleared.</summary>
        public event Action<ChartHit?> SelectionChanged;
        /// <summary>Raised with the hovered original sample identity, or null when cleared.</summary>
        public event Action<ChartHit?> HoverChanged;
        /// <summary>Replace all series with a copied default series. Invalid input preserves previous data.</summary>
        public void SetData(IReadOnlyList<float> values, IReadOnlyList<string> labels = null) => Data.SetData(values, labels);
        /// <summary>Create or replace a copied series by stable ID, preserving unrelated series.</summary>
        public void SetSeries(string id, IReadOnlyList<float> values, IReadOnlyList<string> labels = null) => Data.SetSeries(id, values, labels);
        /// <summary>Create or replace a copied series by stable ID, preserving unrelated series.</summary>
        public void SetSeries(string id, IReadOnlyList<ChartPoint> values, IReadOnlyList<string> labels = null) => Data.SetSeries(id, values, labels);
        /// <summary>Append a validated sample to an existing series. Values-only X advances by one.</summary>
        public void AppendPoint(string id, float value, string label = null) => Data.AppendPoint(id, value, label);
        /// <summary>Append a validated sample to an existing series. Values-only X advances by one.</summary>
        public void AppendPoint(string id, ChartPoint point, string label = null) => Data.AppendPoint(id, point, label);
        /// <summary>Replace an indexed sample transactionally; invalid input preserves previous data.</summary>
        public void UpdatePoint(string id, int index, ChartPoint point, string label = null) => Data.UpdatePoint(id, index, point, label);
        /// <summary>Remove an indexed sample and its category label.</summary>
        public void RemovePoint(string id, int index) => Data.RemovePoint(id, index);
        /// <summary>Remove a series and its color override; return false when no series matches.</summary>
        public bool RemoveSeries(string id) => Data.RemoveSeries(id);
        /// <summary>Remove all series and clear stale interaction state.</summary>
        public void ClearData() => Data.ClearData();
        /// <summary>Set an explicit color for an existing stable series ID.</summary>
        public void SetSeriesColor(string id, Color color) => Data.SetSeriesColor(id, color);
        /// <summary>Remove a series color override and return to palette resolution.</summary>
        public void ClearSeriesColor(string id) => Data.ClearSeriesColor(id);
        /// <summary>Return both numeric axes to automatic limits.</summary>
        public void ClearAxisRanges() { xRange = yRange = default; Changed(); }
        /// <summary>Clear selection and notify listeners when a selection existed.</summary>
        public void ClearSelection() => RuntimeChart?.ClearSelection();
        void Reset() { if (!Application.IsPlaying(gameObject)) EditorCreationRequested?.Invoke(this); }
        void OnEnable() { dirty = true; InheritGroupTheme(); if (!Application.IsPlaying(gameObject)) EditorPreviewRequested?.Invoke(this); }
        void OnTransformParentChanged() { InheritGroupTheme(); }
        void InheritGroupTheme() { var group = GetComponentInParent<P3DChartThemeGroup>(true); if (group != null) group.ApplyToChart(this); }
        void OnValidate() { dirty = true; }
        void OnRectTransformDimensionsChange() { dirty = true; }
        void Changed() { Data.CheckThread(); dirty = true; if (host != null) ApplySettings(); if (!Application.IsPlaying(gameObject)) EditorPreviewRequested?.Invoke(this); }
        void Update()
        {
            if (!Application.IsPlaying(gameObject)) { if (dirty) { dirty = false; EditorPreviewRequested?.Invoke(this); } return; }
            RefreshVisuals();
        }
        public void RefreshVisuals()
        {
            if (!isActiveAndEnabled) { ReleaseHost(); return; }
            if (dirty || output == null) { SyncVisuals(); dirty = false; }
            var canvas = GetComponentInParent<Canvas>();
            bool visible = canvas != null && canvas.isActiveAndEnabled && IsVisible();
            Rect logical = output.rectTransform.rect;
            if (!visible || logical.width < 1 || logical.height < 1) { ReleaseHost(); return; }
            if (host == null)
            {
                host = new ChartPanelHost(transform, Data);
                host.Chart.SelectionChanged += h => SelectionChanged?.Invoke(h);
                host.Chart.HoverChanged += h => HoverChanged?.Invoke(h);
                ApplySettings();
                var shader = Resources.Load<Shader>("P3DCharts/ChartOutput");
                if (shader != null) { displayMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave }; output.material = displayMaterial; }
            }
            output.rectTransform.GetWorldCorners(corners);
            Camera camera = canvas.rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.rootCanvas.worldCamera;
            Vector2 a = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            Vector2 b = RectTransformUtility.WorldToScreenPoint(camera, corners[1]);
            Vector2 c = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            int w = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(b, c) * resolutionScale), 1, SystemInfo.maxTextureSize);
            int h = Mathf.Clamp(Mathf.CeilToInt(Vector2.Distance(a, b) * resolutionScale), 1, SystemInfo.maxTextureSize);
            host.Resize(w, h, logical.width, logical.height);
            output.texture = host.Texture; output.enabled = true; output.raycastTarget = interactive;
            if (!AcceptsInput()) host.Chart.ClearHover();
        }
        internal bool AcceptsInput()
        {
            if (!interactive || !isActiveAndEnabled) return false;
            for (Transform t = transform; t != null; t = t.parent)
            {
                t.GetComponents(groups); bool stop = false;
                foreach (var group in groups) { if (!group.interactable) return false; if (group.ignoreParentGroups) stop = true; }
                if (stop) break;
            }
            return true;
        }
        bool IsVisible()
        {
            for (Transform t = transform; t != null; t = t.parent)
            {
                t.GetComponents(groups); bool stop = false;
                foreach (var group in groups) { if (group.alpha <= 0) return false; if (group.ignoreParentGroups) stop = true; }
                if (stop) break;
            }
            return true;
        }
        void ApplySettings()
        {
            var chart = host?.Chart; if (chart == null) return;
            try { ChartData.ValidateKind(kind, Data.Series); xRange.Validate(); yRange.Validate(); }
            catch (ArgumentException e) { ConfigurationError = e.Message; return; }
            ConfigurationError = null;
            chart.Kind = kind; chart.Title = title; chart.Theme = theme;
            chart.Subtitle = subtitle; chart.LegendPlacement = legendPlacement;
            chart.PanelLayout = panelLayout;
            chart.XRange = xRange; chart.YRange = yRange;
            chart.HorizontalBars = horizontalBars; chart.ShowGrid = showGrid; chart.ShowLegend = showLegend; chart.Interactive = interactive;
            chart.ShowPiePercentages = showPiePercentages;
            chart.UseCategoryLabels = useCategoryLabels;
            chart.YTickStep = yTickStep;
            chart.ExtensionSettings = extensionSettings;
            chart.ValueFormatter = valueFormatter; chart.XFormatter = xFormatter; chart.TooltipFormatter = tooltipFormatter;
            chart.SuppressOuterBackground(false);
            chart.OwnsBackground = true;
            if (theme == null) chart.ApplyPortableBackground(new ChartBackgroundStyle { Color = Color.clear });
        }
        /// <summary>Safe main-thread editor preview hook. References, not child names, identify owned objects.</summary>
        public void SyncVisuals(Action<GameObject> registerCreated = null)
        {
            if (output == null)
            {
                output = Create<RawImage>("P3D Chart Output", registerCreated);
                output.gameObject.AddComponent<P3DChartInput>().Bind(this);
            }
            else output.GetComponent<P3DChartInput>()?.Bind(this);
            Stretch(output.rectTransform, Vector4.zero); output.raycastTarget = interactive;
            ApplySettings();
        }
        T Create<T>(string childName, Action<GameObject> registerCreated) where T : Graphic
        {
            var go = new GameObject(childName, typeof(RectTransform)); go.transform.SetParent(transform, false);
            var graphic = go.AddComponent<T>(); graphic.raycastTarget = false;
            registerCreated?.Invoke(go); return graphic;
        }
        static void Stretch(RectTransform rect, Vector4 padding)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding.x, padding.w); rect.offsetMax = new Vector2(-padding.z, -padding.y);
        }
        public void ReleasePreview() => ReleaseHost();
        void ReleaseHost()
        {
            if (output != null) { output.enabled = false; output.texture = null; output.material = null; }
            host?.Dispose(); host = null; DestroyOwned(displayMaterial); displayMaterial = null;
        }
        void OnDisable() => ReleaseHost();
        void OnDestroy()
        {
            ReleaseHost();
            if (output != null) DestroyOwned(output.gameObject);
        }
        static void DestroyOwned(UnityEngine.Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj); else DestroyImmediate(obj);
        }
    }
}
