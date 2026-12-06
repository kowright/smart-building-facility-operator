using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Phoenix3D.Charts
{
    public enum ChartImageSizing { Stretch, Fit, Cover }
    /// <summary>Portable background. Sprite borders supply slicing; texture slicing uses Slice (left, top, right, bottom).</summary>
    [Serializable]
    public sealed class ChartBackgroundStyle
    {
        [Tooltip("Solid color behind the background artwork.")]
        public Color Color = new Color(0.97f, 0.98f, 1, 1);
        [Tooltip("Optional sprite artwork. Takes priority over Texture.")]
        public Sprite Sprite;
        [Tooltip("Optional texture artwork, used when no sprite is assigned.")]
        public Texture2D Texture;
        [Tooltip("Color multiplied into the artwork. White preserves its original colors.")]
        public Color Tint = UnityEngine.Color.white;
        [Tooltip("Stretch fills the panel, Fit shows the whole image, and Cover fills the panel by cropping.")]
        public ChartImageSizing Sizing;
        [Tooltip("Keep decorative corners and edges from stretching using nine-slice rendering.")]
        public bool Sliced;
        [Tooltip("Size of decorative borders in UI pixels relative to source pixels. Reduce for high-resolution artwork; 1 preserves original border size.")]
        [Min(.01f)] public float SliceScale = 1;
        [Tooltip("Border thickness in texture pixels. Controls image stretching, not content spacing. Sprites use their own borders.")]
        public Vector4 Slice;
        [Tooltip("Safe space inside the visible frame, including transparent image margins. Moves title, legend, and plot together.")]
        public Vector4 Padding = new Vector4(12, 12, 12, 12);
    }
    /// <summary>Immutable-at-runtime shared chart appearance. Duplicate the asset to customize.</summary>
    [CreateAssetMenu(menuName = "Phoenix3D/Charts/Theme")]
    public sealed class ChartTheme : ScriptableObject
    {
        [Tooltip("Unique identifier used by saved selections and runtime theme switching.")]
        public string Id;
        [Tooltip("Friendly name shown in theme dropdowns.")]
        public string DisplayName;
        [Tooltip("Optional decorative heading used by the showcase. Empty uses Display Name.")]
        public string DisplayTitle;
        [Tooltip("Dropdown order. Lower numbers appear first.")]
        public int Order;
        [Tooltip("Full-dashboard background image, behind all chart panels.")]
        public Sprite DashboardBackground;
        [Tooltip("Color behind or tinting the dashboard background image.")]
        public Color DashboardBackgroundColor = Color.white;
        [Tooltip("Text color outside chart panels. Alpha zero inherits the chart text color.")]
        public Color DashboardTextColor = Color.clear;
        public Color DashboardForeground => DashboardTextColor.a > 0 ? DashboardTextColor : TextColor;
        [Tooltip("Canvas font for headings outside chart cards.")]
        public UnityEngine.Font HeadingFont;
        [Tooltip("Canvas font for controls and captions outside chart cards.")]
        public UnityEngine.Font BodyFont;
        [Tooltip("Secondary dashboard caption color.")]
        public Color MutedColor = Color.gray;
        [Tooltip("Display names for the palette swatches in the showcase.")]
        public string[] PaletteNames;
        [HideInInspector]
        [Tooltip("Colors used for series and pie slices. Explicit series colors take priority.")]
        public ChartPalette Palette;
        [Tooltip("Panel artwork and safe content insets.")]
        public ChartBackgroundStyle Background = new ChartBackgroundStyle();
        [Tooltip("Default color for titles, legend text, and axis labels.")]
        public Color TextColor = new Color(.16f, .2f, .28f);
        [Tooltip("Color and transparency of chart grid lines.")]
        public Color GridColor = new Color(.3f, .4f, .5f, .18f);
        [Tooltip("Fill behind the plot, inside the panel artwork.")]
        public Color PlotColor = Color.clear;
        [Tooltip("Line thickness in logical UI pixels.")]
        public float LineWidth = 2;
        [Tooltip("Radius of the dots at line data points.")]
        public float MarkerRadius = 3;
        [Tooltip("Display a dot at each line-chart value.")]
        public bool ShowMarkers = true;
        [Tooltip("UI Toolkit font asset used for chart text.")]
        public UnityEngine.TextCore.Text.FontAsset Font;
        [Tooltip("Size of axis labels and legend text in logical UI pixels.")]
        [Min(8)] public float FontSize = 12;
        [Tooltip("Size of the panel heading.")]
        [Min(8)] public float TitleFontSize = 16;
        [Tooltip("Normal, bold, or italic styling for the panel heading.")]
        public FontStyle TitleFontStyle = FontStyle.Bold;
        [Tooltip("Size of the optional subtitle.")]
        [Min(8)] public float SubtitleFontSize = 11;
        [Tooltip("Optional UI Toolkit font for the subtitle. Empty inherits the main chart font.")]
        public UnityEngine.TextCore.Text.FontAsset SubtitleFont;
        [Tooltip("Use the specified percentage color instead of choosing black or white automatically.")]
        public bool OverridePieLabelColor;
        [Tooltip("Percentage text color when Override Pie Label Color is enabled.")]
        public Color PieLabelColor = Color.white;
        [Tooltip("Advanced UI Toolkit style overrides. Usually leave this unchanged.")]
        public StyleSheet NativeStyleSheet;
        [Tooltip("Extra space around the title and subtitle only. Does not move the legend or change the panel artwork. Left, top, right, bottom in logical UI pixels.")]
        public Vector4 HeaderPadding;
    }
    /// <summary>Manual range; disable to return to automatic ticks.</summary>
    [Serializable]
    public struct ChartAxisRange
    {
        [Tooltip("Use the specified fixed range instead of calculating it from the data.")]
        public bool Enabled;
        [Tooltip("Smallest visible axis value.")]
        public float Min;
        [Tooltip("Largest visible axis value. Must be greater than Min.")]
        public float Max;
        public ChartAxisRange(float min, float max) { Enabled = true; Min = min; Max = max; Validate(); }
        /// <summary>Validate the finite enabled range before applying it.</summary>
        public void Validate()
        {
            if (Enabled && (!ChartData.IsFinite(Min) || !ChartData.IsFinite(Max) || Min >= Max))
                throw new ArgumentException("Axis range requires finite min < max.");
        }
    }
    /// <summary>Explicit enabled flags allow transparent, zero and false overrides.</summary>
    [Serializable]
    public sealed class ChartAppearanceOverrides
    {
        [Tooltip("Override the theme's text color.")]
        public bool TextEnabled;
        [Tooltip("Default color for titles, legend text, and axis labels.")]
        public Color TextColor;
        [Tooltip("Override the theme's grid color.")]
        public bool GridEnabled;
        [Tooltip("Color and transparency of chart grid lines.")]
        public Color GridColor;
        [Tooltip("Override the theme's plot fill.")]
        public bool PlotEnabled;
        [Tooltip("Fill behind the plot, inside the panel artwork.")]
        public Color PlotColor;
        [Tooltip("Override the theme's line thickness.")]
        public bool LineWidthEnabled;
        [Tooltip("Line thickness in logical UI pixels.")]
        [Min(0)] public float LineWidth = 2;
        [Tooltip("Override the theme's marker size.")]
        public bool MarkerRadiusEnabled;
        [Tooltip("Radius of the dots at line data points.")]
        [Min(0)] public float MarkerRadius = 3;
        [Tooltip("Override whether the theme displays line-point dots.")]
        public bool MarkersEnabled;
        [Tooltip("Display a dot at each line-chart value.")]
        public bool ShowMarkers;
    }
    /// <summary>Optional per-chart extension configuration. Implementations belong to extension assemblies.</summary>
    public abstract class ChartExtensionSettings : ScriptableObject
    {
        /// <summary>Optional geometry decoration before labels and annotations are prepared.</summary>
        public virtual void PrepareGeometry(ChartRenderContext context) { }
        public virtual void BuildOverlay(ChartRenderContext context) { }
    }
    /// <summary>Registry-backed Inspector/UI Builder attribute.</summary>
    public sealed class ChartKindAttribute : PropertyAttribute { }
}
