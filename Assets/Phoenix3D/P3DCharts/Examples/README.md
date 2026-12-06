# Examples

Each scene and its supporting files live together:

- **uGUIDashboard/uGUIDashboard.unity**: Canvas dashboard with Inspector data and runtime theme switching. ChartDashboard.prefab and its reference-layout script live here.
- **UIToolkitDashboard/UIToolkitDashboard.unity**: native UI Toolkit version using UIDocument and ChartElement, without Canvas charts or render-texture wrappers. Edit UIToolkitDashboard.uxml and .uss for layout. Three Simple Chart Setter components supply the chart data; the dashboard script handles theme switching.
- **CustomDataSetter/CustomDataSetter.unity**: OrdinaryHistoryExample generates 200 production and consumption samples in code. It owns the chart's data, so no Simple Chart Setter is attached. The optional CustomThemeChart prefab and CustomChartTheme asset demonstrate a custom appearance.

Open scenes from Tools > Phoenix3D > Charts > Examples. SimpleChartSetter is a runtime component in the Phoenix3D.Charts namespace, at Runtime/UGUI/SimpleChartSetter.cs; its Inspector is in Editor.

Both dashboard demos show Flat, Depth and Extruded. Flat works in Free. Selecting the other styles without Plus keeps Flat and opens a dismissible message with a View Plus plan button. Installing Plus enables those selections through its demo adapter. Ordinary chart prefabs do not display upgrade messages.
