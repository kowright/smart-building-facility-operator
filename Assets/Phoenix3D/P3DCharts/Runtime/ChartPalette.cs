using UnityEngine;

namespace Phoenix3D.Charts
{
    /// <summary>Ordered palette. Series map by stable ID; pie categories map by original item index.</summary>
    [CreateAssetMenu(menuName = "Phoenix3D/Charts/Palette")]
    public sealed class ChartPalette : ScriptableObject
    {
        static readonly Color[] Fallback = { new Color(.12f, .42f, .82f), new Color(.77f, .3f, .12f), new Color(.08f, .5f, .34f), new Color(.56f, .28f, .76f) };
        [Tooltip("Ordered series and slice colors. An empty array uses the built-in fallback palette.")]
        public Color[] Colors = { new Color(.12f, .45f, .88f), new Color(.95f, .48f, .18f), new Color(.12f, .68f, .48f) };
        [Tooltip("Positive-value color available to chart extensions.")]
        public Color Positive = new Color(.12f, .68f, .48f);
        [Tooltip("Negative-value color available to chart extensions.")]
        public Color Negative = new Color(.85f, .22f, .28f);
        /// <summary>Compute a deterministic nonnegative palette index from a stable series ID.</summary>
        public static int StableIndex(string id)
        {
            uint hash = 2166136261;
            foreach (char c in id) hash = (hash ^ c) * 16777619;
            return (int)(hash & 0x7fffffff);
        }
        /// <summary>Resolve an ordered palette color, using the deterministic fallback for empty palettes.</summary>
        public static Color Resolve(ChartPalette palette, int index)
        {
            if (palette != null && palette.Colors != null && palette.Colors.Length > 0)
                return palette.Colors[index % palette.Colors.Length];
            return Fallback[index % Fallback.Length];
        }
    }
}
