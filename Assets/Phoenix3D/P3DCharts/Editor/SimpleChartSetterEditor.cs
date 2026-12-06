
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Phoenix3D.Charts.Editor
{
    [InitializeOnLoad]
    internal static class SimpleChartSetterCreation
    {
        static SimpleChartSetterCreation()
        {
            P3DChartUGUI.EditorCreationRequested += chart =>
            {
                int group = Undo.GetCurrentGroup();
                void Attach()
                {
                    EditorApplication.update -= Attach;
                    if (chart == null || EditorApplication.isPlayingOrWillChangePlaymode || EditorUtility.IsPersistent(chart)
                        || chart.GetComponent<SimpleChartSetter>() != null || chart.Data.Series.Count > 0) return;
                    Undo.AddComponent<SimpleChartSetter>(chart.gameObject);
                    if (Undo.GetCurrentGroup() == group) Undo.CollapseUndoOperations(group);
                }
                EditorApplication.update += Attach;
            };
        }
    }

    [CustomEditor(typeof(SimpleChartSetter)), CanEditMultipleObjects]
    public sealed class SimpleChartSetterEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            root.Add(new HelpBox("Edit labels and values together. Enable Multiple Series for grouped bars or multiple lines. Pie supports one series. Changes apply during Play mode.", HelpBoxMessageType.Info));
            var mode = serializedObject.FindProperty("MultipleSeries");
            root.Add(new PropertyField(mode));
            var items = new PropertyField(serializedObject.FindProperty("Items"), "Items"); root.Add(items);
            var series = new PropertyField(serializedObject.FindProperty("Series"), "Series"); root.Add(series);
            if (((SimpleChartSetter)target).GetComponent<P3DChartUGUI>() == null)
                root.Add(new PropertyField(serializedObject.FindProperty("ElementName"), "UXML Chart Name"));
            var error = new HelpBox("", HelpBoxMessageType.Warning); root.Add(error);
            void Refresh()
            {
                items.style.display = !mode.boolValue || mode.hasMultipleDifferentValues ? DisplayStyle.Flex : DisplayStyle.None;
                series.style.display = mode.boolValue || mode.hasMultipleDifferentValues ? DisplayStyle.Flex : DisplayStyle.None;
                string message = "";
                foreach (SimpleChartSetter setter in targets)
                {
                    message = setter.ValidationMessage();
                    if (message.Length > 0) break;
                }
                error.text = message;
                error.style.display = message.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
            root.TrackSerializedObjectValue(serializedObject, _ => Refresh());
            root.schedule.Execute(Refresh).Every(500);
            Refresh();
            return root;
        }
    }

    [CustomPropertyDrawer(typeof(ChartValue))]
    public sealed class ChartValueDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var row = new VisualElement(); row.style.flexDirection = FlexDirection.Row;
            var label = new TextField { bindingPath = property.FindPropertyRelative("Label").propertyPath, tooltip = "Category name shown on the axis, pie legend, or tooltip." };
            var value = new FloatField { bindingPath = property.FindPropertyRelative("Value").propertyPath, tooltip = "Numeric value for this category. Pie values must be nonnegative." };
            label.style.flexGrow = 1; label.style.flexBasis = 0; label.style.minWidth = 60;
            value.style.width = 90;
            row.Add(label); row.Add(value);
            return row;
        }
    }
}
