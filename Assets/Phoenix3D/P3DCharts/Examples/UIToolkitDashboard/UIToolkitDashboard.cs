using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Phoenix3D.Charts.Examples
{
    [ExecuteAlways, RequireComponent(typeof(UIDocument))]
    public sealed class UIToolkitDashboard : MonoBehaviour
    {
        [Tooltip("Theme for the dashboard and all three native charts. The dropdown lists installed themes.")]
        [SerializeField] ChartTheme theme;
        VisualElement root, dashboard, board;
        DropdownField picker;
        DropdownField stylePicker;
        VisualElement plusMessage;
        Button viewPlus, closePlusMessage;
        DemoRenderStyles.ISession styleSession;
        int selectedStyle;
        IVisualElementScheduledItem menuPickingUpdate;
        ChartTheme[] themes;
        bool dirty = true;
        public ChartTheme Theme { get => theme; set { theme = value; dirty = true; ApplyTheme(); } }
        void OnEnable() { dirty = true; }
        void OnValidate() { dirty = true; }
        void OnDisable() { Unbind(); }
        void Update()
        {
            var current = GetComponent<UIDocument>().rootVisualElement;
            if (root != current || dashboard == null) Bind(current);
            if (dirty) ApplyTheme();
            if (dashboard != null && theme != null) { SetColors("production", 0, 1); SetColors("resources", 0, 2); }
        }
        void Unbind()
        {
            menuPickingUpdate?.Pause(); menuPickingUpdate = null;
            if (picker != null)
            {
                picker.UnregisterValueChangedCallback(ChooseTheme);
                picker.UnregisterCallback<PointerDownEvent>(PreparePointerMenu, TrickleDown.TrickleDown);
                picker.UnregisterCallback<NavigationSubmitEvent>(PrepareKeyboardMenu, TrickleDown.TrickleDown);
            }
            if (root != null) root.UnregisterCallback<GeometryChangedEvent>(Resize);
            if (stylePicker != null)
            {
                stylePicker.UnregisterValueChangedCallback(ChooseStyle);
                stylePicker.UnregisterCallback<PointerDownEvent>(PreparePointerMenu, TrickleDown.TrickleDown);
                stylePicker.UnregisterCallback<NavigationSubmitEvent>(PrepareKeyboardMenu, TrickleDown.TrickleDown);
            }
            if (viewPlus != null) viewPlus.clicked -= OpenPlus;
            if (closePlusMessage != null) closePlusMessage.clicked -= ClosePlusMessage;
            styleSession?.Dispose(); styleSession = null; selectedStyle = 0;
            stylePicker = null; plusMessage = null; viewPlus = closePlusMessage = null;
            root = dashboard = board = null; picker = null;
        }
        void Bind(VisualElement current)
        {
            Unbind(); root = current;
            dashboard = root?.Q("dashboard"); board = root?.Q("board");
            if (dashboard == null || board == null) return;
            themes = ChartThemeCatalog.AvailableThemes();
            picker = root.Q<DropdownField>("themePicker");
            picker.choices = themes.Select(t => t.DisplayName).ToList();
            picker.RegisterValueChangedCallback(ChooseTheme);
            picker.RegisterCallback<PointerDownEvent>(PreparePointerMenu, TrickleDown.TrickleDown);
            picker.RegisterCallback<NavigationSubmitEvent>(PrepareKeyboardMenu, TrickleDown.TrickleDown);
            stylePicker = root.Q<DropdownField>("stylePicker");
            stylePicker.choices = DemoRenderStyles.Names.ToList(); stylePicker.SetValueWithoutNotify("Flat");
            stylePicker.RegisterValueChangedCallback(ChooseStyle);
            stylePicker.RegisterCallback<PointerDownEvent>(PreparePointerMenu, TrickleDown.TrickleDown);
            stylePicker.RegisterCallback<NavigationSubmitEvent>(PrepareKeyboardMenu, TrickleDown.TrickleDown);
            plusMessage = root.Q("plusMessage"); viewPlus = root.Q<Button>("viewPlus"); closePlusMessage = root.Q<Button>("closePlusMessage");
            ClosePlusMessage();
            viewPlus.clicked += OpenPlus; closePlusMessage.clicked += ClosePlusMessage;
            root.RegisterCallback<GeometryChangedEvent>(Resize);
            root.Q<ChartElement>("production").XRange = new ChartAxisRange(0, 11);
            root.Q<ChartElement>("production").YRange = new ChartAxisRange(0, 400);
            root.Q<ChartElement>("resources").YRange = new ChartAxisRange(0, 400);
            foreach (var setter in GetComponents<SimpleChartSetter>()) setter.ApplyValues();
            dirty = true; Fit();
        }
        void Resize(GeometryChangedEvent evt) => Fit();
        void PreparePointerMenu(PointerDownEvent evt)
        {
            if (evt.button == 0) PrepareMenu(evt.currentTarget as DropdownField);
        }
        void PrepareKeyboardMenu(NavigationSubmitEvent evt) => PrepareMenu(evt.currentTarget as DropdownField);
        void PrepareMenu(DropdownField field)
        {
            menuPickingUpdate?.Pause();
            // The popup is created after the field handles the opening event.
            int attempts = 0;
            menuPickingUpdate = field.schedule.Execute(() =>
            {
                // Unity 6.0.25 picks item-content instead of the selectable row at its center.
                bool found = false;
                root?.panel?.visualTree.Query<VisualElement>(className: "unity-base-dropdown__item-content")
                    .ForEach(content => { content.pickingMode = PickingMode.Ignore; found = true; });
                if (found || ++attempts >= 10) menuPickingUpdate?.Pause();
            }).Every(16);
        }
        void Fit()
        {
            if (board == null || root.contentRect.width <= 0 || root.contentRect.height <= 0) return;
            float scale = Mathf.Min(root.contentRect.width / 1536, root.contentRect.height / 1024);
            board.style.scale = new Scale(new Vector3(scale, scale, 1));
            board.style.left = (root.contentRect.width - 1536 * scale) / 2;
            board.style.top = (root.contentRect.height - 1024 * scale) / 2;
        }
        void ChooseTheme(ChangeEvent<string> evt)
        {
            int index = picker.index;
            if (index >= 0 && index < themes.Length) Theme = themes[index];
        }
        void ChooseStyle(ChangeEvent<string> evt)
        {
            int index = System.Array.IndexOf(DemoRenderStyles.Names, evt.newValue);
            if (index < 0) return;
            if (styleSession == null && index != 0)
                styleSession = DemoRenderStyles.NativeFactory?.Invoke(root.Query<ChartElement>().ToList().ToArray());
            if (index == 0 || styleSession != null) { styleSession?.Apply(index); selectedStyle = index; ClosePlusMessage(); }
            else { stylePicker.SetValueWithoutNotify(DemoRenderStyles.Names[selectedStyle]); plusMessage.style.display = DisplayStyle.Flex; }
        }
        void OpenPlus() => Application.OpenURL(DemoRenderStyles.StoreUrl);
        void ClosePlusMessage() { if (plusMessage != null) plusMessage.style.display = DisplayStyle.None; }
        public void ApplyTheme()
        {
            if (dashboard == null) return;
            if (theme == null) theme = themes.FirstOrDefault(t => t.Id == "porcelain") ?? themes.FirstOrDefault();
            if (theme == null) return;
            dirty = false;
            dashboard.style.backgroundImage = new StyleBackground(theme.DashboardBackground);
            dashboard.style.backgroundColor = theme.DashboardBackgroundColor;
            dashboard.style.color = theme.DashboardForeground;
            if (theme.BodyFont != null) dashboard.style.unityFontDefinition = FontDefinition.FromFont(theme.BodyFont);
            root.Query<Label>(className: "muted").ForEach(label => label.style.color = theme.MutedColor);
            var title = root.Q<Label>("themeTitle");
            title.text = string.IsNullOrEmpty(theme.DisplayTitle) ? theme.DisplayName : theme.DisplayTitle;
            if (theme.HeadingFont != null) title.style.unityFontDefinition = FontDefinition.FromFont(theme.HeadingFont);
            root.Query<ChartElement>().ForEach(chart => chart.Theme = theme);
            SetColors("production", 0, 1); SetColors("resources", 0, 2);
            picker.SetValueWithoutNotify(theme.DisplayName);
            foreach (var field in new[] { picker, stylePicker })
            {
                var input = field.Q(className: "unity-base-field__input");
                if (input != null) { input.style.backgroundColor = theme.DashboardForeground.grayscale > .5f ? new Color(.08f, .12f, .16f) : new Color(.97f, .96f, .93f); input.style.color = theme.DashboardForeground; }
            }
            var preview = root.Q("panelPreview"); var background = theme.Background;
            preview.style.backgroundImage = background.Sprite != null ? new StyleBackground(background.Sprite) : new StyleBackground(background.Texture);
            preview.style.backgroundColor = background.Color;
            preview.style.unityBackgroundImageTintColor = background.Tint;
            Vector4 border = background.Sprite != null ? new Vector4(background.Sprite.border.x, background.Sprite.border.w, background.Sprite.border.z, background.Sprite.border.y) : background.Slice;
            preview.style.unitySliceScale = background.SliceScale;
            preview.style.unitySliceLeft = background.Sliced ? (int)border.x : 0; preview.style.unitySliceTop = background.Sliced ? (int)border.y : 0;
            preview.style.unitySliceRight = background.Sliced ? (int)border.z : 0; preview.style.unitySliceBottom = background.Sliced ? (int)border.w : 0;
            for (int i = 0; i < 4; i++)
            {
                Color color = ChartPalette.Resolve(theme.Palette, i);
                root.Q("color" + i).style.backgroundColor = color;
                root.Q<Label>("name" + i).text = theme.PaletteNames != null && i < theme.PaletteNames.Length ? theme.PaletteNames[i] : "Color " + (i + 1);
                root.Q<Label>("hex" + i).text = "#" + ColorUtility.ToHtmlStringRGB(color);
            }
        }
        void SetColors(string name, params int[] indices)
        {
            var chart = root.Q<ChartElement>(name);
            for (int i = 0; i < chart.Data.Series.Count && i < indices.Length; i++)
            {
                string id = chart.Data.Series[i].Id;
                Color color = ChartPalette.Resolve(theme.Palette, indices[i]);
                if (!chart.Data.TryGetSeriesColor(id, out var current) || current != color) chart.SetSeriesColor(id, color);
            }
        }
    }
}
