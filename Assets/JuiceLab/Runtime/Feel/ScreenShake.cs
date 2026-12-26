using JuiceLab.Core;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// Shakes the camera: hard at the start, soft at the end. It only writes an offset into CameraFit, which owns the
    /// camera's position, so a shake can never leave the camera in the wrong place.
    /// </summary>
    public class ScreenShake : MonoBehaviour
    {
        [SerializeField] FeelSettings feel;
        [SerializeField] CameraFit cameraFit;

        float elapsed, seconds, strength;

        /// <summary>Starts a shake. Strength 1 is the full amplitude from the Feel Settings.</summary>
        public void Shake(float strength01, float forSeconds)
        {
            if (!feel.Values.shakeOn || forSeconds <= 0f) return;
            strength = strength01;
            seconds = forSeconds;
            elapsed = 0f;
        }

        void Update()
        {
            if (cameraFit == null) return;
            if (seconds <= 0f)
            {
                cameraFit.ShakeOffset = Vector2.zero;
                return;
            }
            elapsed += Time.unscaledDeltaTime; // a shake keeps moving through a hit stop
            FeelValues v = feel.Values;
            JuiceMath.Shake(v.shakeAmplitude * strength, v.shakeFrequency, seconds, elapsed / seconds, out float x, out float y);
            cameraFit.ShakeOffset = new Vector2(x, y);
            if (elapsed >= seconds) seconds = 0f;
        }
    }
}
