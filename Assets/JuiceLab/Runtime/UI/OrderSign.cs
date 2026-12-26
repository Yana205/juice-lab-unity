using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JuiceLab
{
    /// <summary>The order at the top: which item the customer wants, how many are delivered, and a bar that fills.</summary>
    public class OrderSign : MonoBehaviour
    {
        [SerializeField] FeelSettings feel;
        [SerializeField] Image orderIcon;
        [SerializeField] TMP_Text orderNumber;
        [SerializeField] Image orderBarFill;

        Coroutine punching;

        /// <summary>Where a delivered item should fly to, in world units.</summary>
        public Vector3 IconPosition => orderIcon.transform.position;

        public void Show(Sprite item, int delivered, int count)
        {
            orderIcon.sprite = item;
            orderNumber.SetText("{0}/{1}", delivered, count);
            orderBarFill.fillAmount = count > 0 ? Mathf.Clamp01((float)delivered / count) : 0f;
        }

        /// <summary>The icon jumps: an item was delivered, or a new order came in.</summary>
        public void Punch()
        {
            FeelValues v = feel.Values;
            if (!v.squashOn) return;
            if (punching != null) StopCoroutine(punching);
            punching = Squash.Pop(this, orderIcon.transform, Vector3.one, v.walletPunch, v.mergePopMs / 1000f);
        }
    }
}
