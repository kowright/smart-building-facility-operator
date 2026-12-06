using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Phoenix3D.Charts
{
    /// <summary>Stable interaction identity, in original data order.</summary>
    public readonly struct ChartHit
    {
        public readonly string SeriesId;
        public readonly int ItemIndex;
        public readonly string Category;
        public readonly float X;
        public readonly float Value;
        public ChartHit(ChartSeries series, int index)
        {
            SeriesId = series.Id; ItemIndex = index; Category = series.Labels[index];
            X = series.Points[index].X; Value = series.Points[index].Y;
        }
    }
    /// <summary>Cached geometry and hit regions prepared before a draw callback.</summary>
    public sealed class ChartPrimitive
    {
        public readonly List<Vector2> Vertices = new List<Vector2>();
        public Color Color;
        public float Width;
        public bool Filled;
        public ChartHit? Hit;
        public Rect HitRect;
        public Vector2 HitCenter;
        public float HitRadius;
        public float InnerRadius;
        public float StartAngle;
        public float EndAngle;
        public bool Sector;
        /// <summary>Projected scale for circular hit regions and their labels.</summary>
        public Vector2 HitScale = Vector2.one;
        /// <summary>Use the drawn polygon as the hit region for filled faces.</summary>
        public bool PolygonHit;
        /// <summary>Check whether plot-local coordinates lie in this original sample hit region.</summary>
        public bool Contains(Vector2 point)
        {
            if (Sector)
            {
                Vector2 delta = point - HitCenter;
                delta = new Vector2(delta.x / Mathf.Max(.001f, HitScale.x), delta.y / Mathf.Max(.001f, HitScale.y));
                float angle = Mathf.Atan2(delta.y, delta.x);
                if (angle < -Mathf.PI / 2) angle += Mathf.PI * 2;
                return delta.sqrMagnitude >= InnerRadius * InnerRadius && delta.sqrMagnitude <= HitRadius * HitRadius && angle >= StartAngle && angle <= EndAngle;
            }
            if (PolygonHit)
            {
                bool inside = false;
                for (int i = 0, j = Vertices.Count - 1; i < Vertices.Count; j = i++)
                {
                    var a = Vertices[i]; var b = Vertices[j];
                    if ((a.y > point.y) != (b.y > point.y) && point.x < (b.x - a.x) * (point.y - a.y) / (b.y - a.y) + a.x)
                        inside = !inside;
                }
                return inside;
            }
            return HitRadius > 0 ? (point - HitCenter).sqrMagnitude <= HitRadius * HitRadius : HitRect.Contains(point);
        }
    }
    /// <summary>Resolved coordinates and appearance supplied to installed renderers and overlays.</summary>
    public sealed class ChartRenderLabel
    {
        public string Text;
        public Vector2 Position;
        public Color Color;
        public float Width = 160;
    }
    public sealed class ChartRenderContext
    {
        /// <summary>Owned validated data storage; its collections are exposed as read-only views.</summary>
        public ChartData Data;
        public Rect Plot;
        public Color TextColor;
        public readonly List<ChartRenderLabel> Labels = new List<ChartRenderLabel>();
        public double XMin, XMax, YMin, YMax;
        public bool Horizontal;
        public bool ShowMarkers;
        public float LineWidth, MarkerRadius;
        public ChartPalette Palette;
        /// <summary>Optional read-only settings asset owned by an installed extension.</summary>
        public ChartExtensionSettings ExtensionSettings;
        public readonly List<ChartPrimitive> Geometry = new List<ChartPrimitive>();
        /// <summary>Map numeric values to plot-local coordinates using resolved ranges.</summary>
        public Vector2 Map(float x, float y) => new Vector2(
            Plot.x + (float)((x - XMin) / (XMax - XMin)) * Plot.width,
            Plot.yMax - (float)((y - YMin) / (YMax - YMin)) * Plot.height);
        /// <summary>Resolve explicit series color before the stable-ID palette color.</summary>
        public Color SeriesColor(string id) => Data.TryGetSeriesColor(id, out var c) ? c : ChartPalette.Resolve(Palette, ChartPalette.StableIndex(id));
        /// <summary>Resolve explicit series color before the indexed pie-category color.</summary>
        public Color ItemColor(string id, int index) => Data.TryGetSeriesColor(id, out var c) ? c : ChartPalette.Resolve(Palette, index);
        /// <summary>Create a filled cached polygon with an optional original sample identity.</summary>
        public ChartPrimitive Polygon(Color color, ChartHit? hit = null)
        {
            var primitive = new ChartPrimitive { Color = color, Filled = true, Hit = hit };
            Geometry.Add(primitive); return primitive;
        }
        /// <summary>Append a filled cached rectangle and matching hit region.</summary>
        public void Rectangle(Rect rect, Color color, ChartHit? hit = null)
        {
            var p = Polygon(color, hit); p.HitRect = rect;
            p.Vertices.Add(new Vector2(rect.xMin, rect.yMin)); p.Vertices.Add(new Vector2(rect.xMax, rect.yMin));
            p.Vertices.Add(new Vector2(rect.xMax, rect.yMax)); p.Vertices.Add(new Vector2(rect.xMin, rect.yMax));
        }
    }
    /// <summary>Build cached geometry outside generateVisualContent. Do not mutate customer data.</summary>
    public interface IChartRenderer { void Build(ChartRenderContext context); }
    /// <summary>Additive geometry overlay hook; implementations live outside Core.</summary>
    public interface IChartOverlay { void Build(ChartRenderContext context); }
    public sealed class ChartDescriptor
    {
        /// <summary>Stable identity, independent of list or registry ordering.</summary>
        public string Id { get; }
        public string DisplayName { get; }
        public string DataRequirements { get; }
        public bool HasAxes { get; }
        public bool Categorical { get; }
        public Func<IChartRenderer> Factory { get; }
        public bool SupportsHorizontal { get; set; }
        public bool ItemLegend { get; set; }
        public bool PercentageLabels { get; set; }
        public bool PercentageAxis { get; set; }
        public Action<ChartRenderContext> ConfigureRanges { get; set; }
        /// <summary>Validate the finite enabled range before applying it.</summary>
        public Action<IReadOnlyList<ChartSeries>> Validate { get; }
        public ChartDescriptor(string id, string name, string requirements, bool axes, bool categorical,
            Func<IChartRenderer> factory, Action<IReadOnlyList<ChartSeries>> validate)
        {
            Id = id; DisplayName = name; DataRequirements = requirements; HasAxes = axes; Categorical = categorical;
            Factory = factory ?? throw new ArgumentNullException(nameof(factory));
            Validate = validate ?? throw new ArgumentNullException(nameof(validate));
        }
    }
    /// <summary>Explicit, deterministic registration. Defaults never clear extension registrations.</summary>
    public static class ChartRegistry
    {
        static readonly SortedDictionary<string, ChartDescriptor> kinds = new SortedDictionary<string, ChartDescriptor>(StringComparer.Ordinal);
        static ChartRegistry() { RegisterDefaults(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void RegisterDefaults()
        {
            Register(new ChartDescriptor("line", "Line", "Finite XY with non-descending X (duplicates allowed)", true, false, () => new LineRenderer(), ValidateLine));
            Register(new ChartDescriptor("bar", "Bar", "Finite category values; grouped series may differ in length", true, true, () => new BarRenderer(), _ => { }) { SupportsHorizontal = true });
            Register(new ChartDescriptor("pie", "Pie", "One nonnegative categorical series", false, true, () => new PieRenderer(), ValidatePie) { ItemLegend = true, PercentageLabels = true });
        }
        /// <summary>Register a descriptor once by stable ID; existing registrations are preserved.</summary>
        public static void Register(ChartDescriptor descriptor)
        {
            if (descriptor == null || string.IsNullOrWhiteSpace(descriptor.Id)) throw new ArgumentException("A stable kind ID is required.");
            if (!kinds.ContainsKey(descriptor.Id)) kinds.Add(descriptor.Id, descriptor);
        }
        /// <summary>Installed descriptors in stable ordinal ID order.</summary>
        public static IEnumerable<ChartDescriptor> Kinds => kinds.Values;
        /// <summary>Look up an installed renderer descriptor by stable ID.</summary>
        public static bool TryGet(string id, out ChartDescriptor descriptor) => kinds.TryGetValue(id ?? "", out descriptor);
        static void ValidateLine(IReadOnlyList<ChartSeries> series)
        {
            foreach (var s in series)
                for (int i = 1; i < s.Points.Count; i++)
                    if (s.Points[i].X < s.Points[i - 1].X) throw new ArgumentException("Line X coordinates must be non-descending.");
        }
        static void ValidatePie(IReadOnlyList<ChartSeries> series)
        {
            if (series.Count > 1) throw new ArgumentException("Pie needs a single dataset. ClearData or SetData before changing kind.");
            foreach (var s in series) foreach (var p in s.Points)
                if (p.Y < 0) throw new ArgumentException("Pie values must be nonnegative.");
        }
    }
    internal sealed class LineRenderer : IChartRenderer
    {
        /// <summary>Prepare cached geometry and hit regions outside the rendering callback.</summary>
        public void Build(ChartRenderContext c)
        {
            foreach (var s in c.Data.Series)
            {
                var line = new ChartPrimitive { Color = c.SeriesColor(s.Id), Width = c.LineWidth };
                c.Geometry.Add(line);
                for (int i = 0; i < s.Points.Count; i++)
                {
                    var point = c.Map(s.Points[i].X, s.Points[i].Y); line.Vertices.Add(point);
                    var marker = new ChartPrimitive { Color = line.Color, Filled = true, Hit = new ChartHit(s, i), HitCenter = point, HitRadius = Mathf.Max(7, c.MarkerRadius) };
                    c.Geometry.Add(marker);
                    if (c.ShowMarkers)
                        for (int j = 0; j < 16; j++) marker.Vertices.Add(point + new Vector2(Mathf.Cos(j * Mathf.PI / 8), Mathf.Sin(j * Mathf.PI / 8)) * c.MarkerRadius);
                }
            }
        }
    }
    internal sealed class BarRenderer : IChartRenderer
    {
        /// <summary>Prepare cached geometry and hit regions outside the rendering callback.</summary>
        public void Build(ChartRenderContext c)
        {
            int count = 0;
            foreach (var s in c.Data.Series) count = Math.Max(count, s.Points.Count);
            if (count == 0) return;
            float group = (c.Horizontal ? c.Plot.height : c.Plot.width) / count;
            float bar = group * .8f / c.Data.Series.Count;
            for (int si = 0; si < c.Data.Series.Count; si++)
            {
                var s = c.Data.Series[si];
                for (int i = 0; i < s.Points.Count; i++)
                {
                    float slot = group * i + group * .1f + si * bar;
                    Rect rect;
                    if (c.Horizontal)
                    {
                        float zero = c.Map(0, 0).x, end = c.Map(s.Points[i].Y, 0).x;
                        rect = new Rect(Math.Min(zero, end), c.Plot.y + slot, Math.Abs(end - zero), bar * .92f);
                    }
                    else
                    {
                        float zero = c.Map(0, 0).y, end = c.Map(0, s.Points[i].Y).y;
                        rect = new Rect(c.Plot.x + slot, Math.Min(zero, end), bar * .92f, Math.Abs(end - zero));
                    }
                    c.Rectangle(rect, c.SeriesColor(s.Id), new ChartHit(s, i));
                }
            }
        }
    }
    internal sealed class PieRenderer : IChartRenderer
    {
        /// <summary>Prepare cached geometry and hit regions outside the rendering callback.</summary>
        public void Build(ChartRenderContext c)
        {
            if (c.Data.Series.Count == 0) return;
            var s = c.Data.Series[0]; double total = 0;
            foreach (var p in s.Points) total += p.Y;
            if (total <= 0) return;
            float radius = Mathf.Max(0, Mathf.Min(c.Plot.width, c.Plot.height) * .47f);
            float angle = -Mathf.PI / 2;
            for (int i = 0; i < s.Points.Count; i++)
            {
                if (s.Points[i].Y == 0) continue;
                float end = angle + (float)(s.Points[i].Y / total * Math.PI * 2);
                var p = c.Polygon(c.ItemColor(s.Id, i), new ChartHit(s, i));
                p.Sector = true; p.HitCenter = c.Plot.center; p.HitRadius = radius; p.StartAngle = angle; p.EndAngle = end;
                p.Vertices.Add(c.Plot.center);
                int steps = Math.Max(2, Mathf.CeilToInt((end - angle) * radius / 3));
                for (int j = 0; j <= steps; j++)
                {
                    float a = Mathf.Lerp(angle, end, j / (float)steps);
                    p.Vertices.Add(c.Plot.center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
                }
                angle = end;
            }
        }
    }
    /// <summary>Double-precision automatic limits and readable 1/2/5 ticks.</summary>
    public static class ChartAxes
    {
        /// <summary>Choose a readable 1/2/5 numeric tick step for a positive finite span.</summary>
        public static double Step(double span, int targetTicks)
        {
            double rough = span / Math.Max(2, targetTicks);
            double power = Math.Pow(10, Math.Floor(Math.Log10(rough)));
            double fraction = rough / power;
            return (fraction <= 1 ? 1 : fraction <= 2 ? 2 : fraction <= 5 ? 5 : 10) * power;
        }
        /// <summary>Expand empty or constant automatic bounds and optionally include a zero baseline.</summary>
        public static void Expand(ref double min, ref double max, bool zero)
        {
            if (double.IsInfinity(min)) { min = 0; max = 1; }
            if (zero) { min = Math.Min(0, min); max = Math.Max(0, max); }
            if (min == max) { double delta = Math.Max(1, Math.Abs(min) * .1); min -= delta; max += delta; }
            double step = Step(max - min, 5);
            min = Math.Floor(min / step) * step; max = Math.Ceiling(max / step) * step;
        }
    }
}
