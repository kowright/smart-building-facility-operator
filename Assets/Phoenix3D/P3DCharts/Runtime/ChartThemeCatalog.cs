using System;
using System.Linq;
using UnityEngine;

namespace Phoenix3D.Charts
{
    [CreateAssetMenu(menuName = "Phoenix3D/Charts/Theme Catalog")]
    public sealed class ChartThemeCatalog : ScriptableObject
    {
        [Tooltip("Themes available to runtime dropdowns. Store catalogs under Resources/P3DCharts/ThemeCatalogs. Free and Plus use separate catalogs.")]
        public ChartTheme[] Themes = Array.Empty<ChartTheme>();
        public static ChartTheme[] AvailableThemes() => Resources.LoadAll<ChartThemeCatalog>("P3DCharts/ThemeCatalogs")
            .SelectMany(c => c.Themes ?? Array.Empty<ChartTheme>())
            .Where(t => t != null && !string.IsNullOrWhiteSpace(t.Id))
            .OrderBy(t => t.Order).ThenBy(t => t.Id, StringComparer.Ordinal)
            .GroupBy(t => t.Id, StringComparer.Ordinal).Select(g => g.First()).ToArray();
    }
}
