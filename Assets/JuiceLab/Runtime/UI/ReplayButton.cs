using System;
using UnityEngine;
using UnityEngine.UI;

namespace JuiceLab
{
    /// <summary>The button that plays the reward again, so it can be watched without playing up to it.</summary>
    [RequireComponent(typeof(Button))]
    public class ReplayButton : MonoBehaviour
    {
        public event Action Clicked;

        void Awake() => GetComponent<Button>().onClick.AddListener(() => Clicked?.Invoke());
    }
}
