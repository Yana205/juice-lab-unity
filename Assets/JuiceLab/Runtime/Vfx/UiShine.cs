using UnityEngine;
using UnityEngine.UI;

namespace JuiceLab
{
    /// <summary>
    /// The shine sweep for a UI Image. A UI Image cannot take a MaterialPropertyBlock, so the shine's position is
    /// written into the second UV channel of the Image's mesh. Every shining Image shares one material and still batches.
    /// </summary>
    [RequireComponent(typeof(Graphic))]
    public class UiShine : BaseMeshEffect
    {
        [Tooltip("0 is before the Image, 1 is after it; the band crosses the Image in between.")]
        [Range(0f, 1f)] [SerializeField] float position;
        [Tooltip("How much the band leans.")]
        [Range(-1f, 1f)] [SerializeField] float slant = 0.5f;

        public float Position
        {
            get => position;
            set
            {
                position = Mathf.Clamp01(value);
                if (graphic != null) graphic.SetVerticesDirty();
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            // The canvas only sends extra UV channels to the shader when asked.
            Canvas canvas = graphic != null ? graphic.canvas : null;
            if (canvas != null) canvas.rootCanvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            Rect rect = graphic.rectTransform.rect;
            var vertex = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref vertex, i);
                float x = rect.width > 0f ? (vertex.position.x - rect.xMin) / rect.width : 0f;
                float y = rect.height > 0f ? (vertex.position.y - rect.yMin) / rect.height : 0f;
                float along = (x + y * slant) / (1f + Mathf.Abs(slant));
                vertex.uv1 = new Vector4(position, along, 0f, 0f);
                vh.SetUIVertex(vertex, i);
            }
        }
    }
}
