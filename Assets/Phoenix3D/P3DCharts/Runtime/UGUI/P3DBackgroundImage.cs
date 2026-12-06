using UnityEngine;
using UnityEngine.UI;

namespace Phoenix3D.Charts
{
    /// <summary>Image-compatible cover sizing, with standard Image slicing and fit support.</summary>
    [AddComponentMenu("")]
    public sealed class P3DBackgroundImage : Image
    {
        [SerializeField, HideInInspector] bool cover;
        [SerializeField, HideInInspector] Texture2D frameTexture;
        [SerializeField, HideInInspector] Vector4 frameBorder;
        [SerializeField, HideInInspector] float frameScale = 1;
        public float FrameScale { get => frameScale; set { frameScale = Mathf.Max(.01f, value); SetVerticesDirty(); } }
        /// <summary>Texture frame rendered directly, so editor previews never serialize temporary Sprite objects.</summary>
        public Texture2D FrameTexture { get => frameTexture; set { if (frameTexture != value) { frameTexture = value; SetAllDirty(); } } }
        /// <summary>Frame border pixels in left/top/right/bottom order.</summary>
        public Vector4 FrameBorder { get => frameBorder; set { if (frameBorder != value) { frameBorder = value; SetVerticesDirty(); } } }
        public override Texture mainTexture => frameTexture != null && sprite == null ? frameTexture : base.mainTexture;
        public bool Cover { get => cover; set { if (cover != value) { cover = value; SetVerticesDirty(); } } }
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            if (frameTexture != null && sprite == null) { DrawTextureFrame(vh); return; }
            base.OnPopulateMesh(vh);
            if (!cover || sprite == null || type != Type.Simple) return;
            Rect rect = GetPixelAdjustedRect(); if (rect.width <= 0 || rect.height <= 0) return;
            float aspect = sprite.rect.width / sprite.rect.height;
            float w = Mathf.Min(1, rect.width / rect.height / aspect), h = Mathf.Min(1, aspect / (rect.width / rect.height));
            Vector4 uv = UnityEngine.Sprites.DataUtility.GetOuterUV(sprite);
            var vertex = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                vertex.uv0.x = (uv.x + uv.z) * .5f + (vertex.uv0.x - (uv.x + uv.z) * .5f) * w;
                vertex.uv0.y = (uv.y + uv.w) * .5f + (vertex.uv0.y - (uv.y + uv.w) * .5f) * h;
                vh.SetUIVertex(vertex, i);
            }
        }
        void DrawTextureFrame(VertexHelper vh)
        {
            vh.Clear(); Rect rect = GetPixelAdjustedRect(); if (rect.width <= 0 || rect.height <= 0) return;
            float left = Mathf.Max(0, frameBorder.x), top = Mathf.Max(0, frameBorder.y), right = Mathf.Max(0, frameBorder.z), bottom = Mathf.Max(0, frameBorder.w);
            float sourceX = Mathf.Min(1, frameTexture.width / Mathf.Max(1, left + right));
            float sourceY = Mathf.Min(1, frameTexture.height / Mathf.Max(1, top + bottom));
            left *= sourceX; right *= sourceX; top *= sourceY; bottom *= sourceY;
            float scaleX = Mathf.Min(frameScale, rect.width / Mathf.Max(1, left + right)), scaleY = Mathf.Min(frameScale, rect.height / Mathf.Max(1, top + bottom));
            var x = new Vector4(rect.xMin, rect.xMin + left * scaleX, rect.xMax - right * scaleX, rect.xMax);
            var y = new Vector4(rect.yMin, rect.yMin + bottom * scaleY, rect.yMax - top * scaleY, rect.yMax);
            var u = new Vector4(0, left / frameTexture.width, 1 - right / frameTexture.width, 1);
            var v = new Vector4(0, bottom / frameTexture.height, 1 - top / frameTexture.height, 1);
            for (int row = 0; row < 4; row++) for (int col = 0; col < 4; col++)
                vh.AddVert(new Vector3(x[col], y[row], 0), color, new Vector2(u[col], v[row]));
            for (int row = 0; row < 3; row++) for (int col = 0; col < 3; col++)
            {
                if (!fillCenter && row == 1 && col == 1) continue;
                int index = row * 4 + col;
                vh.AddTriangle(index, index + 4, index + 5); vh.AddTriangle(index + 5, index + 1, index);
            }
        }
    }
}
