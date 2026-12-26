using UnityEngine;
using Screen = UnityEngine.Device.Screen; // the phone picked in the Simulator, not the Editor panel

namespace JuiceLab
{
    /// <summary>
    /// Fits this RectTransform to the screen's safe area (clear of notches and rounded corners), in Play and while
    /// editing. Put what must never be cropped inside it.
    /// </summary>
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(RectTransform))]
    public class SafeArea : MonoBehaviour
    {
        Rect applied;
        DrivenRectTransformTracker driven;

        /// <summary>The safe area as a share of the screen: 0 to 1 on each side.</summary>
        public static Rect Share
        {
            get
            {
                var screen = new Vector2(Screen.width, Screen.height);
                if (screen.x <= 0f || screen.y <= 0f) return new Rect(0f, 0f, 1f, 1f);
                Rect safe = Screen.safeArea;
                return new Rect(safe.position / screen, safe.size / screen);
            }
        }

        void OnEnable()
        {
            Canvas.preWillRenderCanvases += Follow;
            Apply();
        }

        void OnDisable()
        {
            Canvas.preWillRenderCanvases -= Follow;
            driven.Clear();
        }

        void Follow()
        {
            if (Share != applied) Apply();
        }

        void Apply()
        {
            applied = Share;
            var rect = (RectTransform)transform;
            driven.Clear();
            driven.Add(this, rect, DrivenTransformProperties.All);
            rect.anchorMin = applied.min;
            rect.anchorMax = applied.max;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
        }
    }
}
