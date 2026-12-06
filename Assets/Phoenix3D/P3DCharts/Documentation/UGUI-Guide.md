# Canvas guide

## Drag and drop, no script needed

Drag **Prefabs/P3DUGUIChart.prefab** under a Canvas. It starts at 400 × 300 with Minimal Dark and includes **Simple Chart Setter**. Edit its **Items** list (each row contains a label and value), choose the chart Kind on P3DChartUGUI, and enter Play mode. Pie values must be nonnegative. Inspector edits update the chart during Play mode. The complete chart previews in Edit mode and renders in Play mode.

For an existing chart, add **UI > Phoenix3D Simple Chart Setter** from Add Component. It automatically uses P3DChartUGUI on the same object. Call `ApplyValues()` after changing Items or Series from code.

Enable **Multiple Series** for grouped bars or multiple lines. Expand **Series**, give each entry a unique name (also used by the legend), and edit that series' Items. Category positions correspond by item index across series. Disable Multiple Series to return to the single Items list; both configurations are retained while switching. Pie supports one series. The Inspector reports invalid names or values, and invalid edits leave the previous chart data intact.

`OrdinaryHistoryExample` is only for the generated 200-point production/consumption demonstration. Use either it or SimpleChartSetter on a chart, not both.

## Create from the menu or a panel

Both the Hierarchy creation menu and adding P3DChartUGUI through Add Component automatically attach SimpleChartSetter with Workers 40, Soldiers 25 and Children 35, matching the prefab. An existing setter is preserved. Remove the setter when another script supplies your chart data; it is not re-added when the chart is merely enabled or reloaded.

1. In the Hierarchy, right-click a Canvas or one of its children and choose **UI > Phoenix3D Chart**. This creates a 400 × 300 chart; if no Canvas parent is selected, it creates a Canvas first. Set anchors and size as usual. Screen Space Camera canvases need their event/render camera assigned.
2. Alternatively, select an existing UI panel and use the Inspector's **Add Component > UI > Phoenix3D Chart** (`P3DChartUGUI`). Choose Kind, Title, and Theme.
3. Assign a Theme for all appearance settings. Use None for a transparent outer background over your own panel. For custom styling, duplicate a theme and edit its colors, fonts, artwork, and spacing.
4. Set data from your script. The complete chart previews in Edit mode; enter Play mode to try interaction and runtime updates.

```csharp
using Phoenix3D.Charts;
using UnityEngine;

public sealed class CompositionChart : MonoBehaviour
{
    [SerializeField] private P3DChartUGUI chart;
    private void Start()
    {
        chart.ClearData();
        chart.Kind = "pie";
        chart.SetData(new float[] { 40, 25, 35 },
            new string[] { "Workers", "Soldiers", "Children" });
    }
}
```

Calls before OnEnable/host creation retain validated state. No Refresh, manager, camera or texture setup is needed. The host privately creates UIDocument, PanelSettings and RenderTexture. Resolution Scale defaults to 1; 2 doubles effective pixel dimensions. Textures resize only when projected dimensions change, accounting for CanvasScaler, parent scale and event camera projection.

Supply an EventSystem and a matching UI input module (the galleries use StandaloneInputModule). Interaction uses only accepted uGUI pointer events. RectMask2D/Mask, CanvasGroup raycast blocking and covering windows control input normally. Disabling Interactive disables the output raycast target; customer graphics keep their own raycast settings. Tooltip content stays inside the output texture.

Generated child references are serialized and remap on duplication. Do not rename a child to claim ownership or reuse owned children for unrelated content. Disable/re-enable releases and recreates only runtime resources. Removing the chart removes its owned visuals, leaving the customer panel intact.

Charts created from the Hierarchy menu start with Minimal Dark. SimpleChartSetter also supports the native UI Toolkit dashboard: on a UIDocument object, the Inspector exposes UXML Chart Name instead of requiring a Canvas chart. Canvas users do not need this setting.

