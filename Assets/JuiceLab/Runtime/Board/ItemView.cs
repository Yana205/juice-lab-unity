using UnityEngine;

namespace JuiceLab
{
    /// <summary>One item on the board: a sprite and its tier. The board moves it; it holds no rules.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class ItemView : MonoBehaviour
    {
        SpriteRenderer picture;

        public int Tier { get; private set; }

        /// <summary>The item's size when nothing is animating it.</summary>
        public Vector3 RestScale { get; private set; } = Vector3.one;

        SpriteRenderer Picture => picture != null ? picture : picture = GetComponent<SpriteRenderer>();

        public void Show(Sprite sprite, int tier, float size)
        {
            Tier = tier;
            Picture.sprite = sprite;
            Picture.color = Color.white;
            Picture.sortingOrder = SortOrder.Item;
            RestScale = Vector3.one * size;
            transform.localScale = RestScale;
            transform.localRotation = Quaternion.identity;
        }

        public void Lift(bool lifted) => Picture.sortingOrder = lifted ? SortOrder.DraggedItem : SortOrder.Item;
    }
}
