using System;
using UnityEngine;

namespace Phoenix3D.Charts.Examples
{
    /// <summary>Demo-only optional feature bridge. Paid examples register support; Free has no paid dependency.</summary>
    public static class DemoRenderStyles
    {
        public const string StoreUrl = "https://assetstore.unity.com/packages/slug/414578";
        public static readonly string[] Names = { "Flat", "Depth", "Extruded" };
        public interface ISession : IDisposable { void Apply(int index); }
        public static Func<GameObject, ISession> CanvasFactory { get; set; }
        public static Func<ChartElement[], ISession> NativeFactory { get; set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { CanvasFactory = null; NativeFactory = null; }
    }
}
