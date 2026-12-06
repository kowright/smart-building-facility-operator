using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Phoenix3D.Charts.Editor
{
    internal static class ChartCreationMenu
    {
        [MenuItem("GameObject/UI/Phoenix3D Chart", false, 2030)]
        static void Create(MenuCommand command)
        {
            var parent = command.context as GameObject ?? Selection.activeGameObject;
            if (parent == null || parent.GetComponentInParent<Canvas>() == null)
            {
                EditorApplication.ExecuteMenuItem("GameObject/UI/Canvas");
                parent = Selection.activeGameObject;
                if (parent == null || parent.GetComponent<Canvas>() == null) return;
            }
            var go = new GameObject("Phoenix3D Chart", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create Phoenix3D Chart");
            GameObjectUtility.SetParentAndAlign(go, parent);
            ((RectTransform)go.transform).sizeDelta = new Vector2(400, 300);
            var chart = Undo.AddComponent<P3DChartUGUI>(go);
            chart.Theme = AssetDatabase.LoadAssetAtPath<ChartTheme>("Assets/Phoenix3D/P3DCharts/Themes/MinimalDark/MinimalDark.asset");
            Selection.activeGameObject = go;
        }
    }
    /// <summary>One Inspector owner. Extensions may append optional sections without replacing it.</summary>
    [CustomEditor(typeof(P3DChartUGUI)), CanEditMultipleObjects]
    public sealed class ChartInspector : UnityEditor.Editor
    {
        public static event Action<VisualElement, SerializedObject> ExtendInspector;
        public override VisualElement CreateInspectorGUI()
        {
            var root = new VisualElement();
            root.Add(new HelpBox("The same UI Toolkit renderer previews the complete chart in Edit and Play mode. Simple Chart Setter supplies Inspector data. Theme controls appearance. Use None for a transparent background, or duplicate a theme to customize it.", HelpBoxMessageType.Info));
            var error = new HelpBox("", HelpBoxMessageType.Error); root.Add(error);
            error.schedule.Execute(() =>
            {
                string text = "";
                foreach (P3DChartUGUI chart in targets)
                {
                    try { chart.XRange.Validate(); chart.YRange.Validate(); ChartData.ValidateKind(chart.Kind, chart.Data.Series); }
                    catch (ArgumentException e) { text = e.Message; break; }
                }
                error.text = text; error.style.display = text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }).Every(250);
            var property = serializedObject.GetIterator(); bool children = true;
            while (property.NextVisible(children))
            {
                children = false;
                if (property.name == "m_Script") continue;
                root.Add(new PropertyField(property.Copy()) { tooltip = property.tooltip });
            }
            ExtendInspector?.Invoke(root, serializedObject);
            root.TrackSerializedObjectValue(serializedObject, _ =>
            {
                foreach (var obj in targets) ChartPreview.Queue((P3DChartUGUI)obj);
            });
            return root;
        }
    }
    /// <summary>Same registry dropdown in component Inspectors and generated UXML property drawers.</summary>
    [CustomPropertyDrawer(typeof(ChartKindAttribute))]
    public sealed class ChartKindDrawer : PropertyDrawer
    {
        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var ids = ChartRegistry.Kinds.Select(k => k.Id).ToList();
            if (!ids.Contains(property.stringValue)) ids.Add(property.stringValue);
            var field = new DropdownField(property.displayName, ids, property.stringValue);
            field.tooltip = property.tooltip;
            field.formatListItemCallback = id => ChartRegistry.TryGet(id, out var d) ? d.DisplayName : id + " (unavailable)";
            field.formatSelectedValueCallback = field.formatListItemCallback;
            field.RegisterValueChangedCallback(e => { property.serializedObject.Update(); property.stringValue = e.newValue; property.serializedObject.ApplyModifiedProperties(); });
            field.TrackPropertyValue(property, p => field.SetValueWithoutNotify(p.stringValue));
            return field;
        }
    }
    [InitializeOnLoad]
    internal static class ChartPreview
    {
        static readonly Dictionary<P3DChartUGUI, bool> pending = new Dictionary<P3DChartUGUI, bool>();
        static double nextPreview;
        static ChartPreview()
        {
            P3DChartUGUI.EditorPreviewRequested += Queue;
            Undo.undoRedoPerformed += RebuildAll;
            EditorApplication.delayCall += RebuildAll;
            EditorApplication.projectChanged += RebuildAll;
            Undo.postprocessModifications += modifications =>
            {
                if (modifications.Any(m => m.currentValue.target is ChartTheme || m.currentValue.target is ChartPalette)) RebuildAll();
                return modifications;
            };
            EditorApplication.update += Tick;
            AssemblyReloadEvents.beforeAssemblyReload += ReleaseAll;
            EditorApplication.playModeStateChanged += _ => ReleaseAll();
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += (_, __) => ReleaseAll();
            UnityEditor.SceneManagement.PrefabStage.prefabSaving += _ => ReleaseAll();
        }
        static void ReleaseAll()
        {
            foreach (var chart in Resources.FindObjectsOfTypeAll<P3DChartUGUI>())
                if (!EditorUtility.IsPersistent(chart)) chart.ReleasePreview();
        }
        static void Tick()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.timeSinceStartup < nextPreview) return;
            nextPreview = EditorApplication.timeSinceStartup + .1;
            bool any = false;
            foreach (var chart in Resources.FindObjectsOfTypeAll<P3DChartUGUI>())
                if (!EditorUtility.IsPersistent(chart) && chart.gameObject.scene.IsValid() && chart.isActiveAndEnabled)
                { chart.RefreshVisuals(); any = true; }
            if (any) { EditorApplication.QueuePlayerLoopUpdate(); SceneView.RepaintAll(); }
        }
        static void RebuildAll()
        {
            foreach (var chart in Resources.FindObjectsOfTypeAll<P3DChartUGUI>())
                if (!EditorUtility.IsPersistent(chart) && chart.gameObject.scene.IsValid()) Queue(chart, false);
        }
        internal static void Queue(P3DChartUGUI chart) => Queue(chart, true);
        static void Queue(P3DChartUGUI chart, bool recordCreation)
        {
            if (chart == null || Application.IsPlaying(chart.gameObject) || EditorUtility.IsPersistent(chart)) return;
            if (pending.Count == 0) EditorApplication.delayCall += Flush;
            if (pending.TryGetValue(chart, out bool previous)) pending[chart] = previous && recordCreation;
            else pending.Add(chart, recordCreation);
        }
        static void Flush()
        {
            var copy = pending.ToArray(); pending.Clear();
            foreach (var entry in copy)
            {
                var chart = entry.Key;
                if (chart == null || !chart.isActiveAndEnabled || Application.IsPlaying(chart.gameObject)) continue;
                // Existing visuals are derived state. Recording them during Undo would destroy the Redo history.
                bool created = false;
                chart.SyncVisuals(entry.Value ? go =>
                {
                    created = true;
                    Undo.RegisterCreatedObjectUndo(go, "Create Chart Visual");
                    Undo.RecordObject(chart, "Assign Chart Visual");
                } : (Action<GameObject>)null);
                if (created) PrefabUtility.RecordPrefabInstancePropertyModifications(chart);
            }
        }
    }
}
