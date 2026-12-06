# P3D Charts Free 1.0.0

Line, grouped vertical/horizontal bar and categorical pie charts for Unity 6. Native UI Toolkit and a Canvas component use the same renderer. Free has no watermark, account requirement, point cap or update restriction.

Start with [UI Toolkit](Documentation/UI-Toolkit-Quick-Start.md) or [uGUI](Documentation/UGUI-Quick-Start.md). Open the scenes in Examples for native, Screen Space Overlay and Screen Space Camera workflows. Free includes Minimal Light, Minimal Dark, Transparent HUD and the sprite-backed Porcelain theme. Custom themes and palettes are unlimited.

For a quick Canvas chart, drag `Prefabs/P3DUGUIChart.prefab` onto your Canvas, edit the paired labels and values in **Simple Chart Setter**, and press Play. The Hierarchy's **UI > Phoenix3D Chart** menu also creates a chart with the setter attached. Enable **Multiple Series** for grouped bars or multiple lines. Pie percentages appear by default and can be hidden with **Show Pie Percentages**.

- [API](Documentation/API.md)
- [Canvas guide: Inspector, series and custom code](Documentation/UGUI-Guide.md)
- [Customization and ownership](Documentation/Customization.md)
- [Troubleshooting](Documentation/Troubleshooting.md)
- [Short AI source map](AI/README.md)

Requirements: Unity 6 with UI Toolkit (`com.unity.modules.uielements` 1.0.0) and `com.unity.ugui` 2.0.0. In a stripped-down project, enable **UIElements** under Package Manager > Built-in before importing. The examples' EventSystem uses StandaloneInputModule: use Legacy Input or Both, or replace the input module with your project's Input System UI module. Runtime charts themselves only depend on accepted EventSystem pointer events. No render pipeline dependency.

The current release is tested with Unity 6000.3.8f1 on Windows. Earlier Unity 6 versions and other platforms have not been verified for this release. Plus includes everything in Free, seven extra chart types, managed streaming, reference annotations, render styles, and 63 additional themes. Import Plus directly, or import it over an existing Free installation; no separate Free installation is required.

See [Sprite background themes](Documentation/Art-Themes.md) for Porcelain and the Plus theme collection.

Each theme has one configuration file: `Themes/<Name>/<Name>.asset` (or `Plus/Themes/<Name>/<Name>.asset`). It includes the palette and all chart/dashboard styling. Free and Plus each have one runtime discovery catalog.

For a complete themed dashboard, open **Examples/uGUIDashboard/uGUIDashboard.unity** or drag **Examples/uGUIDashboard/ChartDashboard.prefab** onto your Canvas. Its **P3D Chart Theme Group** changes the background and child chart themes from one Inspector dropdown or the sample's runtime dropdown. See [Dashboard themes](Documentation/Theme-Groups.md).

Both dashboard demos show **Flat / Depth / Extruded**. Flat works in Free. Without Plus, selecting Depth or Extruded retains Flat and shows a dismissible message with a **View Plus plan** button linking to the Asset Store. Installed Plus registers the demo adapter and enables those selections automatically. This UI lives in Examples; Free chart prefabs and runtime components have no upgrade prompts or paid assembly dependencies.

When updating, back up your project and accept updates to the package files. Store your own scripts and duplicated themes outside Assets/Phoenix3D/P3DCharts.

