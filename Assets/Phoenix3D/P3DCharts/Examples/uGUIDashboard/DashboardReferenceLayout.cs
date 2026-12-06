using UnityEngine;

namespace Phoenix3D.Charts.Examples
{
    [ExecuteAlways, RequireComponent(typeof(RectTransform))]
    public sealed class DashboardReferenceLayout : MonoBehaviour
    {
        [Tooltip("Design size used to scale the sample dashboard uniformly within its parent.")]
        public Vector2 ReferenceSize = new Vector2(1536, 1024);
        void Update()
        {
            var rect = (RectTransform)transform;
            if (!(rect.parent is RectTransform parent)) return;
            float scale = Mathf.Min(parent.rect.width / Mathf.Max(1, ReferenceSize.x), parent.rect.height / Mathf.Max(1, ReferenceSize.y));
            rect.sizeDelta = ReferenceSize; rect.localScale = Vector3.one * Mathf.Max(.01f, scale);
        }
    }
}
