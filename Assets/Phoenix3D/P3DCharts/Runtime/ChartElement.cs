using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Phoenix3D.Charts
{
    public enum ChartLegendPlacement { Bottom, Header, Left, Right }
    public enum ChartPanelLayout { HeaderAbove, HeaderBeside }
    /// <summary>Native chart control. All data operations copy caller storage and update automatically.</summary>
    [UxmlElement]
    public partial class ChartElement : VisualElement
    {
        readonly Label heading = new Label();
        readonly Label subtitleLabel = new Label();
        readonly VisualElement header = new VisualElement();
        readonly VisualElement titles = new VisualElement();
        readonly VisualElement content = new VisualElement();
        string subtitle = "";
        ChartLegendPlacement legendPlacement;
        ChartPanelLayout panelLayout;
        bool headerBeside;
        [UxmlAttribute] public ChartPanelLayout PanelLayout { get => panelLayout; set { panelLayout = value; LayoutPanel(); Rebuild(); } }
        [UxmlAttribute] public string Subtitle { get => subtitle; set { subtitle = value ?? ""; Rebuild(); } }
        [UxmlAttribute] public ChartLegendPlacement LegendPlacement { get => legendPlacement; set { legendPlacement = value; LayoutPanel(); Rebuild(); } }
        readonly VisualElement body = new VisualElement();
        readonly VisualElement plot = new VisualElement();
        readonly VisualElement axes = new VisualElement();
        readonly VisualElement legend = new VisualElement();
        readonly Label message = new Label();
        readonly Label tooltipLabel = new Label();
        readonly List<Label> tickLabels = new List<Label>();
        readonly List<Label> legendLabels = new List<Label>();
        readonly List<Label> extensionLabels = new List<Label>();
        readonly List<Label> percentageLabels = new List<Label>();
        bool showPiePercentages = true;
        bool useCategoryLabels;
        float yTickStep;
        readonly ChartRenderContext context = new ChartRenderContext();
        readonly List<IChartOverlay> overlays = new List<IChartOverlay>();
        ChartData data;
        ChartTheme theme;
        ChartPalette palette;
        ChartAxisRange xRange, yRange;
        ChartAppearanceOverrides appearance = new ChartAppearanceOverrides();
        ChartExtensionSettings extension;
        IChartRenderer renderer;
        string rendererKind;
        bool horizontal, grid = true, showLegend = true, interactive = true, ownsBackground, suppressBackground, preview, portableApplied;
        string title = "", emptyText = "No data";
        Color textColor, gridColor, plotColor;
        bool customText, customGrid, customPlot, customWidth, customRadius, customMarkers;
        Color ussText, ussGrid, ussPlot;
        float ussWidth, ussRadius;
        int ussMarkers;
        Func<float, string> valueFormatter;
        Func<float, string> xFormatter;
        Func<ChartHit, string> tooltipFormatter;
        ChartHit? selected, hovered;
        static readonly CustomStyleProperty<Color> TextToken = new CustomStyleProperty<Color>("--p3d-text-color");
        static readonly CustomStyleProperty<Color> GridToken = new CustomStyleProperty<Color>("--p3d-grid-color");
        static readonly CustomStyleProperty<Color> PlotToken = new CustomStyleProperty<Color>("--p3d-plot-color");
        static readonly CustomStyleProperty<float> WidthToken = new CustomStyleProperty<float>("--p3d-line-width");
        static readonly CustomStyleProperty<float> RadiusToken = new CustomStyleProperty<float>("--p3d-marker-radius");
        static readonly CustomStyleProperty<int> MarkersToken = new CustomStyleProperty<int>("--p3d-show-markers");

        /// <summary>Owned validated data storage; its collections are exposed as read-only views.</summary>
        public ChartData Data => data;
        /// <summary>Stable installed renderer ID; line by default. Unknown IDs remain available for restoration.</summary>
        [UxmlAttribute, ChartKind] public string Kind { get => data.Kind; set => data.Kind = value; }
        [UxmlAttribute] public string Title { get => title; set { title = value ?? ""; Rebuild(); } }
        [UxmlAttribute] public ChartTheme Theme
        {
            get => theme;
            set
            {
                if (theme != null && theme.NativeStyleSheet != null) styleSheets.Remove(theme.NativeStyleSheet);
                theme = value;
                if (theme != null && theme.NativeStyleSheet != null) styleSheets.Add(theme.NativeStyleSheet);
                ApplyBackground(); Rebuild();
            }
        }
        /// <summary>Optional palette that takes precedence over the theme palette.</summary>
        [UxmlAttribute] public ChartPalette PaletteOverride { get => palette; set { palette = value; Rebuild(); } }
        [UxmlAttribute] public bool HorizontalBars { get => horizontal; set { horizontal = value; Rebuild(); } }
        [UxmlAttribute] public bool ShowGrid { get => grid; set { grid = value; Rebuild(); } }
        [UxmlAttribute] public bool ShowLegend { get => showLegend; set { showLegend = value; Rebuild(); } }
        [UxmlAttribute] public bool ShowPiePercentages { get => showPiePercentages; set { showPiePercentages = value; Rebuild(); } }
        [UxmlAttribute] public bool UseCategoryLabels { get => useCategoryLabels; set { useCategoryLabels = value; Rebuild(); } }
        [UxmlAttribute] public float YTickStep { get => yTickStep; set { if (!ChartData.IsFinite(value) || value < 0) throw new ArgumentOutOfRangeException(nameof(value)); yTickStep = value; Rebuild(); } }
        [UxmlAttribute] public bool Interactive { get => interactive; set { interactive = value; if (!value) ClearHover(); } }
        [UxmlAttribute] public string EmptyText { get => emptyText; set { emptyText = value ?? ""; Rebuild(); } }
        /// <summary>Opt in to portable theme background/padding; false gives USS full ownership.</summary>
        [UxmlAttribute] public bool OwnsBackground { get => ownsBackground; set { ownsBackground = value; ApplyBackground(); } }
        /// <summary>Explicit Editor-only sample preview. Runtime never substitutes sample data.</summary>
        [UxmlAttribute] public bool PreviewSample { get => preview; set { preview = value; Rebuild(); } }
        public ChartAxisRange XRange { get => xRange; set { value.Validate(); xRange = value; Rebuild(); } }
        /// <summary>Optional finite manual vertical range; default uses automatic limits.</summary>
        public ChartAxisRange YRange { get => yRange; set { value.Validate(); yRange = value; Rebuild(); } }
        /// <summary>Per-chart overrides with explicit enabled flags. Reassign after editing fields.</summary>
        public ChartAppearanceOverrides Appearance { get => appearance; set { appearance = value ?? new ChartAppearanceOverrides(); Rebuild(); } }
        /// <summary>Optional read-only settings asset owned by an installed extension.</summary>
        public ChartExtensionSettings ExtensionSettings { get => extension; set { extension = value; Rebuild(); } }
        public Func<float, string> ValueFormatter { get => valueFormatter; set { valueFormatter = value; Rebuild(); } }
        public Func<float, string> XFormatter { get => xFormatter; set { xFormatter = value; Rebuild(); } }
        public Func<ChartHit, string> TooltipFormatter { get => tooltipFormatter; set => tooltipFormatter = value; }
        /// <summary>Current selected sample, or null when none is selected.</summary>
        public ChartHit? Selection => selected;
        /// <summary>Current hovered sample, or null when none is hovered.</summary>
        public ChartHit? Hover => hovered;
        /// <summary>Raised with the selected original sample identity, or null when cleared.</summary>
        public event Action<ChartHit?> SelectionChanged;
        /// <summary>Raised with the hovered original sample identity, or null when cleared.</summary>
        public event Action<ChartHit?> HoverChanged;

        public ChartElement() : this(new ChartData()) { }
        public ChartElement(ChartData storage)
        {
            data = storage ?? throw new ArgumentNullException(nameof(storage));
            AddToClassList("p3d-chart");
            var sheet = Resources.Load<StyleSheet>("P3DCharts/Chart");
            if (sheet != null) styleSheets.Add(sheet);
            heading.AddToClassList("p3d-chart__title"); body.AddToClassList("p3d-chart__body");
            plot.AddToClassList("p3d-chart__plot"); axes.AddToClassList("p3d-chart__axes");
            legend.AddToClassList("p3d-chart__legend"); message.AddToClassList("p3d-chart__message");
            tooltipLabel.AddToClassList("p3d-chart__tooltip");
            heading.pickingMode = axes.pickingMode = legend.pickingMode = message.pickingMode = tooltipLabel.pickingMode = PickingMode.Ignore;
            header.AddToClassList("p3d-chart__header"); titles.AddToClassList("p3d-chart__titles");
            subtitleLabel.AddToClassList("p3d-chart__subtitle"); content.AddToClassList("p3d-chart__content");
            Add(header); header.Add(titles); titles.Add(heading); titles.Add(subtitleLabel);
            Add(content); content.Add(body); body.Add(plot); body.Add(axes); body.Add(message); Add(legend); Add(tooltipLabel);
            LayoutPanel();
            plot.generateVisualContent += Draw;
            body.RegisterCallback<GeometryChangedEvent>(_ => Rebuild());
            RegisterCallback<GeometryChangedEvent>(_ => { LayoutPanel(); Rebuild(); });
            RegisterCallback<AttachToPanelEvent>(_ => { data.Changed -= DataChanged; data.Changed += DataChanged; Rebuild(); });
            RegisterCallback<DetachFromPanelEvent>(_ => { data.Changed -= DataChanged; ClearHover(); });
            RegisterCallback<CustomStyleResolvedEvent>(e =>
            {
                customText = e.customStyle.TryGetValue(TextToken, out ussText);
                customGrid = e.customStyle.TryGetValue(GridToken, out ussGrid);
                customPlot = e.customStyle.TryGetValue(PlotToken, out ussPlot);
                customWidth = e.customStyle.TryGetValue(WidthToken, out ussWidth);
                customRadius = e.customStyle.TryGetValue(RadiusToken, out ussRadius);
                customMarkers = e.customStyle.TryGetValue(MarkersToken, out ussMarkers);
                Rebuild();
            });
            RegisterCallback<PointerMoveEvent>(e => HandlePointer(e.localPosition, false));
            RegisterCallback<PointerLeaveEvent>(_ => ClearHover());
            RegisterCallback<PointerDownEvent>(e => { if (e.button == 0) HandlePointer(e.localPosition, true); });
            data.Changed += DataChanged;
            Rebuild();
        }
        void DataChanged() { ClearSelection(); ClearHover(); Rebuild(); }
        /// <summary>Replace all series with a copied default series. Invalid input preserves previous data.</summary>
        public void SetData(IReadOnlyList<float> values, IReadOnlyList<string> labels = null) => data.SetData(values, labels);
        /// <summary>Create or replace a copied series by stable ID, preserving unrelated series.</summary>
        public void SetSeries(string id, IReadOnlyList<float> values, IReadOnlyList<string> labels = null) => data.SetSeries(id, values, labels);
        /// <summary>Create or replace a copied series by stable ID, preserving unrelated series.</summary>
        public void SetSeries(string id, IReadOnlyList<ChartPoint> values, IReadOnlyList<string> labels = null) => data.SetSeries(id, values, labels);
        /// <summary>Append a validated sample to an existing series. Values-only X advances by one.</summary>
        public void AppendPoint(string id, float value, string label = null) => data.AppendPoint(id, value, label);
        /// <summary>Append a validated sample to an existing series. Values-only X advances by one.</summary>
        public void AppendPoint(string id, ChartPoint point, string label = null) => data.AppendPoint(id, point, label);
        /// <summary>Replace an indexed sample transactionally; invalid input preserves previous data.</summary>
        public void UpdatePoint(string id, int index, ChartPoint point, string label = null) => data.UpdatePoint(id, index, point, label);
        /// <summary>Remove an indexed sample and its category label.</summary>
        public void RemovePoint(string id, int index) => data.RemovePoint(id, index);
        /// <summary>Remove a series and its color override; return false when no series matches.</summary>
        public bool RemoveSeries(string id) => data.RemoveSeries(id);
        /// <summary>Remove all series and clear stale interaction state.</summary>
        public void ClearData() => data.ClearData();
        /// <summary>Set an explicit color for an existing stable series ID.</summary>
        public void SetSeriesColor(string id, Color color) => data.SetSeriesColor(id, color);
        /// <summary>Remove a series color override and return to palette resolution.</summary>
        public void ClearSeriesColor(string id) => data.ClearSeriesColor(id);
        /// <summary>Clear per-chart appearance, palette and series-color overrides.</summary>
        public void ResetAppearanceOverrides() { Appearance = new ChartAppearanceOverrides(); PaletteOverride = null; data.ClearSeriesColors(); }
        /// <summary>Return both numeric axes to automatic limits.</summary>
        public void ClearAxisRanges() { xRange = yRange = default; Rebuild(); }
        /// <summary>Attach one local geometry overlay without changing data or the installed renderer.</summary>
        public void AddOverlay(IChartOverlay overlay) { if (overlay != null && !overlays.Contains(overlay)) { overlays.Add(overlay); Rebuild(); } }
        /// <summary>Detach a previously attached local geometry overlay.</summary>
        public void RemoveOverlay(IChartOverlay overlay) { if (overlays.Remove(overlay)) Rebuild(); }
        /// <summary>Clear selection and notify listeners when a selection existed.</summary>
        public void ClearSelection() { if (selected.HasValue) { selected = null; SelectionChanged?.Invoke(null); plot.MarkDirtyRepaint(); } }
        /// <summary>Hide the tooltip and clear hover state.</summary>
        public void ClearHover()
        {
            tooltipLabel.style.display = DisplayStyle.None;
            if (hovered.HasValue) { hovered = null; HoverChanged?.Invoke(null); }
        }
        /// <summary>Single input route for offscreen hosts; position is chart-local, top-left origin.</summary>
        public void HandlePointer(Vector2 position, bool select)
        {
            if (!interactive || !enabledInHierarchy) { ClearHover(); return; }
            Vector2 point = this.ChangeCoordinatesTo(plot, position);
            ChartHit? hit = null;
            if (context.Plot.Contains(point))
                for (int i = context.Geometry.Count - 1; i >= 0; i--)
                    if (context.Geometry[i].Hit.HasValue && context.Geometry[i].Contains(point)) { hit = context.Geometry[i].Hit; break; }
            if (!Nullable.Equals(hovered, hit)) { hovered = hit; HoverChanged?.Invoke(hit); }
            tooltipLabel.style.display = hit.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (hit.HasValue)
            {
                var h = hit.Value;
                tooltipLabel.text = tooltipFormatter?.Invoke(h) ?? h.SeriesId + " · " + (h.Category ?? FormatX(h.X)) + ": " + FormatValue(h.Value);
                tooltipLabel.style.left = Mathf.Clamp(position.x + 12, 0, Mathf.Max(0, contentRect.width - 210));
                tooltipLabel.style.top = Mathf.Clamp(position.y + 12, 0, Mathf.Max(0, contentRect.height - 45));
            }
            if (select) { selected = hit; SelectionChanged?.Invoke(hit); plot.MarkDirtyRepaint(); }
        }
        /// <summary>Offscreen hosts own outer backgrounds; only suppress that layer, never plot styling.</summary>
        public void SuppressOuterBackground(bool suppress)
        {
            suppressBackground = suppress;
            if (suppress) { style.backgroundColor = Color.clear; style.backgroundImage = StyleKeyword.None; style.paddingLeft = style.paddingRight = style.paddingTop = style.paddingBottom = 0; }
            else ApplyBackground();
        }
        public void ApplyPortableBackground(ChartBackgroundStyle background)
        {
            ownsBackground = true;
            if (!suppressBackground) { ApplyPortable(this, background); portableApplied = true; }
        }
        void ApplyBackground()
        {
            if (suppressBackground) return;
            if (ownsBackground) { ApplyPortable(this, theme != null ? theme.Background : new ChartBackgroundStyle()); portableApplied = true; }
            else if (portableApplied)
            {
                portableApplied = false;
                style.backgroundColor = StyleKeyword.Null; style.backgroundImage = StyleKeyword.Null;
                style.unityBackgroundImageTintColor = StyleKeyword.Null;
                style.backgroundSize = StyleKeyword.Null;
                style.unitySliceLeft = style.unitySliceTop = style.unitySliceRight = style.unitySliceBottom = StyleKeyword.Null;
                style.unitySliceScale = StyleKeyword.Null;
                style.paddingLeft = style.paddingTop = style.paddingRight = style.paddingBottom = StyleKeyword.Null;
            }
        }
        static void ApplyPortable(VisualElement element, ChartBackgroundStyle b)
        {
            element.style.backgroundColor = b.Color;
            element.style.backgroundImage = b.Sprite != null ? new StyleBackground(b.Sprite) : b.Texture != null ? new StyleBackground(b.Texture) : new StyleBackground(StyleKeyword.None);
            element.style.unityBackgroundImageTintColor = b.Tint;
            element.style.backgroundSize = b.Sizing == ChartImageSizing.Fit ? new BackgroundSize(BackgroundSizeType.Contain) : b.Sizing == ChartImageSizing.Cover ? new BackgroundSize(BackgroundSizeType.Cover) : new BackgroundSize(new Length(100, LengthUnit.Percent), new Length(100, LengthUnit.Percent));
            Vector4 slice = b.Sliced ? (b.Sprite != null ? new Vector4(b.Sprite.border.x, b.Sprite.border.w, b.Sprite.border.z, b.Sprite.border.y) : b.Slice) : Vector4.zero;
            element.style.unitySliceLeft = (int)slice.x; element.style.unitySliceTop = (int)slice.y;
            element.style.unitySliceRight = (int)slice.z; element.style.unitySliceBottom = (int)slice.w;
            element.style.unitySliceScale = Mathf.Max(.01f, b.SliceScale);
            element.style.paddingLeft = b.Padding.x; element.style.paddingTop = b.Padding.y;
            element.style.paddingRight = b.Padding.z; element.style.paddingBottom = b.Padding.w;
        }
        string FormatValue(float value) => valueFormatter?.Invoke(value) ?? value.ToString("G5", CultureInfo.CurrentCulture);
        string FormatX(float value) => xFormatter?.Invoke(value) ?? value.ToString("G5", CultureInfo.CurrentCulture);
        void ResolveAppearance()
        {
            if (theme != null && theme.Font != null) style.unityFontDefinition = FontDefinition.FromSDFFont(theme.Font);
            else style.unityFontDefinition = StyleKeyword.Null;
            style.fontSize = theme != null ? Mathf.Max(8, theme.FontSize) : 12;
            textColor = appearance.TextEnabled ? appearance.TextColor : customText ? ussText : theme != null ? theme.TextColor : new Color(.16f, .2f, .28f);
            gridColor = appearance.GridEnabled ? appearance.GridColor : customGrid ? ussGrid : theme != null ? theme.GridColor : new Color(.3f, .4f, .5f, .18f);
            plotColor = appearance.PlotEnabled ? appearance.PlotColor : customPlot ? ussPlot : theme != null ? theme.PlotColor : Color.clear;
            context.LineWidth = Mathf.Max(0, appearance.LineWidthEnabled ? appearance.LineWidth : customWidth ? ussWidth : theme != null ? theme.LineWidth : 2);
            context.MarkerRadius = Mathf.Max(0, appearance.MarkerRadiusEnabled ? appearance.MarkerRadius : customRadius ? ussRadius : theme != null ? theme.MarkerRadius : 3);
            context.ShowMarkers = appearance.MarkersEnabled ? appearance.ShowMarkers : customMarkers ? ussMarkers != 0 : theme == null || theme.ShowMarkers;
            context.Palette = palette != null ? palette : theme != null ? theme.Palette : null;
            heading.style.fontSize = theme != null ? theme.TitleFontSize : 16;
            var headerPadding = theme != null ? theme.HeaderPadding : Vector4.zero;
            titles.style.paddingLeft = headerPadding.x; titles.style.paddingTop = headerPadding.y;
            titles.style.paddingRight = headerPadding.z; titles.style.paddingBottom = headerPadding.w;
            heading.style.unityFontStyleAndWeight = theme != null ? theme.TitleFontStyle : FontStyle.Bold;
            subtitleLabel.style.fontSize = theme != null ? theme.SubtitleFontSize : 11;
            subtitleLabel.style.color = textColor;
            subtitleLabel.style.unityFontDefinition = theme != null && theme.SubtitleFont != null ? new StyleFontDefinition(FontDefinition.FromSDFFont(theme.SubtitleFont)) : new StyleFontDefinition(StyleKeyword.Null);
        }
        void LayoutPanel()
        {
            headerBeside = panelLayout == ChartPanelLayout.HeaderBeside && contentRect.width >= 400;
            EnableInClassList("p3d-chart--beside", headerBeside);
            var parent = headerBeside || legendPlacement == ChartLegendPlacement.Header ? header : legendPlacement == ChartLegendPlacement.Left || legendPlacement == ChartLegendPlacement.Right ? content : this;
            if (legend.parent != parent) { legend.RemoveFromHierarchy(); parent.Add(legend); }
            if (!headerBeside && legendPlacement == ChartLegendPlacement.Left) legend.SendToBack();
            if (headerBeside) legend.BringToFront();
            if (legendPlacement == ChartLegendPlacement.Bottom) tooltipLabel.BringToFront();
            legend.EnableInClassList("p3d-chart__legend--side", headerBeside || legendPlacement == ChartLegendPlacement.Left || legendPlacement == ChartLegendPlacement.Right);
        }
        public void Refresh() => Rebuild();
        void Rebuild()
        {
            if (data == null) return;
            data.CheckThread();
            ResolveAppearance();
            heading.text = title; heading.style.display = title.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            subtitleLabel.text = subtitle; subtitleLabel.style.display = subtitle.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            header.style.display = title.Length > 0 || subtitle.Length > 0 || (showLegend && (headerBeside || legendPlacement == ChartLegendPlacement.Header)) ? DisplayStyle.Flex : DisplayStyle.None;
            heading.style.color = textColor; message.style.color = textColor;
            context.Data = data; context.ExtensionSettings = extension;
            context.Geometry.Clear(); context.Labels.Clear(); context.TextColor = textColor;
            foreach (var label in extensionLabels) label.style.display = DisplayStyle.None;
            foreach (var label in tickLabels) label.style.display = DisplayStyle.None;
            foreach (var label in legendLabels) label.parent.style.display = DisplayStyle.None;
            foreach (var label in percentageLabels) label.style.display = DisplayStyle.None;
            legend.style.display = showLegend ? DisplayStyle.Flex : DisplayStyle.None;
            if (!ChartRegistry.TryGet(Kind, out var descriptor))
            {
                message.text = "Chart kind unavailable: " + Kind; message.style.display = DisplayStyle.Flex; plot.MarkDirtyRepaint(); return;
            }
            if (rendererKind != Kind) { rendererKind = Kind; renderer = descriptor.Factory(); }
            bool isPreview = preview && !Application.isPlaying && panel != null && panel.contextType == ContextType.Editor && data.Series.Count == 0;
            if (isPreview)
            {
                var samples = new ChartData(); samples.Kind = Kind; samples.SetData(new float[] { 3, 6, 4, 8, 5 }, new[] { "A", "B", "C", "D", "E" }); context.Data = samples;
                heading.text = "SAMPLE DATA · " + title; heading.style.display = DisplayStyle.Flex;
            }
            bool any = false;
            foreach (var s in context.Data.Series) foreach (var p in s.Points) if (!descriptor.PercentageLabels || p.Y > 0) any = true;
            message.text = emptyText; message.style.display = any ? DisplayStyle.None : DisplayStyle.Flex;
            float width = body.contentRect.width, height = body.contentRect.height;
            if (!ChartData.IsFinite(width) || !ChartData.IsFinite(height) || width < 5 || height < 5) return;
            float left = descriptor.HasAxes ? Mathf.Min(62, width * .24f) : 0;
            float bottom = descriptor.HasAxes ? 28 : 0;
            plot.style.left = left; plot.style.top = 6; plot.style.right = 12; plot.style.bottom = bottom;
            context.Plot = new Rect(0, 0, Mathf.Max(1, width - left - 12), Mathf.Max(1, height - bottom - 6));
            context.Horizontal = horizontal && descriptor.SupportsHorizontal;
            CalculateRanges(descriptor);
            if (descriptor.HasAxes && any) BuildAxes(descriptor, left, 6);
            renderer.Build(context);
            extension?.PrepareGeometry(context);
            BuildPiePercentages(descriptor);
            foreach (var overlay in overlays) overlay.Build(context);
            extension?.BuildOverlay(context);
            BuildExtensionLabels();
            BuildLegend(); plot.MarkDirtyRepaint();
        }
        void BuildExtensionLabels()
        {
            for (int i = 0; i < context.Labels.Count; i++)
            {
                if (i == extensionLabels.Count)
                {
                    var created = new Label { pickingMode = PickingMode.Ignore };
                    created.style.position = Position.Absolute; created.style.unityTextAlign = TextAnchor.MiddleCenter;
                    extensionLabels.Add(created); plot.Add(created);
                }
                var source = context.Labels[i]; var label = extensionLabels[i];
                label.text = source.Text; label.style.left = source.Position.x - source.Width / 2;
                label.style.top = source.Position.y - 12; label.style.width = source.Width;
                label.style.color = source.Color; label.style.display = DisplayStyle.Flex;
            }
        }
        void BuildPiePercentages(ChartDescriptor descriptor)
        {
            if (!descriptor.PercentageLabels || !showPiePercentages) return;
            double total = 0;
            foreach (var series in context.Data.Series) foreach (var point in series.Points) total += point.Y;
            if (total <= 0) return;
            int index = 0;
            foreach (var slice in context.Geometry)
            {
                if (!slice.Sector || !slice.Hit.HasValue) continue;
                if (index == percentageLabels.Count)
                {
                    var created = new Label { pickingMode = PickingMode.Ignore };
                    created.AddToClassList("p3d-chart__pie-percentage");
                    percentageLabels.Add(created); plot.Add(created);
                }
                var label = percentageLabels[index++];
                double percentage = slice.Hit.Value.Value / total * 100;
                label.text = percentage < .1 ? "<0.1%" : percentage.ToString("0.#", CultureInfo.CurrentCulture) + "%";
                float angle = (slice.StartAngle + slice.EndAngle) * .5f;
                Vector2 center = slice.HitCenter + Vector2.Scale(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), slice.HitScale) * (slice.InnerRadius + (slice.HitRadius - slice.InnerRadius) * .55f);
                label.style.left = center.x - 32; label.style.top = center.y - 10;
                Color linear = slice.Color.linear;
                label.style.color = .2126f * linear.r + .7152f * linear.g + .0722f * linear.b > .179f ? Color.black : Color.white;
                if (theme != null && theme.OverridePieLabelColor) label.style.color = theme.PieLabelColor;
                label.style.display = DisplayStyle.Flex;
            }
        }
        void CalculateRanges(ChartDescriptor descriptor)
        {
            double xmin = double.PositiveInfinity, xmax = double.NegativeInfinity, ymin = double.PositiveInfinity, ymax = double.NegativeInfinity;
            foreach (var s in context.Data.Series) foreach (var p in s.Points)
            { xmin = Math.Min(xmin, p.X); xmax = Math.Max(xmax, p.X); ymin = Math.Min(ymin, p.Y); ymax = Math.Max(ymax, p.Y); }
            ChartAxes.Expand(ref xmin, ref xmax, false); ChartAxes.Expand(ref ymin, ref ymax, Kind == "bar");
            context.XMin = xmin; context.XMax = xmax; context.YMin = ymin; context.YMax = ymax;
            descriptor.ConfigureRanges?.Invoke(context);
            xmin = context.XMin; xmax = context.XMax; ymin = context.YMin; ymax = context.YMax;
            if (context.Horizontal) { xmin = ymin; xmax = ymax; ymin = 0; ymax = 1; }
            context.XMin = xRange.Enabled ? xRange.Min : xmin; context.XMax = xRange.Enabled ? xRange.Max : xmax;
            context.YMin = yRange.Enabled ? yRange.Min : ymin; context.YMax = yRange.Enabled ? yRange.Max : ymax;
        }
        void BuildAxes(ChartDescriptor descriptor, float left, float top)
        {
            int index = 0;
            bool categoryLine = !descriptor.Categorical && useCategoryLabels;
            if ((!descriptor.Categorical && !categoryLine) || context.Horizontal) Ticks(true, left, top, ref index);
            if (!descriptor.Categorical || !context.Horizontal) Ticks(false, left, top, ref index);
            if (!descriptor.Categorical && !categoryLine) return;
            ChartSeries longest = null;
            foreach (var s in context.Data.Series) if (longest == null || s.Points.Count > longest.Points.Count) longest = s;
            if (longest == null) return;
            int count = longest.Points.Count;
            float size = context.Horizontal ? context.Plot.height : context.Plot.width;
            int stride = Math.Max(1, Mathf.CeilToInt(count / Mathf.Max(1, size / (context.Horizontal ? 28 : 68))));
            for (int i = 0; i < count; i += stride)
            {
                float location = categoryLine ? context.Map(longest.Points[i].X, 0).x : (i + .5f) * size / count;
                if (location < 0 || location > size) continue;
                var label = Tick(index++); label.text = longest.Labels[i] ?? FormatX(longest.Points[i].X);
                PositionTick(label, context.Horizontal ? 0 : left + location - 32, context.Horizontal ? top + location - 9 : top + context.Plot.height + 4, context.Horizontal ? left - 6 : 64);
                if (categoryLine && grid)
                {
                    var line = new ChartPrimitive { Color = gridColor, Width = 1 };
                    line.Vertices.Add(new Vector2(location, 0)); line.Vertices.Add(new Vector2(location, context.Plot.height));
                    context.Geometry.Add(line);
                }
            }
        }
        void Ticks(bool x, float left, float top, ref int index)
        {
            double min = x ? context.XMin : context.YMin, max = x ? context.XMax : context.YMax;
            double step = ChartAxes.Step(max - min, Math.Max(3, (int)((x ? context.Plot.width : context.Plot.height) / (x ? 80 : 45))));
            if (!x && yTickStep > 0) step = yTickStep;
            double start = Math.Ceiling(min / step) * step;
            float previousPosition = float.NegativeInfinity;
            for (int i = 0; i < 30; i++)
            {
                double value = start + i * step; if (value > max + step * 1e-6) break;
                float t = (float)((value - min) / (max - min));
                float tickPosition = t * (x ? context.Plot.width : context.Plot.height);
                if (tickPosition - previousPosition < (x ? 58 : 22)) continue;
                previousPosition = tickPosition;
                var label = Tick(index++); label.text = x && !context.Horizontal ? FormatX((float)value) : FormatValue((float)value);
                if (ChartRegistry.TryGet(Kind, out var tickDescriptor) && tickDescriptor.PercentageAxis && (context.Horizontal == x)) label.text += "%";
                PositionTick(label, x ? left + t * context.Plot.width - 32 : 0, x ? top + context.Plot.height + 4 : top + (1 - t) * context.Plot.height - 9, x ? 64 : left - 6);
                if (grid)
                {
                    var p = new ChartPrimitive { Color = gridColor, Width = 1 };
                    p.Vertices.Add(x ? new Vector2(t * context.Plot.width, 0) : new Vector2(0, (1 - t) * context.Plot.height));
                    p.Vertices.Add(x ? new Vector2(t * context.Plot.width, context.Plot.height) : new Vector2(context.Plot.width, (1 - t) * context.Plot.height));
                    context.Geometry.Add(p);
                }
            }
        }
        Label Tick(int index)
        {
            if (index == tickLabels.Count) { var l = new Label { pickingMode = PickingMode.Ignore }; l.AddToClassList("p3d-chart__tick"); tickLabels.Add(l); axes.Add(l); }
            var label = tickLabels[index]; label.style.display = DisplayStyle.Flex; label.style.color = textColor; return label;
        }
        static void PositionTick(Label l, float x, float y, float width) { l.style.left = x; l.style.top = y; l.style.width = width; }
        void BuildLegend()
        {
            if (!showLegend) return;
            int index = 0;
            foreach (var s in context.Data.Series)
            {
                bool itemLegend = ChartRegistry.TryGet(Kind, out var descriptor) && descriptor.ItemLegend;
                int count = itemLegend ? s.Points.Count : 1;
                for (int i = 0; i < count; i++)
                {
                    if (index == legendLabels.Count)
                    {
                        var row = new VisualElement { pickingMode = PickingMode.Ignore }; row.AddToClassList("p3d-chart__legend-item");
                        row.style.flexDirection = FlexDirection.Row; row.style.alignItems = Align.Center; row.style.flexShrink = 0;
                        var l = new Label { pickingMode = PickingMode.Ignore };
                        l.style.whiteSpace = WhiteSpace.NoWrap;
                        var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                        dot.style.width = dot.style.height = 12; dot.style.flexShrink = 0; dot.style.marginRight = 8;
                        dot.style.borderTopLeftRadius = dot.style.borderTopRightRadius = dot.style.borderBottomLeftRadius = dot.style.borderBottomRightRadius = 6;
                        row.Add(dot); row.Add(l); legendLabels.Add(l); legend.Add(row);
                    }
                    var label = legendLabels[index++]; label.parent.style.display = DisplayStyle.Flex;
                    label.text = itemLegend ? s.Labels[i] ?? FormatX(s.Points[i].X) : s.Id;
                    label.style.color = textColor;
                    label.parent[0].style.backgroundColor = itemLegend ? context.ItemColor(s.Id, i) : context.SeriesColor(s.Id);
                }
            }
        }
        void Draw(MeshGenerationContext mgc)
        {
            var p = mgc.painter2D;
            if (context.Plot.width < 1 || context.Plot.height < 1) return;
            p.fillColor = plotColor; p.BeginPath(); p.MoveTo(Vector2.zero); p.LineTo(new Vector2(context.Plot.width, 0));
            p.LineTo(context.Plot.size); p.LineTo(new Vector2(0, context.Plot.height)); p.ClosePath(); p.Fill();
            foreach (var primitive in context.Geometry)
            {
                if (primitive.Vertices.Count < 2) continue;
                p.fillColor = primitive.Color; p.strokeColor = primitive.Color; p.lineWidth = primitive.Width;
                p.BeginPath(); p.MoveTo(primitive.Vertices[0]);
                for (int i = 1; i < primitive.Vertices.Count; i++) p.LineTo(primitive.Vertices[i]);
                if (primitive.Filled) { p.ClosePath(); p.Fill(); }
                else if (primitive.Width > 0) p.Stroke();
                if (selected.HasValue && primitive.Hit.HasValue && selected.Value.SeriesId == primitive.Hit.Value.SeriesId && selected.Value.ItemIndex == primitive.Hit.Value.ItemIndex)
                { p.strokeColor = textColor; p.lineWidth = 2; p.Stroke(); }
            }
        }
    }
}
