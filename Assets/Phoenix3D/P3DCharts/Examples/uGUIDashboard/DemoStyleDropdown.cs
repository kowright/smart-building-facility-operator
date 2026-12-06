using System.Linq;
using UnityEngine;

namespace Phoenix3D.Charts.Examples
{
    [RequireComponent(typeof(UnityEngine.UI.Dropdown))]
    public sealed class DemoStyleDropdown : MonoBehaviour
    {
        UnityEngine.UI.Dropdown dropdown;
        DemoRenderStyles.ISession session;
        GameObject message;
        int selected;
        void OnEnable()
        {
            dropdown = GetComponent<UnityEngine.UI.Dropdown>();
            dropdown.ClearOptions(); dropdown.AddOptions(DemoRenderStyles.Names.ToList());
            selected = 0; dropdown.SetValueWithoutNotify(selected);
            dropdown.onValueChanged.AddListener(Choose);
        }
        void OnDisable()
        {
            dropdown.onValueChanged.RemoveListener(Choose);
            session?.Dispose(); session = null; CloseMessage();
        }
        void Choose(int index)
        {
            if (index < 0 || index >= DemoRenderStyles.Names.Length) return;
            if (session == null && index != 0)
                session = DemoRenderStyles.CanvasFactory?.Invoke(GetComponentInParent<P3DChartThemeGroup>().gameObject);
            if (index == 0 || session != null) { session?.Apply(index); selected = index; CloseMessage(); }
            else { dropdown.SetValueWithoutNotify(selected); dropdown.RefreshShownValue(); ShowMessage(); }
        }
        void CloseMessage() { if (message != null) Destroy(message); message = null; }
        void ShowMessage()
        {
            if (message != null) return;
            var canvas = GetComponentInParent<Canvas>();
            message = new GameObject("Plus plan message", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            message.transform.SetParent(canvas.transform, false);
            var overlay = (RectTransform)message.transform; overlay.anchorMin = Vector2.zero; overlay.anchorMax = Vector2.one; overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            message.GetComponent<UnityEngine.UI.Image>().color = new Color(0, 0, 0, .65f);
            var panel = Box("Dialog", overlay, new Vector2(0,0), new Vector2(470,230));
            panel.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(.07f,.10f,.15f);
            Text("Available in Plus", panel, new Vector2(0,75), new Vector2(420,36), 25);
            Text("Depth and Extruded styles are only available in the Plus plan.", panel, new Vector2(0,20), new Vector2(410,65), 19);
            Button("View Plus plan", panel, new Vector2(-105,-70), () => Application.OpenURL(DemoRenderStyles.StoreUrl));
            Button("Close", panel, new Vector2(110,-70), CloseMessage);
        }
        static RectTransform Box(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f,.5f); r.anchoredPosition = position; r.sizeDelta = size; return r;
        }
        void Text(string text, Transform parent, Vector2 position, Vector2 size, int fontSize)
        {
            var label = Box(text, parent, position, size).gameObject.AddComponent<UnityEngine.UI.Text>();
            label.text = text; label.font = dropdown.captionText.font; label.fontSize = fontSize; label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
        }
        void Button(string text, Transform parent, Vector2 position, UnityEngine.Events.UnityAction click)
        {
            var r = Box(text, parent, position, new Vector2(195,42));
            var image = r.gameObject.AddComponent<UnityEngine.UI.Image>(); image.color = new Color(.15f,.25f,.37f);
            var button = r.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image; button.onClick.AddListener(click);
            Text(text, r, Vector2.zero, new Vector2(185,40), 18);
        }
    }
}
