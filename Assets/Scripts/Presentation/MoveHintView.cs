using System;
using Match3.Core;
using UnityEngine;

namespace Match3.Presentation
{
    // Suggests one move after the player has been idle on a board that accepts input. Presentation only: it reads the
    // Board and the input controller, and never selects, swaps, plays sound or touches a tile's transform or collider.
    public sealed class MoveHintView : MonoBehaviour
    {
        private const float Cycles = 2f;
        // In cells. The board panel reaches 0.7 cells past an edge cell's centre, so a ring never leaves the panel.
        private const float RingSize = 1.06f;
        private const float RingGrowth = 0.12f;
        private const float GlowSize = 0.5f;
        private static readonly Color RingColor = new Color(0.72f, 0.95f, 1f, 0.85f);
        private static readonly Color GlowColor = new Color(0.88f, 0.99f, 1f, 0.95f);

        [SerializeField] private Sprite ringSprite;
        [SerializeField] private Sprite glowSprite;
        // Shared and unlit, like the special effects.
        [SerializeField] private Material spriteMaterial;
        // Above the tiles and selection (-1 to 1), below the special effects (5 and up).
        [SerializeField] private int sortingOrder = 2;
        [SerializeField] private float firstDelay = 5f;
        [SerializeField] private float animationDuration = 1.5f;
        [SerializeField] private float repeatDelay = 5f;

        private Board board;
        private BoardView boardView;
        private BoardInputController input;
        private LevelProgress progress;
        private SpriteRenderer firstRing;
        private SpriteRenderer secondRing;
        private SpriteRenderer glow;
        private int seenInteractions;
        private int seenRenders;
        private bool unfocused;
        private bool paused;
        // Seconds left before the next animation, or seconds already shown while one is running.
        private float clock;
        // True once this idle period's move was calculated; `hint` stays null when the board offers none.
        private bool isPlanned;
        private MoveHint? hint;

        public bool IsShowing { get; private set; }
        public MoveHint? Hint => hint;
        // How many times a move was calculated. Repeats of the same hint do not add to it.
        public int PlanCount { get; private set; }

        public void ValidateConfiguration()
        {
            if (!ringSprite || !glowSprite || !spriteMaterial)
            {
                throw new InvalidOperationException("Assign the ring and glow sprites and the sprite material to MoveHintView.");
            }

            if (!(firstDelay > 0f) || !(animationDuration > 0f) || !(repeatDelay > 0f))
            {
                throw new InvalidOperationException("Move hint delays and duration must be positive.");
            }
        }

        // Every new session replaces the old one here, so no suggestion outlives its board.
        public void BeginSession(Board board, BoardView boardView, BoardInputController input, LevelProgress progress)
        {
            this.board = board ?? throw new ArgumentNullException(nameof(board));
            this.boardView = boardView ? boardView : throw new ArgumentNullException(nameof(boardView));
            this.input = input ? input : throw new ArgumentNullException(nameof(input));
            this.progress = progress ?? throw new ArgumentNullException(nameof(progress));
            ResetIdle();
        }

        private void OnDisable() => ResetIdle();

        private void OnApplicationFocus(bool hasFocus)
        {
            unfocused = !hasFocus;
            ResetIdle();
        }

        private void OnApplicationPause(bool isPaused)
        {
            paused = isPaused;
            ResetIdle();
        }

        // After input, UI clicks and coroutines have run, so a hint they made stale is never drawn.
        private void LateUpdate()
        {
            if (board == null)
            {
                return;
            }

            if (!IsPlayerIdle())
            {
                ResetIdle();
                return;
            }

            if (IsShowing)
            {
                clock += Time.deltaTime;
                if (clock < animationDuration)
                {
                    Animate();
                    return;
                }

                Hide();
                clock = repeatDelay;
                return;
            }

            if (isPlanned && !hint.HasValue)
            {
                return;
            }

            clock -= Time.deltaTime;
            if (clock > 0f)
            {
                return;
            }

            if (!isPlanned)
            {
                hint = MoveHintPlanner.FindBest(board, progress.OutstandingGoal);
                isPlanned = true;
                PlanCount++;
            }

            if (hint.HasValue)
            {
                Show();
            }
        }

        // The controller is enabled only in a playable session outside Settings, prompts and outcomes, and locked from
        // a swap until its board has settled, including dead-board recovery.
        private bool IsPlayerIdle()
        {
            return !unfocused && !paused && input && boardView && input.isActiveAndEnabled && !input.IsInputLocked
                && !input.HasHeldGesture && !input.SelectedPosition.HasValue
                && input.InteractionCount == seenInteractions && boardView.RenderCount == seenRenders;
        }

        private void ResetIdle()
        {
            Hide();
            hint = null;
            isPlanned = false;
            clock = firstDelay;
            seenInteractions = input ? input.InteractionCount : 0;
            seenRenders = boardView ? boardView.RenderCount : 0;
        }

        private void Show()
        {
            if (glow == null)
            {
                firstRing = CreateRenderer("HintRing", ringSprite, sortingOrder);
                secondRing = CreateRenderer("HintRing", ringSprite, sortingOrder);
                glow = CreateRenderer("HintGlow", glowSprite, sortingOrder + 1);
            }

            firstRing.transform.position = boardView.GetCellWorldPosition(hint.Value.First);
            secondRing.transform.position = boardView.GetCellWorldPosition(hint.Value.Second);
            IsShowing = true;
            clock = 0f;
            Animate();
            SetVisible(true);
        }

        private void Hide()
        {
            if (IsShowing)
            {
                IsShowing = false;
                SetVisible(false);
            }
        }

        private void SetVisible(bool visible)
        {
            // The renderers are destroyed with this object, possibly before OnDisable reaches here.
            if (firstRing) firstRing.enabled = visible;
            if (secondRing) secondRing.enabled = visible;
            if (glow) glow.enabled = visible;
        }

        // Fades in and out once while the rings breathe and the glow travels to the other tile and back twice.
        private void Animate()
        {
            float progress01 = clock / animationDuration;
            float fade = Mathf.Clamp01(4f * Mathf.Min(progress01, 1f - progress01));
            float swing = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * Cycles * progress01);
            Vector3 from = firstRing.transform.position;
            Vector3 to = secondRing.transform.position;
            float cell = Vector3.Distance(from, to);

            Apply(firstRing, RingColor, fade, cell * (RingSize + RingGrowth * swing));
            Apply(secondRing, RingColor, fade, cell * (RingSize + RingGrowth * swing));
            Apply(glow, GlowColor, fade, cell * GlowSize);
            glow.transform.position = Vector3.Lerp(from, to, swing);
        }

        private static void Apply(SpriteRenderer renderer, Color color, float fade, float worldSize)
        {
            color.a *= fade;
            renderer.color = color;
            float scale = worldSize / renderer.sprite.bounds.size.x;
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private SpriteRenderer CreateRenderer(string objectName, Sprite sprite, int order)
        {
            var renderer = new GameObject(objectName).AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(transform, false);
            renderer.sprite = sprite;
            renderer.sharedMaterial = spriteMaterial;
            renderer.sortingOrder = order;
            renderer.enabled = false;
            return renderer;
        }
    }
}
