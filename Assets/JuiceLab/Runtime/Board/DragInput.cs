using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace JuiceLab
{
    /// <summary>
    /// Reads the finger or the mouse (new Input System) and reports it in world units: pressed, dragged, released.
    /// A press that starts on a UI button is left to the button.
    /// </summary>
    public class DragInput : MonoBehaviour
    {
        [SerializeField] Camera view;

        readonly List<RaycastResult> hits = new List<RaycastResult>();
        bool down;

        public event Action<Vector2> Pressed;
        public event Action<Vector2> Dragged;
        public event Action<Vector2> Released;

        void Update()
        {
            Pointer pointer = Pointer.current;
            if (pointer == null || view == null) return;

            Vector2 screen = pointer.position.ReadValue();
            Vector2 world = view.ScreenToWorldPoint(screen);

            if (pointer.press.wasPressedThisFrame)
            {
                if (OverUi(screen)) return;
                down = true;
                Pressed?.Invoke(world);
            }
            else if (down && pointer.press.isPressed)
            {
                Dragged?.Invoke(world);
            }

            if (down && pointer.press.wasReleasedThisFrame)
            {
                down = false;
                Released?.Invoke(world);
            }
        }

        bool OverUi(Vector2 screen)
        {
            EventSystem events = EventSystem.current;
            if (events == null) return false;
            hits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = screen }, hits);
            return hits.Count > 0;
        }
    }
}
