using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// Sizes the camera so the play area (in world units) always fits inside the safe area, upright or sideways.
    /// The board and the chest are world sprites, so this is their version of a safe-area canvas.
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public class CameraFit : MonoBehaviour
    {
        [Tooltip("The play area that must stay visible, in world units, centred on the world origin.")]
        [SerializeField] Vector2 playArea = new Vector2(6.4f, 11.2f);

        Camera fitted;

        /// <summary>The camera's resting place: the play area centred in the safe area.</summary>
        public Vector3 RestPosition { get; private set; }

        /// <summary>Added to the resting place every frame. Screen shake writes it; nothing else moves the camera.</summary>
        public Vector2 ShakeOffset { get; set; }

        void OnEnable() => Fit();

        void LateUpdate() => Fit();

        void Fit()
        {
            if (fitted == null) fitted = GetComponent<Camera>();
            Rect safe = SafeArea.Share;
            float screenAspect = fitted.aspect; // the screen's shape, or the render texture's when a screenshot is taken
            float safeAspect = screenAspect * safe.width / Mathf.Max(0.01f, safe.height);

            // Half the height the safe area must show, then grown so the whole screen shows a little more around it.
            float safeHalfHeight = Mathf.Max(playArea.y * 0.5f, playArea.x * 0.5f / Mathf.Max(0.01f, safeAspect));
            float halfHeight = safeHalfHeight / Mathf.Max(0.01f, safe.height);
            fitted.orthographic = true;
            fitted.orthographicSize = halfHeight;

            // Move the camera so the centre of the safe area looks at the world origin.
            float halfWidth = halfHeight * screenAspect;
            Vector2 safeCentre = safe.center - new Vector2(0.5f, 0.5f);
            RestPosition = new Vector3(-safeCentre.x * 2f * halfWidth, -safeCentre.y * 2f * halfHeight, transform.position.z);
            transform.position = RestPosition + (Vector3)ShakeOffset;
        }
    }
}
