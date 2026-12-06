using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Phoenix3D.Charts
{
    [Serializable]
    public struct ChartValue
    {
        [Tooltip("Category text displayed on the axis, legend, or tooltip.")]
        public string Label;
        [Tooltip("Numeric value for this category.")]
        public float Value;

        public ChartValue(string label, float value) { Label = label; Value = value; }
    }

    [Serializable]
    public sealed class ChartValueSeries
    {
        [Tooltip("Series name shown in the legend and tooltips.")]
        public string Name = "Series";
        [Tooltip("Paired category labels and values.")]
        public ChartValue[] Items = { new ChartValue("A", 10), new ChartValue("B", 20) };
    }

    
    [ExecuteAlways, AddComponentMenu("UI/Phoenix3D Simple Chart Setter")]
    public sealed class SimpleChartSetter : MonoBehaviour
    {
        [Tooltip("Enable for multiple lines or grouped bars. Pie charts use a single series.")]
        public bool MultipleSeries;
        [Tooltip("Paired category labels and values.")]
        public ChartValue[] Items = { new ChartValue("Workers", 40), new ChartValue("Soldiers", 25), new ChartValue("Children", 35) };
        [Tooltip("Named series with their own paired labels and values.")]
        public ChartValueSeries[] Series = { new ChartValueSeries { Name = "Current" }, new ChartValueSeries { Name = "Previous" } };
        [Tooltip("Name of the native ChartElement in UXML. Not needed when this object has a Canvas chart.")]
        public string ElementName = "example-chart";
        bool pending;

        void OnEnable() { pending = true; }
        void OnValidate() { pending = true; }
        void Update()
        {
            if (!pending) return;
            pending = false;
            ApplyValues();
        }
        public void ApplyValues()
        {
            pending = false;
            try
            {
                var target = TargetData();
                if (target == null) { pending = true; return; }
                var prepared = Prepare(target.Kind);
                foreach (var series in prepared.Series)
                    if (target.TryGetSeriesColor(series.Id, out var color)) prepared.SetSeriesColor(series.Id, color);
                target.ReplaceData(prepared);
            }
            catch (ArgumentException exception) { Debug.LogWarning("Chart values: " + exception.Message, this); }
        }
        ChartData TargetData()
        {
            var canvas = GetComponent<P3DChartUGUI>();
            if (canvas != null) return canvas.Data;
            var document = GetComponent<UIDocument>();
            return document != null ? document.rootVisualElement?.Q<ChartElement>(ElementName)?.Data : null;
        }
        public string ValidationMessage()
        {
            try
            {
                var target = TargetData();
                if (target == null) return "Place this component on a P3DChartUGUI object (or a UIDocument containing the named chart).";
                Prepare(target.Kind);
                return "";
            }
            catch (ArgumentException exception) { return exception.Message; }
        }
        ChartData Prepare(string kind)
        {
            var prepared = new ChartData { Kind = kind };
            if (!MultipleSeries) AddSeries(prepared, "default", Items);
            else
            {
                var names = new HashSet<string>(StringComparer.Ordinal);
                foreach (var series in Series ?? Array.Empty<ChartValueSeries>())
                {
                    if (series == null || string.IsNullOrWhiteSpace(series.Name)) throw new ArgumentException("Give each series a name.");
                    if (!names.Add(series.Name)) throw new ArgumentException("Series names must be unique: " + series.Name);
                    AddSeries(prepared, series.Name, series.Items);
                }
            }
            return prepared;
        }
        static void AddSeries(ChartData data, string name, ChartValue[] source)
        {
            var items = source ?? Array.Empty<ChartValue>();
            var values = new float[items.Length];
            var labels = new string[values.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                values[i] = items[i].Value;
                labels[i] = items[i].Label;
            }
            data.SetSeries(name, values, labels);
        }
    }
}
