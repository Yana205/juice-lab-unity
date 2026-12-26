using JuiceLab.Core;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>The numbers of the small merge loop around the reward: board size, tiers, orders, coins.</summary>
    [CreateAssetMenu(menuName = "Juice Lab/Game Rules", fileName = "GameRules")]
    public class GameRules : ScriptableObject
    {
        [Range(2, 6)] public int width = 4;
        [Range(2, 6)] public int height = 4;
        [Tooltip("The highest tier an item can reach. The Art Theme needs one sprite per tier.")]
        [Range(2, 8)] public int maxTier = 5;
        [Tooltip("Items on the board at the start.")]
        [Range(2, 36)] public int startItems = 8;
        [Tooltip("The tiers of the items at the start, used in a loop.")]
        public int[] startTiers = { 1, 1, 1, 1, 2, 1, 2, 3 };
        [Tooltip("Coins for a tier 1 item. Each tier doubles it.")]
        [Min(1)] public int baseCoins = 10;
        [Tooltip("The orders, in a loop. X is the tier asked for, Y is how many.")]
        public Vector2Int[] orders =
        {
            new Vector2Int(2, 1), new Vector2Int(3, 1), new Vector2Int(2, 3), new Vector2Int(4, 1), new Vector2Int(3, 2),
        };
        [Tooltip("The same seed gives the same board every time. 0 picks a new board each run.")]
        public int seed = 7;
        [Tooltip("Size of one cell, in world units.")]
        [Range(0.5f, 2f)] public float cellSize = 1.3f;

        public SessionRules ToRules()
        {
            var flat = new int[orders.Length * 2];
            for (int i = 0; i < orders.Length; i++)
            {
                flat[i * 2] = orders[i].x;
                flat[i * 2 + 1] = orders[i].y;
            }
            return new SessionRules { Width = width, Height = height, MaxTier = maxTier, StartItems = startItems, StartTiers = startTiers, BaseCoins = baseCoins, Orders = flat };
        }
    }
}
