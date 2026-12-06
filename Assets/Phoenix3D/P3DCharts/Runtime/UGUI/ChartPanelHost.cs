using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Phoenix3D.Charts
{
    /// <summary>Unity 6000.0 host adapter. Owns its panel, UIDocument and offscreen texture.</summary>
    internal sealed class ChartPanelHost : IDisposable
    {
        readonly GameObject host;
        readonly PanelSettings settings;
        readonly UIDocument document;
        public ChartElement Chart { get; }
        public RenderTexture Texture { get; private set; }
        int width, height;
        public ChartPanelHost(Transform parent, ChartData data)
        {
            host = new GameObject("P3D Chart Runtime Panel") { hideFlags = HideFlags.HideAndDontSave };
            host.SetActive(false); host.transform.SetParent(parent, false);
            var template = Resources.Load<PanelSettings>("P3DCharts/OffscreenPanel");
            if (template == null) throw new InvalidOperationException("P3D Charts: missing OffscreenPanel resource. Reimport your complete P3D Charts package.");
            settings = UnityEngine.Object.Instantiate(template); settings.hideFlags = HideFlags.HideAndDontSave;
            settings.scaleMode = PanelScaleMode.ConstantPixelSize;
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("P3DCharts/ChartTheme");
            settings.clearColor = true; settings.colorClearValue = Color.clear;
            settings.SetScreenToPanelSpaceFunction(_ => new Vector2(float.NaN, float.NaN));
            document = host.AddComponent<UIDocument>(); document.panelSettings = settings;
            // Assign a target before activation so this private panel never draws to the display.
            Resize(1, 1, 1, 1);
            host.SetActive(true);
            Chart = new ChartElement(data);
            document.rootVisualElement.Add(Chart);
            document.rootVisualElement.pickingMode = PickingMode.Ignore;
        }
        public bool Resize(int pixelsX, int pixelsY, float logicalWidth, float logicalHeight)
        {
            bool changed = width != pixelsX || height != pixelsY;
            if (changed)
            {
                settings.targetTexture = null;
                if (Texture != null) { Texture.Release(); DestroyOwned(Texture); }
                width = pixelsX; height = pixelsY;
                Texture = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32) { name = "P3D Chart Output", hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Bilinear };
                Texture.Create(); settings.targetTexture = Texture;
            }
            settings.scale = pixelsX / Mathf.Max(1, logicalWidth);
            if (document != null && document.rootVisualElement != null)
            {
                document.rootVisualElement.style.width = logicalWidth;
                document.rootVisualElement.style.height = pixelsY / settings.scale;
                document.rootVisualElement.style.flexGrow = 0;
                document.rootVisualElement.style.flexShrink = 0;
            }
            return changed;
        }
        static void DestroyOwned(UnityEngine.Object obj) { if (Application.isPlaying) UnityEngine.Object.Destroy(obj); else UnityEngine.Object.DestroyImmediate(obj); }
        public void Dispose()
        {
            Chart?.ClearHover();
            host.SetActive(false);
            settings.targetTexture = null;
            if (Texture != null) { Texture.Release(); DestroyOwned(Texture); }
            DestroyOwned(host); DestroyOwned(settings);
        }
    }
}
