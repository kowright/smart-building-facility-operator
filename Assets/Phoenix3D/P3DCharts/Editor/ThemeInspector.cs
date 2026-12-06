using UnityEditor;
using System.Collections.Generic;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace Phoenix3D.Charts.Editor
{
    internal static class ThemeInspectorFields
    {
        public static VisualElement Edges(SerializedProperty property, string label)
        {
            var box = new Foldout { text = label, value = true, tooltip = property.tooltip };
            string[] axes = { "x", "y", "z", "w" }, names = { "Left", "Top", "Right", "Bottom" };
            for (int i = 0; i < 4; i++)
            {
                var field = new FloatField(names[i]) { bindingPath = property.FindPropertyRelative(axes[i]).propertyPath,
                    tooltip = names[i] + (property.name == "Slice" ? " border in texture pixels. " : " spacing in logical UI pixels. ") + property.tooltip };
                box.Add(field);
            }
            return box;
        }
        public static void Add(VisualElement root, SerializedObject source)
        {
            var sections = new Dictionary<string, Foldout>();
            var p = source.GetIterator(); bool children = true;
            while (p.NextVisible(children))
            {
                children = false; if (p.name == "m_Script") continue;
                string section = "";
                if (source.targetObject is ChartTheme)
                {
                    if (p.name == "Id" || p.name == "Order") section = "Theme Identity";
                    else if (p.name == "DashboardBackground" || p.name == "DashboardBackgroundColor" || p.name == "DashboardTextColor" || p.name == "HeadingFont" || p.name == "BodyFont" || p.name == "MutedColor" || p.name == "PaletteNames" || p.name == "DisplayTitle") section = "Dashboard Appearance";
                    else if (p.name == "NativeStyleSheet") section = "Advanced Styling";
                    else if (p.name == "LineWidth" || p.name == "MarkerRadius" || p.name == "ShowMarkers") section = "Lines and Dots";
                    else if (p.name == "OverridePieLabelColor" || p.name == "PieLabelColor") section = "Pie Percentages";
                }
                VisualElement parent = root;
                if (section.Length > 0)
                {
                    if (!sections.TryGetValue(section, out var foldout))
                    { foldout = new Foldout { text = section, value = false }; sections.Add(section, foldout); root.Add(foldout); }
                    parent = foldout;
                }
                if (p.name == "HeaderPadding") parent.Add(Edges(p.Copy(), "Title and Subtitle Spacing"));
                else parent.Add(new PropertyField(p.Copy()) { tooltip = p.tooltip });
            }
        }
    }
    [CustomPropertyDrawer(typeof(ChartBackgroundStyle))]
    public sealed class ChartBackgroundStyleDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var root = new Foldout { text = property.displayName, value = true, tooltip = property.tooltip };
            foreach (var name in new[] { "Color", "Sprite", "Texture", "Tint", "Sizing", "Sliced", "SliceScale" })
                root.Add(new PropertyField(property.FindPropertyRelative(name)));
            root.Add(ThemeInspectorFields.Edges(property.FindPropertyRelative("Padding"), "Content Insets"));
            root.Add(ThemeInspectorFields.Edges(property.FindPropertyRelative("Slice"), "Nine-slice Borders (Texture Pixels)"));
            return root;
        }
    }
    [CustomEditor(typeof(ChartTheme)), CanEditMultipleObjects]
    public sealed class ChartThemeEditor : UnityEditor.Editor
    {
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            root.Add(new HelpBox("One shared theme for chart panels and dashboard appearance. Palette colors are stored inside this asset.", HelpBoxMessageType.Info));
            ThemeInspectorFields.Add(root, serializedObject);
            var theme = (ChartTheme)target;
            if (targets.Length == 1)
            {
                var colors = new Foldout { text = "Palette Colors", value = true };
                root.Add(colors);
                if (theme.Palette != null) colors.Add(new InspectorElement(theme.Palette));
                else colors.Add(new Button(() =>
                {
                    var palette = UnityEngine.ScriptableObject.CreateInstance<ChartPalette>(); palette.name = "Palette";
                    palette.hideFlags = UnityEngine.HideFlags.HideInHierarchy;
                    AssetDatabase.AddObjectToAsset(palette, theme);
                    Undo.RecordObject(theme, "Add theme palette"); theme.Palette = palette;
                    EditorUtility.SetDirty(theme); AssetDatabase.SaveAssets();
                    colors.Clear(); colors.Add(new InspectorElement(palette));
                }) { text = "Add Palette Colors", tooltip = "Store editable palette colors inside this theme asset." });
            }
            return root;
        }
    }
}

