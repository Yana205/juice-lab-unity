using System;
using JuiceLab.Core;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// Draws the merge board and animates what the rules decided: slide, swap, merge, spawn, deliver.
    /// It never decides anything itself; GameManager passes it the outcome of each move.
    /// </summary>
    public class BoardView : MonoBehaviour
    {
        const float ItemFill = 0.86f;   // an item's size as a share of its cell
        const float CellFill = 0.94f;   // a cell's picture as a share of its cell, so a gap shows between cells
        const float FramePadding = 0.3f;

        [SerializeField] ArtTheme theme;
        [SerializeField] GameRules rules;
        [SerializeField] FeelSettings feel;
        [SerializeField] ItemView itemPrefab;
        [SerializeField] SpriteRenderer cellPrefab;
        [SerializeField] SpriteRenderer boardFrame;

        ItemView[] views;
        Pool<ItemView> pool;
        int width, height;

        float Cell => rules.cellSize;
        float ItemSize => Cell * ItemFill;
        FeelValues Feel => feel.Values;

        /// <summary>Makes the cells and the items of a fresh board.</summary>
        public void Build(MergeBoard board)
        {
            width = board.Width;
            height = board.Height;
            views = new ItemView[board.CellCount];
            pool = new Pool<ItemView>(itemPrefab, transform);

            if (boardFrame != null)
            {
                boardFrame.drawMode = SpriteDrawMode.Sliced;
                boardFrame.size = new Vector2(width * Cell + FramePadding, height * Cell + FramePadding);
                boardFrame.sortingOrder = SortOrder.BoardFrame;
            }
            for (int i = 0; i < board.CellCount; i++)
            {
                SpriteRenderer cell = Instantiate(cellPrefab, transform);
                cell.name = cellPrefab.name;
                cell.transform.position = CellPosition(i);
                cell.transform.localScale = Vector3.one * (Cell * CellFill);
                cell.sortingOrder = SortOrder.Cell;
                if (board[i] != MergeBoard.Empty) Place(i, board[i]);
            }
        }

        public Vector3 CellPosition(int index)
        {
            int x = index % width, y = index / width;
            Vector3 origin = transform.position;
            return new Vector3(origin.x + (x - (width - 1) * 0.5f) * Cell, origin.y + (y - (height - 1) * 0.5f) * Cell, origin.z);
        }

        /// <summary>The cell under a world point, or -1 outside the board.</summary>
        public int CellAt(Vector2 world)
        {
            Vector3 origin = transform.position;
            int x = Mathf.FloorToInt((world.x - origin.x) / Cell + width * 0.5f);
            int y = Mathf.FloorToInt((world.y - origin.y) / Cell + height * 0.5f);
            return x < 0 || y < 0 || x >= width || y >= height ? -1 : y * width + x;
        }

        public bool HasItem(int index) => index >= 0 && index < views.Length && views[index] != null;

        public void BeginDrag(int index)
        {
            ItemView item = views[index];
            item.Lift(true);
            item.transform.localScale = item.RestScale * (Feel.squashOn ? Feel.dragScale : 1f);
        }

        public void Drag(int index, Vector2 world)
        {
            if (HasItem(index)) views[index].transform.position = new Vector3(world.x, world.y, transform.position.z);
        }

        /// <summary>The dragged item goes back to its own cell.</summary>
        public void SnapBack(int index)
        {
            if (!HasItem(index)) return;
            Slide(views[index], CellPosition(index));
        }

        public void MoveItem(int from, int to)
        {
            views[to] = views[from];
            views[from] = null;
            Slide(views[to], CellPosition(to));
        }

        public void SwapItems(int from, int to)
        {
            (views[from], views[to]) = (views[to], views[from]);
            Slide(views[from], CellPosition(from));
            Slide(views[to], CellPosition(to));
        }

        /// <summary>The dragged item disappears into the other one, which becomes the next tier and pops.</summary>
        public void MergeItems(int from, int to, int tier)
        {
            pool.Return(views[from]);
            views[from] = null;
            ItemView merged = views[to];
            merged.Show(theme.Item(tier), tier, ItemSize);
            merged.transform.position = CellPosition(to);
            if (Feel.squashOn) Squash.Pop(merged, merged.transform, merged.RestScale, Feel.mergePop, Feel.mergePopMs / 1000f);
        }

        /// <summary>A new item pops into a cell.</summary>
        public void SpawnItem(int index, int tier)
        {
            if (HasItem(index)) pool.Return(views[index]);
            ItemView item = Place(index, tier);
            Vector3 rest = item.RestScale;
            item.transform.localScale = Vector3.zero;
            Tween.Run(item, Feel.itemSpawnMs / 1000f, Feel.squashOn ? Ease.OutBack : Ease.OutQuad,
                t => item.transform.localScale = rest * t);
        }

        public void RemoveItem(int index)
        {
            if (!HasItem(index)) return;
            pool.Return(views[index]);
            views[index] = null;
        }

        /// <summary>
        /// The item waits (so its merge pop can be seen), then flies to the order sign, shrinking, and is gone.
        /// It leaves its cell at once, so the cell is free for the next move while it waits.
        /// </summary>
        public void DeliverItem(int index, Vector3 to, float waitSeconds, Action leaving, Action arrived)
        {
            if (!HasItem(index))
            {
                arrived?.Invoke();
                return;
            }
            ItemView item = views[index];
            views[index] = null;
            item.Lift(true);
            Vector3 rest = item.RestScale;
            float lift = Feel.coinArcOn ? Feel.coinArcHeight * 0.5f : 0f;
            Tween.After(this, waitSeconds, () =>
            {
                leaving?.Invoke();
                Vector3 from = item.transform.position;
                Tween.Run(this, Feel.deliverMs / 1000f, Ease.InOutQuad,
                    t =>
                    {
                        JuiceMath.CoinArc(from.x, from.y, to.x, to.y, lift, t, out float x, out float y);
                        item.transform.position = new Vector3(x, y, from.z);
                        item.transform.localScale = rest * Mathf.Lerp(1f, 0.45f, t);
                    },
                    () =>
                    {
                        pool.Return(item);
                        arrived?.Invoke();
                    });
            });
        }

        ItemView Place(int index, int tier)
        {
            ItemView item = pool.Take();
            item.Show(theme.Item(tier), tier, ItemSize);
            item.transform.position = CellPosition(index);
            views[index] = item;
            return item;
        }

        void Slide(ItemView item, Vector3 to)
        {
            item.Lift(false);
            item.transform.localScale = item.RestScale;
            Vector3 from = item.transform.position;
            Tween.Run(item, Feel.itemMoveMs / 1000f, Ease.OutCubic, t => item.transform.position = Vector3.LerpUnclamped(from, to, t));
        }
    }
}
