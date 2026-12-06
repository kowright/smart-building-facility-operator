using UnityEngine;

namespace Phoenix3D.Charts
{
    public enum ThemeGraphicRole { Text, MutedText, Palette, PaletteName, PaletteHex, ThemeName, PanelPreview, ControlBackground }
    [ExecuteAlways]
    public sealed class P3DThemeGraphic : MonoBehaviour
    {
        [Tooltip("Which theme value this dashboard graphic follows.")]
        public ThemeGraphicRole Role;
        [Tooltip("Zero-based palette color index. Zero means the first color.")]
        public int PaletteIndex;
        [Tooltip("Use the dashboard heading font instead of the body font.")]
        public bool HeadingFont;
        [Tooltip("Optional text placed before the theme's display title.")]
        public string ThemeNamePrefix = "";
        void OnEnable()
        {
            var group = GetComponentInParent<P3DChartThemeGroup>(true);
            if (group != null && group.CurrentTheme != null) Apply(group.CurrentTheme);
        }
        public void Apply(ChartTheme theme)
        {
            var graphic = GetComponent<UnityEngine.UI.Graphic>(); if (graphic == null) return;
            var paletteColor = ChartPalette.Resolve(theme.Palette, Mathf.Max(0, PaletteIndex));
            graphic.color = Role == ThemeGraphicRole.Palette ? paletteColor : Role == ThemeGraphicRole.MutedText || Role == ThemeGraphicRole.PaletteHex ? theme.MutedColor : theme.DashboardForeground;
            if (Role == ThemeGraphicRole.ControlBackground) graphic.color = theme.DashboardForeground.grayscale > .5f ? new Color(.08f, .12f, .16f, .96f) : new Color(.97f, .96f, .93f, .96f);
            var text = graphic as UnityEngine.UI.Text;
            if (text != null)
            {
                var font = HeadingFont ? theme.HeadingFont : theme.BodyFont; if (font != null) text.font = font;
                if (Role == ThemeGraphicRole.ThemeName) text.text = ThemeNamePrefix + (string.IsNullOrEmpty(theme.DisplayTitle) ? theme.DisplayName : theme.DisplayTitle);
                if (Role == ThemeGraphicRole.PaletteName) text.text = theme.PaletteNames != null && PaletteIndex < theme.PaletteNames.Length && PaletteIndex >= 0 ? theme.PaletteNames[PaletteIndex] : "Color " + (PaletteIndex + 1);
                if (Role == ThemeGraphicRole.PaletteHex) text.text = "#" + ColorUtility.ToHtmlStringRGB(paletteColor);
            }
            if (Role == ThemeGraphicRole.PanelPreview && graphic is P3DBackgroundImage frame)
            {
                var background = theme.Background;
                frame.color = background.Tint; frame.sprite = background.Sprite;
                frame.FrameTexture = background.Texture; frame.FrameBorder = background.Slice; frame.FrameScale = background.SliceScale;
                frame.pixelsPerUnitMultiplier = 1 / UnityEngine.Mathf.Max(.01f, background.SliceScale);
                frame.type = background.Sliced ? UnityEngine.UI.Image.Type.Sliced : UnityEngine.UI.Image.Type.Simple;
            }
        }
    }
}
