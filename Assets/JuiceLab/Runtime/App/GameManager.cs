using System;
using JuiceLab.Core;
using UnityEngine;

namespace JuiceLab
{
    /// <summary>
    /// Runs the scene. It owns the rules (a GameSession from Core), passes the player's drags to them, and tells
    /// the board, the signs and the RewardDirector what happened. It is the only script that knows all the others.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        [SerializeField] GameRules rules;
        [SerializeField] FeelSettings feel;
        [SerializeField] ArtTheme theme;
        [SerializeField] PerfBudget budget;
        [Header("The scene")]
        [SerializeField] BoardView board;
        [SerializeField] DragInput dragInput;
        [SerializeField] RewardDirector reward;
        [SerializeField] Particles particles;
        [SerializeField] AudioManager sound;
        [Header("The signs")]
        [SerializeField] CoinsSign coinsSign;
        [SerializeField] OrderSign orderSign;
        [SerializeField] TapSign tapSign;
        [SerializeField] ReplayButton replayButton;

        int dragging = -1;
        int lastPaid;
        bool replaying;

        public GameSession Session { get; private set; }
        public RewardDirector Reward => reward;
        public CoinsSign CoinsSign => coinsSign;
        public BoardView Board => board;

        FeelValues Feel => feel.Values;

        void Awake()
        {
#if !UNITY_WEBGL
            // A phone would otherwise run at its own default (often 30). The browser paces a web build itself.
            Application.targetFrameRate = budget.targetFps;
#endif
        }

        void Start()
        {
            Session = new GameSession(rules.ToRules(), rules.seed != 0 ? rules.seed : Environment.TickCount);
            board.Build(Session.Board);
            coinsSign.SetInstant(Session.Coins);
            ShowOrder();
            lastPaid = Session.Order.Coins;

            dragInput.Pressed += OnPressed;
            dragInput.Dragged += OnDragged;
            dragInput.Released += OnReleased;
            replayButton.Clicked += ReplayReward;

            reward.WalletPosition = () => coinsSign.IconPosition;
            reward.PromptChanged += tapSign.Show;
            reward.Opened += OnChestOpened;
            reward.CoinLanded += coinsSign.Punch;
            reward.CounterRequested += OnCounterRequested;
            reward.Finished += OnRewardFinished;
            reward.PreviewEnded += () => coinsSign.SetInstant(Session.Coins);
        }

        /// <summary>Drags the item in one cell onto another, as the player would. Returns what the rules did.</summary>
        public MoveOutcome TryMove(int from, int to)
        {
            MoveOutcome outcome = Session.Move(from, to);
            switch (outcome.Result)
            {
                case MoveResult.Rejected:
                    board.SnapBack(from);
                    break;
                case MoveResult.Moved:
                    board.MoveItem(from, to);
                    sound.Play(SoundId.Drop);
                    break;
                case MoveResult.Swapped:
                    board.SwapItems(from, to);
                    sound.Play(SoundId.Drop);
                    break;
                case MoveResult.Merged:
                    ShowMerge(outcome);
                    break;
            }
            return outcome;
        }

        /// <summary>Plays the reward again and pays the last reward again. This is a lab: watching it should be one tap away.</summary>
        public void ReplayReward()
        {
            if (reward.IsPlaying || Session.State != SessionState.Playing) return;
            replaying = true;
            reward.Play();
        }

        /// <summary>Taps the waiting chest. Returns true when it opened.</summary>
        public bool TapChest() => reward.Tap();

        void ShowMerge(MoveOutcome outcome)
        {
            board.MergeItems(outcome.From, outcome.To, outcome.MergedTier);
            Vector3 at = board.CellPosition(outcome.To);
            if (Feel.dustOn) particles.Burst(VfxKind.Dust, at, Feel.dustCount);
            // A higher tier sounds a little higher.
            sound.Play(SoundId.Merge, 1f + 0.08f * (outcome.MergedTier - 2));

            float pop = Feel.mergePopMs / 1000f, spawn = pop * 0.6f;
            if (outcome.Delivered)
            {
                bool completed = outcome.OrderCompleted;
                int delivered = Session.Delivered, count = Session.Order.Count;
                Sprite item = theme.Item(Session.Order.Tier);
                board.DeliverItem(outcome.To, orderSign.IconPosition, pop, () => sound.Play(SoundId.Deliver), () =>
                {
                    orderSign.Show(item, delivered, count);
                    orderSign.Punch();
                    if (completed) reward.Play();
                });
                spawn += pop;
            }

            foreach (int cell in outcome.Removed) board.RemoveItem(cell);
            foreach (int cell in outcome.Spawned)
            {
                int tier = Session.Board[cell];
                Tween.After(this, spawn, () => board.SpawnItem(cell, tier));
            }
        }

        void OnPressed(Vector2 world)
        {
            if (reward.IsPlaying)
            {
                reward.Tap();
                return;
            }
            int cell = board.CellAt(world);
            if (cell < 0 || !board.HasItem(cell) || Session.State != SessionState.Playing) return;
            dragging = cell;
            board.BeginDrag(cell);
            sound.Play(SoundId.Pick);
        }

        void OnDragged(Vector2 world)
        {
            if (dragging >= 0) board.Drag(dragging, world);
        }

        void OnReleased(Vector2 world)
        {
            if (dragging < 0) return;
            int from = dragging, to = board.CellAt(world);
            dragging = -1;
            if (to < 0 || to == from) board.SnapBack(from);
            else TryMove(from, to);
        }

        void OnChestOpened()
        {
            if (replaying) Session.Grant(lastPaid);
            else lastPaid = Session.ClaimReward();
        }

        void OnCounterRequested(float seconds)
        {
            // Playing one step alone from the Feel Tuner counts up a pretend reward, then goes back.
            int total = reward.IsPreviewing ? Session.Coins + lastPaid : Session.Coins;
            coinsSign.CountUp(total, seconds);
            coinsSign.Sweep(seconds);
        }

        void OnRewardFinished()
        {
            replaying = false;
            coinsSign.SetInstant(Session.Coins);
            ShowOrder();
            orderSign.Punch();
        }

        void ShowOrder() => orderSign.Show(theme.Item(Session.Order.Tier), Session.Delivered, Session.Order.Count);
    }
}
