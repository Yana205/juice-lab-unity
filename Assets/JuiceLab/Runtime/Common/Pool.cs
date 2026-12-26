using System.Collections.Generic;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>Reuses objects instead of making and destroying them, so a burst of coins costs no garbage.</summary>
    public sealed class Pool<T> where T : Component
    {
        readonly T prefab;
        readonly Transform parent;
        readonly Stack<T> idle = new Stack<T>();

        public int Made { get; private set; }

        public Pool(T prefab, Transform parent, int warm = 0)
        {
            this.prefab = prefab;
            this.parent = parent;
            for (int i = 0; i < warm; i++) Return(Make());
        }

        public T Take()
        {
            T item = idle.Count > 0 ? idle.Pop() : Make();
            item.gameObject.SetActive(true);
            return item;
        }

        public void Return(T item)
        {
            if (item == null) return;
            item.gameObject.SetActive(false);
            idle.Push(item);
        }

        T Make()
        {
            Made++;
            T item = Object.Instantiate(prefab, parent);
            item.name = prefab.name;
            return item;
        }
    }
}
