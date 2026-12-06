using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Phoenix3D.Charts.Editor
{
    [CustomEditor(typeof(P3DChartThemeGroup)), CanEditMultipleObjects]
    public sealed class ChartThemeGroupEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            var themes = P3DChartThemeGroup.AvailableThemes();
            var ids = themes.Select(t => t.Id).ToList();
            var property = serializedObject.FindProperty("themeId");
            if (!ids.Contains(property.stringValue)) ids.Add(property.stringValue);
            var field = new DropdownField("Theme", ids, property.stringValue);
            field.tooltip = "Choose the installed theme applied to this background and child charts.";
            field.formatListItemCallback = id => themes.FirstOrDefault(t => t.Id == id)?.DisplayName ?? id + " (not installed)";
            field.formatSelectedValueCallback = field.formatListItemCallback;
            field.RegisterValueChangedCallback(e =>
            {
                serializedObject.Update(); property.stringValue = e.newValue; serializedObject.ApplyModifiedProperties();
                foreach (P3DChartThemeGroup group in targets) group.ApplyTheme();
            });
            field.TrackPropertyValue(property, p => field.SetValueWithoutNotify(p.stringValue)); root.Add(field);
            root.Add(new Button(() =>
            {
                var selected = themes.FirstOrDefault(t => t.Id == property.stringValue);
                if (selected != null) { Selection.activeObject = selected; EditorGUIUtility.PingObject(selected); }
            }) { text = "Edit Theme", tooltip = "Open this theme's combined dashboard and chart appearance settings." });
            root.Add(new HelpBox("Applies background and theme to child charts, including inactive ones. Nested groups manage their own children. Enable Ignore Group Theme on a chart to keep its own style.", HelpBoxMessageType.Info));
            return root;
        }
    }
}
