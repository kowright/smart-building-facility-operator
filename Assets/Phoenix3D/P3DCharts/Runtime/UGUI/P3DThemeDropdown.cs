using System.Linq;
using UnityEngine;

namespace Phoenix3D.Charts
{
    [RequireComponent(typeof(UnityEngine.UI.Dropdown))]
    public sealed class P3DThemeDropdown : MonoBehaviour
    {
        [Tooltip("Theme group controlled by this dropdown. Empty searches its parents.")]
        public P3DChartThemeGroup Group;
        UnityEngine.UI.Dropdown dropdown;
        ChartTheme[] themes;
        void OnEnable()
        {
            dropdown = GetComponent<UnityEngine.UI.Dropdown>();
            if (Group == null) Group = GetComponentInParent<P3DChartThemeGroup>();
            themes = P3DChartThemeGroup.AvailableThemes();
            dropdown.ClearOptions(); dropdown.AddOptions(themes.Select(t => t.DisplayName).ToList());
            dropdown.onValueChanged.AddListener(Choose);
            if (Group != null) { Group.ThemeChanged += Sync; Sync(Group.CurrentTheme); }
        }
        void OnDisable()
        {
            if (dropdown != null) dropdown.onValueChanged.RemoveListener(Choose);
            if (Group != null) Group.ThemeChanged -= Sync;
        }
        void Choose(int index) { if (Group != null && index >= 0 && index < themes.Length) Group.ThemeId = themes[index].Id; }
        void Sync(ChartTheme _) { int index = System.Array.FindIndex(themes, t => t.Id == Group.ThemeId); if (index >= 0) dropdown.SetValueWithoutNotify(index); }
    }
}
