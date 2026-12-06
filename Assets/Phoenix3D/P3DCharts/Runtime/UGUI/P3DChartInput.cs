using UnityEngine;
using UnityEngine.EventSystems;

namespace Phoenix3D.Charts
{
    /// <summary>Receives only accepted uGUI raycasts; masking, CanvasGroups and covering UI remain authoritative.</summary>
    [AddComponentMenu("")]
    public sealed class P3DChartInput : MonoBehaviour, IPointerMoveHandler, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
    {
        [SerializeField, HideInInspector] P3DChartUGUI owner;
        public void Bind(P3DChartUGUI chart) => owner = chart;
        public void OnPointerMove(PointerEventData e) => Forward(e, false);
        public void OnPointerEnter(PointerEventData e) => Forward(e, false);
        public void OnPointerExit(PointerEventData e) => owner?.RuntimeChart?.ClearHover();
        public void OnPointerClick(PointerEventData e) { if (e.button == PointerEventData.InputButton.Left) Forward(e, true); }
        void OnDisable() => owner?.RuntimeChart?.ClearHover();
        void Forward(PointerEventData e)
        { Forward(e, false); }
        void Forward(PointerEventData e, bool click)
        {
            if (owner == null || owner.RuntimeChart == null || !owner.AcceptsInput()) return;
            var rect = (RectTransform)transform;
            if (rect.rect.width > 0 && rect.rect.height > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position, e.enterEventCamera, out var local))
                owner.RuntimeChart.HandlePointer(new Vector2(
                    (local.x - rect.rect.xMin) / rect.rect.width * owner.RuntimeChart.layout.width,
                    (rect.rect.yMax - local.y) / rect.rect.height * owner.RuntimeChart.layout.height), click);
        }
    }
}
