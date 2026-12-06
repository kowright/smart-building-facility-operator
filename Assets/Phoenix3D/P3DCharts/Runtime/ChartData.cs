using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace Phoenix3D.Charts
{
    /// <summary>A finite XY sample. Line X coordinates must be non-descending.</summary>
    [Serializable]
    public struct ChartPoint
    {
        public float X;
        public float Y;
        public ChartPoint(float x, float y) { X = x; Y = y; }
    }

    /// <summary>Immutable view of an owned series; use ChartData methods to change it.</summary>
    public sealed class ChartSeries
    {
        internal readonly List<ChartPoint> points = new List<ChartPoint>();
        internal readonly List<string> labels = new List<string>();
        /// <summary>Stable identity, independent of list or registry ordering.</summary>
        public string Id { get; internal set; }
        /// <summary>Read-only original-order XY samples.</summary>
        public IReadOnlyList<ChartPoint> Points { get; }
        /// <summary>Read-only indexed category labels; null entries use X formatting.</summary>
        public IReadOnlyList<string> Labels { get; }
        internal ChartSeries(string id)
        {
            Id = id; Points = points.AsReadOnly(); Labels = labels.AsReadOnly();
        }
    }

    /// <summary>Copied, transactional, main-thread chart storage. No implicit runtime sample data.</summary>
    public sealed class ChartData
    {
        readonly List<ChartSeries> series = new List<ChartSeries>();
        readonly List<ChartPoint> scratch = new List<ChartPoint>();
        readonly List<string> scratchLabels = new List<string>();
        readonly ChartSeries candidate = new ChartSeries("");
        readonly List<ChartSeries> proposed = new List<ChartSeries>();
        readonly Dictionary<string, Color> colors = new Dictionary<string, Color>(StringComparer.Ordinal);
        readonly int thread = System.Threading.Thread.CurrentThread.ManagedThreadId;
        string kind = "line";
        /// <summary>Read-only series collection in insertion order.</summary>
        public IReadOnlyList<ChartSeries> Series { get; }
        /// <summary>Raised after a validated data or series-color change.</summary>
        public event Action Changed;
        public string Kind
        {
            get => kind;
            set
            {
                CheckThread();
                if (string.IsNullOrWhiteSpace(value)) throw new ArgumentException("Chart kind cannot be empty.");
                ValidateKind(value, series);
                if (kind == value) return;
                kind = value; Notify();
            }
        }
        public ChartData() { Series = new ReadOnlyCollection<ChartSeries>(series); }
        /// <summary>Reject mutation from a thread other than the creating Unity main thread.</summary>
        public void CheckThread()
        {
            if (thread != System.Threading.Thread.CurrentThread.ManagedThreadId)
                throw new InvalidOperationException("Chart changes must run on the creating Unity main thread.");
        }
        /// <summary>Return true for finite float values.</summary>
        public static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        /// <summary>Run installed renderer-specific validation without changing data.</summary>
        public static void ValidateKind(string id, IReadOnlyList<ChartSeries> values)
        {
            if (ChartRegistry.TryGet(id, out var descriptor)) descriptor.Validate(values);
        }
        /// <summary>Return the read-only series view for an ID, or null when absent.</summary>
        public ChartSeries FindSeries(string id) => series.Find(s => s.Id == id);
        /// <summary>Replace all series with a copied default series. Invalid input preserves previous data.</summary>
        public void SetData(IReadOnlyList<float> values, IReadOnlyList<string> labels = null)
        {
            Prepare(values, labels);
            Commit("default", true);
        }
        /// <summary>Create or replace a copied series by stable ID, preserving unrelated series.</summary>
        public void SetSeries(string id, IReadOnlyList<float> values, IReadOnlyList<string> labels = null)
        {
            Prepare(values, labels); Commit(id, false);
        }
        /// <summary>Create or replace a copied series by stable ID, preserving unrelated series.</summary>
        public void SetSeries(string id, IReadOnlyList<ChartPoint> values, IReadOnlyList<string> labels = null)
        {
            CheckThread();
            if (values == null) throw new ArgumentNullException(nameof(values));
            ValidateLabels(values.Count, labels);
            scratch.Clear(); scratchLabels.Clear();
            for (int i = 0; i < values.Count; i++)
            {
                ValidatePoint(values[i]); scratch.Add(values[i]); scratchLabels.Add(labels == null ? null : labels[i]);
            }
            Commit(id, false);
        }
        void Prepare(IReadOnlyList<float> values, IReadOnlyList<string> labels)
        {
            CheckThread();
            if (values == null) throw new ArgumentNullException(nameof(values));
            ValidateLabels(values.Count, labels);
            scratch.Clear(); scratchLabels.Clear();
            for (int i = 0; i < values.Count; i++)
            {
                var point = new ChartPoint(i, values[i]); ValidatePoint(point);
                scratch.Add(point); scratchLabels.Add(labels == null ? null : labels[i]);
            }
        }
        void Commit(string id, bool replace)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Series ID cannot be empty.");
            candidate.Id = id; candidate.points.Clear(); candidate.labels.Clear();
            candidate.points.AddRange(scratch); candidate.labels.AddRange(scratchLabels);
            proposed.Clear(); if (!replace) proposed.AddRange(series);
            int index = proposed.FindIndex(s => s.Id == id);
            if (index < 0) proposed.Add(candidate); else proposed[index] = candidate;
            ValidateKind(kind, proposed);
            var owned = FindSeries(id) ?? new ChartSeries(id);
            owned.points.Clear(); owned.points.AddRange(scratch);
            owned.labels.Clear(); owned.labels.AddRange(scratchLabels);
            if (replace) { series.Clear(); series.Add(owned); }
            else if (index < 0) series.Add(owned);
            Notify();
        }
        /// <summary>Atomically copy a complete prepared dataset, kind and color overrides. Invalid input preserves the current chart.</summary>
        public void ReplaceData(ChartData source)
        {
            CheckThread();
            if (source == null) throw new ArgumentNullException(nameof(source));
            ValidateKind(source.kind, source.Series);
            var copied = new List<ChartSeries>();
            foreach (var s in source.Series)
            {
                var copy = new ChartSeries(s.Id); copy.points.AddRange(s.Points); copy.labels.AddRange(s.Labels); copied.Add(copy);
            }
            var copiedColors = new Dictionary<string, Color>(source.colors);
            series.Clear(); series.AddRange(copied); kind = source.kind;
            colors.Clear(); foreach (var pair in copiedColors) colors.Add(pair.Key, pair.Value);
            Notify();
        }
        /// <summary>Append a validated sample to an existing series. Values-only X advances by one.</summary>
        public void AppendPoint(string id, float value, string label = null)
        {
            var s = RequireSeries(id);
            float x = s.points.Count == 0 ? 0 : s.points[s.points.Count - 1].X + 1;
            AppendPoint(id, new ChartPoint(x, value), label);
        }
        /// <summary>Append a validated sample to an existing series. Values-only X advances by one.</summary>
        public void AppendPoint(string id, ChartPoint point, string label = null)
        {
            CheckThread(); ValidatePoint(point);
            var s = RequireSeries(id);
            s.points.Add(point); s.labels.Add(label);
            try { ValidateKind(kind, series); }
            catch { s.points.RemoveAt(s.points.Count - 1); s.labels.RemoveAt(s.labels.Count - 1); throw; }
            Notify();
        }
        /// <summary>Replace an indexed sample transactionally; invalid input preserves previous data.</summary>
        public void UpdatePoint(string id, int index, ChartPoint point, string label = null)
        {
            CheckThread(); ValidatePoint(point); var s = RequireSeries(id);
            var old = s.points[index]; var oldLabel = s.labels[index];
            s.points[index] = point; s.labels[index] = label;
            try { ValidateKind(kind, series); }
            catch { s.points[index] = old; s.labels[index] = oldLabel; throw; }
            Notify();
        }
        /// <summary>Remove an indexed sample and its category label.</summary>
        public void RemovePoint(string id, int index)
        {
            CheckThread(); var s = RequireSeries(id); s.points.RemoveAt(index); s.labels.RemoveAt(index); Notify();
        }
        /// <summary>Remove a series and its color override; return false when no series matches.</summary>
        public bool RemoveSeries(string id)
        {
            CheckThread(); int index = series.FindIndex(s => s.Id == id);
            if (index < 0) return false;
            series.RemoveAt(index); colors.Remove(id); Notify(); return true;
        }
        /// <summary>Remove all series and clear stale interaction state.</summary>
        public void ClearData() { CheckThread(); series.Clear(); Notify(); }
        /// <summary>Set an explicit color for an existing stable series ID.</summary>
        public void SetSeriesColor(string id, Color color) { CheckThread(); RequireSeries(id); colors[id] = color; Notify(); }
        /// <summary>Remove a series color override and return to palette resolution.</summary>
        public void ClearSeriesColor(string id) { CheckThread(); if (colors.Remove(id)) Notify(); }
        /// <summary>Remove all explicit series colors.</summary>
        public void ClearSeriesColors() { CheckThread(); colors.Clear(); Notify(); }
        /// <summary>Read an explicit series-color override without resolving its palette fallback.</summary>
        public bool TryGetSeriesColor(string id, out Color color) => colors.TryGetValue(id, out color);
        ChartSeries RequireSeries(string id) => FindSeries(id) ?? throw new ArgumentException("No series named '" + id + "'. Call SetSeries first.");
        static void ValidatePoint(ChartPoint point)
        {
            if (!IsFinite(point.X) || !IsFinite(point.Y)) throw new ArgumentException("Samples must be finite.");
        }
        static void ValidateLabels(int count, IReadOnlyList<string> labels)
        {
            if (labels != null && count != labels.Count) throw new ArgumentException("Labels must match the value count.");
        }
        void Notify() => Changed?.Invoke();
    }
}
