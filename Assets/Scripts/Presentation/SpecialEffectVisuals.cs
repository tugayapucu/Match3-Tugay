using System;
using Match3.Core;
using UnityEngine;

namespace Match3.Presentation
{
    // Glows, shockwaves, arcs, trails and sparks for Core's planned special effects. Presentation only: it reads the
    // authoritative SpecialEffect and the rendered views, never the Board's rules, never gameplay randomness, and never
    // delays resolution. SpecialEffectFeedback starts each effect when its activation starts; this component then
    // animates and recycles a fixed pool on its own, so effect lifetimes overlap the clear, fall and refill animations.
    [RequireComponent(typeof(BoardView))]
    public sealed class SpecialEffectVisuals : MonoBehaviour
    {
        public const int PulseCapacity = 24;
        public const int ArcCapacity = 16;
        public const int FlyerCapacity = 3;
        public const int ParticleCapacity = 320;
        private const int ArcPoints = 10;

        // Effect lifetimes in seconds (approved targets: Beam 250-350 ms, Wisp 350-500 ms, Nova 300-450 ms,
        // Spectrum 400-650 ms; the Wisp's also includes the blocking flight).
        public const float BeamLifetime = 0.32f;
        public const float NovaLifetime = 0.4f;
        public const float WispPulseLifetime = 0.22f;
        public const float WispImpactLifetime = 0.3f;
        public const float SpectrumArcLifetime = 0.36f;
        public const float SpectrumArcStagger = 0.012f;
        private const float SpectrumArcGrowth = 0.1f;
        private const float TrailTime = 0.18f;

        private static readonly Color BeamGlow = new Color(1f, 0.7f, 0.28f, 0.9f);
        private static readonly Color BeamCore = new Color(1f, 0.98f, 0.9f, 1f);
        private static readonly Color BeamSpark = new Color(1f, 0.82f, 0.45f, 1f);
        private static readonly Color NovaFlash = new Color(1f, 0.88f, 0.6f, 1f);
        private static readonly Color NovaRing = new Color(1f, 0.58f, 0.2f, 0.9f);
        private static readonly Color NovaSpark = new Color(1f, 0.72f, 0.32f, 1f);
        private static readonly Color WispGlow = new Color(1f, 0.9f, 0.55f, 1f);
        private static readonly Color WispTrail = new Color(1f, 0.86f, 0.48f, 1f);
        private static readonly Color SpectrumGlow = new Color(1f, 1f, 1f, 0.95f);

        [SerializeField] private Sprite glowSprite;
        [SerializeField] private Sprite ringSprite;
        [SerializeField] private Sprite streakSprite;
        // Unlit sprite material, so the effects are not dimmed by 2D lights.
        [SerializeField] private Material spriteMaterial;
        [SerializeField] private Material particleMaterial;
        [SerializeField] private Material lineMaterial;
        // Above the tiles (0-1) and the Wisp's own copy; below every UI canvas.
        [SerializeField] private int sortingOrder = 5;

        private sealed class Pulse
        {
            public Transform Transform;
            public SpriteRenderer Renderer;
            public bool Active;
            public float Start;
            public float Life;
            public float FadeFrom;
            public Vector3 FromPosition;
            public Vector3 ToPosition;
            public Vector3 FromScale;
            public Vector3 ToScale;
            public Color Color;
        }

        private sealed class Arc
        {
            public LineRenderer Line;
            public bool Active;
            public bool Burst;
            public float Start;
            public Vector3 From;
            public Vector3 Control;
            public Vector3 To;
            public Color Color;
            public readonly Vector3[] Points = new Vector3[ArcPoints];
        }

        private sealed class Flyer
        {
            public GameObject Object;
            public SpriteRenderer Renderer;
            public TrailRenderer Trail;
            public bool Busy;
            public float ReleasedAt = -1f;
        }

        private BoardView boardView;
        private Pulse[] pulses;
        private Arc[] arcs;
        private Flyer[] flyers;
        private ParticleSystem sparks;
        private ParticleSystem.EmitParams emit;

        public int ActivePulseCount => Count(pulses, p => p.Active);
        public int ActiveArcCount => Count(arcs, a => a.Active);
        // Copies still in use or still fading their trail; VisibleFlyerCount counts only copies whose picture shows.
        public int ActiveFlyerCount => Count(flyers, f => f.Object.activeSelf);
        public int VisibleFlyerCount => Count(flyers, f => f.Object.activeSelf && f.Renderer.enabled);
        public int ParticleCount => sparks == null ? 0 : sparks.particleCount;

        // Called when a level starts, so a missing asset fails before a move locks input.
        public void ValidateConfiguration()
        {
            if (!glowSprite || !ringSprite || !streakSprite || !spriteMaterial || !particleMaterial || !lineMaterial)
            {
                throw new InvalidOperationException(
                    "Assign the glow, ring and streak sprites and the sprite, particle and line materials to SpecialEffectVisuals.");
            }
        }

        // Starts the visual for one planned activation, at the moment its sound and pop start.
        public void PlayActivation(SpecialEffect effect)
        {
            if (effect == null)
            {
                throw new ArgumentNullException(nameof(effect));
            }

            EnsurePool();
            Vector3 origin = Local(effect.Origin);
            float cell = CellSize();
            switch (effect.Type)
            {
                case TileType.HorizontalRocket:
                case TileType.VerticalRocket:
                    PlayBeam(effect, origin, cell);
                    break;
                case TileType.TNT:
                    StartPulse(glowSprite, origin, origin, 0.9f * cell, 3.8f * cell, 0.28f, 0.25f, NovaFlash);
                    // The ring's bright band sits at 78 % of the sprite radius; 6.4 cells reaches the 5 x 5 edge.
                    StartPulse(ringSprite, origin, origin, 0.6f * cell, 6.4f * cell, NovaLifetime, 0.3f, NovaRing);
                    EmitRadial(origin, 24, 8f * cell, 0.34f, 0.42f * cell, NovaSpark, 0f);
                    break;
                case TileType.Propeller:
                    StartPulse(glowSprite, origin, origin, 0.7f * cell, 2.1f * cell, WispPulseLifetime, 0.25f, WispGlow);
                    EmitRadial(origin, 10, 4f * cell, 0.26f, 0.32f * cell, WispGlow, 0.4f);
                    break;
                case TileType.LightBall:
                    PlaySpectrum(effect, origin, cell);
                    break;
                default:
                    throw new ArgumentException("Only specials have activation visuals.", nameof(effect));
            }
        }

        // The Wisp lands on Core's RemoteTarget.
        public void PlayImpact(Vector3 worldPosition)
        {
            EnsurePool();
            Vector3 at = transform.InverseTransformPoint(worldPosition);
            float cell = CellSize();
            StartPulse(glowSprite, at, at, 0.6f * cell, 2.4f * cell, WispImpactLifetime, 0.3f, WispGlow);
            StartPulse(ringSprite, at, at, 0.5f * cell, 3.2f * cell, WispImpactLifetime, 0.35f, WispTrail);
            EmitRadial(at, 14, 5.5f * cell, 0.3f, 0.34f * cell, WispGlow, 0.2f);
        }

        // A copy of the Wisp's picture with a trail; the caller moves it and releases it after landing.
        public Transform AcquireFlyer(TileView origin, Vector3 worldScale)
        {
            if (origin == null)
            {
                throw new ArgumentNullException(nameof(origin));
            }

            EnsurePool();
            Flyer flyer = null;
            foreach (var candidate in flyers)
            {
                if (!candidate.Busy && !candidate.Object.activeSelf)
                {
                    flyer = candidate;
                    break;
                }
            }

            // All copies still trailing: reuse the one released longest ago, so the pool stays bounded.
            if (flyer == null)
            {
                foreach (var candidate in flyers)
                {
                    if (!candidate.Busy && (flyer == null || candidate.ReleasedAt < flyer.ReleasedAt))
                    {
                        flyer = candidate;
                    }
                }
            }

            flyer ??= flyers[0];
            var source = origin.GetComponent<SpriteRenderer>();
            Transform t = flyer.Object.transform;
            t.SetPositionAndRotation(origin.transform.position, origin.transform.rotation);
            t.localScale = Vector3.one;
            t.localScale = new Vector3(worldScale.x / t.lossyScale.x, worldScale.y / t.lossyScale.y, 1f);
            flyer.Renderer.sprite = source.sprite;
            flyer.Renderer.color = source.color;
            flyer.Renderer.enabled = true;
            flyer.Trail.widthMultiplier = WorldCellSize() * 0.75f;
            flyer.Trail.minVertexDistance = WorldCellSize() * 0.05f;
            flyer.Object.SetActive(true);
            // A reused copy must never draw its previous flight's trail.
            flyer.Trail.Clear();
            flyer.Trail.emitting = true;
            flyer.Busy = true;
            flyer.ReleasedAt = -1f;
            return t;
        }

        // Hides the copy at once; its trail fades out and the copy returns to the pool.
        public void ReleaseFlyer(Transform flyerTransform)
        {
            if (flyers == null)
            {
                return;
            }

            foreach (var flyer in flyers)
            {
                if (flyer.Object.transform == flyerTransform)
                {
                    flyer.Renderer.enabled = false;
                    flyer.Trail.emitting = false;
                    flyer.Busy = false;
                    flyer.ReleasedAt = Time.time;
                }
            }
        }

        // The curve for this board's Wisp flights; without a rendered board the flight keeps its unbounded bend.
        public Vector3 FlightControlPoint(Vector3 start, Vector3 end)
        {
            boardView ??= GetComponent<BoardView>();
            return boardView.TryGetCellCentreBounds(out Vector3 min, out Vector3 max)
                ? FlightControlPoint(start, end, min, max)
                : start + (end - start) * 0.5f + Bend(start, end);
        }

        // A curved flight that still starts and ends exactly on Core's cells. It bends towards the board's centre, so a
        // flight along an edge curves over the board, and the bend shrinks until every point of the curve stays within
        // the cell centres (min and max, in world space), so the copy never leaves the board or the screen.
        public static Vector3 FlightControlPoint(Vector3 start, Vector3 end, Vector3 min, Vector3 max)
        {
            Vector3 middle = (start + end) * 0.5f;
            Vector3 bend = Bend(start, end);
            if (Vector3.Dot(bend, (min + max) * 0.5f - middle) < -1e-5f)
            {
                bend = -bend;
            }

            // A quadratic Bezier point is the straight-line point plus 2t(1 - t) times the bend.
            float scale = 1f;
            for (int i = 1; i < 32; i++)
            {
                float t = i / 32f;
                Vector3 chord = start + (end - start) * t;
                float weight = 2f * t * (1f - t);
                scale = Mathf.Min(scale, Limit(chord.x, weight * bend.x, min.x, max.x));
                scale = Mathf.Min(scale, Limit(chord.y, weight * bend.y, min.y, max.y));
            }

            return middle + bend * scale;
        }

        // The original bend: 0.3 of the distance, to the left of the flight when it travels rightwards.
        private static Vector3 Bend(Vector3 start, Vector3 end)
        {
            Vector3 along = end - start;
            return new Vector3(-along.y, along.x, 0f) * (along.x >= 0f ? 0.3f : -0.3f);
        }

        private static float Limit(float chord, float excursion, float min, float max)
        {
            if (excursion > 0f && chord + excursion > max)
            {
                return Mathf.Max(0f, (max - chord) / excursion);
            }

            if (excursion < 0f && chord + excursion < min)
            {
                return Mathf.Max(0f, (min - chord) / excursion);
            }

            return 1f;
        }

        public static Vector3 Bezier(Vector3 start, Vector3 control, Vector3 end, float t)
        {
            float u = 1f - t;
            return u * u * start + 2f * u * t * control + t * t * end;
        }

        // Restart, a new level and teardown: nothing from the previous board may linger or be reused with old state.
        public void StopAll()
        {
            if (pulses == null)
            {
                return;
            }

            foreach (var pulse in pulses)
            {
                Deactivate(pulse);
            }

            foreach (var arc in arcs)
            {
                arc.Active = false;
                arc.Line.enabled = false;
            }

            foreach (var flyer in flyers)
            {
                flyer.Trail.emitting = false;
                flyer.Trail.Clear();
                flyer.Busy = false;
                flyer.ReleasedAt = -1f;
                flyer.Object.SetActive(false);
            }

            sparks.Clear(true);
        }

        private void Awake()
        {
            boardView = GetComponent<BoardView>();
        }

        private void OnEnable()
        {
            // Disabling stops the particle system; sparks emitted later must still simulate.
            if (sparks != null && !sparks.isPlaying)
            {
                sparks.Play();
            }
        }

        private void OnDisable()
        {
            StopAll();
        }

        private void Update()
        {
            if (pulses == null)
            {
                return;
            }

            float now = Time.time;
            foreach (var pulse in pulses)
            {
                if (!pulse.Active)
                {
                    continue;
                }

                float t = (now - pulse.Start) / pulse.Life;
                if (t >= 1f)
                {
                    Deactivate(pulse);
                    continue;
                }

                ApplyPulse(pulse, t);
            }

            foreach (var arc in arcs)
            {
                if (arc.Active)
                {
                    UpdateArc(arc, now);
                }
            }

            foreach (var flyer in flyers)
            {
                if (!flyer.Busy && flyer.Object.activeSelf && flyer.ReleasedAt >= 0f
                    && now - flyer.ReleasedAt > TrailTime + 0.05f)
                {
                    flyer.Trail.Clear();
                    flyer.Object.SetActive(false);
                }
            }
        }

        private void PlayBeam(SpecialEffect effect, Vector3 origin, float cell)
        {
            // The footprint is the whole row or column in Y-then-X order, so its ends are its first and last cells.
            Vector3 first = Local(effect.Footprint[0]);
            Vector3 last = Local(effect.Footprint[effect.Footprint.Count - 1]);
            Vector3 axis = (last - first).sqrMagnitude > 0f ? (last - first).normalized
                : (effect.Type == TileType.HorizontalRocket ? Vector3.right : Vector3.up);
            float angle = Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg;
            // Each half shears outwards from the crystal to half a cell past the board's edge.
            StartHalf(origin, -axis, Vector3.Distance(origin, first) + 0.5f * cell, angle, cell);
            StartHalf(origin, axis, Vector3.Distance(origin, last) + 0.5f * cell, angle, cell);
            StartPulse(glowSprite, origin, origin, 0.8f * cell, 2.2f * cell, 0.22f, 0.2f, BeamCore);

            // Directional sparks along both halves, deterministic positions and speeds (no randomness at all).
            for (int i = 0; i < 20; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float along = (1 + i / 2) * 0.45f * cell;
                Vector3 direction = axis * side;
                var perpendicular = new Vector3(-direction.y, direction.x, 0f) * ((i % 3 - 1) * 0.8f * cell);
                Emit(origin + direction * along, direction * (7f * cell) + perpendicular, 0.24f + 0.02f * (i % 4),
                    0.3f * cell, BeamSpark);
            }
        }

        private void StartHalf(Vector3 origin, Vector3 direction, float length, float angle, float cell)
        {
            if (length <= 0.55f * cell)
            {
                return;
            }

            Vector3 end = origin + direction * (length * 0.5f);
            // The streak sprite is 1 x 0.25 units: width = length, height scale gives the thickness in cells.
            StartStrip(origin, end, length, 4.8f * cell, angle, BeamGlow);
            StartStrip(origin, end, length, 2f * cell, angle, BeamCore);
        }

        private void StartStrip(Vector3 origin, Vector3 middle, float length, float thickness, float angle, Color color)
        {
            Pulse pulse = TakePulse();
            Begin(pulse, streakSprite, color, BeamLifetime, 0.35f, angle);
            pulse.FromPosition = origin;
            pulse.ToPosition = middle;
            pulse.FromScale = new Vector3(0f, thickness, 1f);
            pulse.ToScale = new Vector3(length, thickness * 0.45f, 1f);
            ApplyPulse(pulse, 0f);
        }

        private void PlaySpectrum(SpecialEffect effect, Vector3 origin, float cell)
        {
            StartPulse(glowSprite, origin, origin, 0.9f * cell, 2.8f * cell, 0.5f, 0.4f, SpectrumGlow);
            int index = 0;
            foreach (GridPosition cellPosition in effect.Footprint)
            {
                if (cellPosition == effect.Origin)
                {
                    continue;
                }

                // Bounded: at most ArcCapacity arcs per activation; every target still pops through the feedback.
                if (index >= ArcCapacity)
                {
                    break;
                }

                Arc arc = TakeArc();
                arc.Active = true;
                arc.Burst = false;
                arc.Start = Time.time + index * SpectrumArcStagger;
                arc.From = origin;
                arc.To = Local(cellPosition);
                Vector3 along = arc.To - arc.From;
                arc.Control = (arc.From + arc.To) * 0.5f
                    + new Vector3(-along.y, along.x, 0f) * (index % 2 == 0 ? 0.22f : -0.22f);
                arc.Color = GemColor(boardView.VisibleTypeAt(cellPosition));
                arc.Line.widthMultiplier = 0.3f * cell;
                arc.Line.enabled = false;
                index++;
            }
        }

        private void UpdateArc(Arc arc, float now)
        {
            float age = now - arc.Start;
            if (age < 0f)
            {
                return;
            }

            if (age >= SpectrumArcLifetime)
            {
                arc.Active = false;
                arc.Line.enabled = false;
                return;
            }

            float grown = Mathf.Clamp01(age / SpectrumArcGrowth);
            for (int i = 0; i < ArcPoints; i++)
            {
                arc.Points[i] = Bezier(arc.From, arc.Control, arc.To, grown * i / (ArcPoints - 1));
            }

            arc.Line.SetPositions(arc.Points);
            float fade = age < SpectrumArcLifetime * 0.5f ? 1f
                : 1f - (age - SpectrumArcLifetime * 0.5f) / (SpectrumArcLifetime * 0.5f);
            arc.Line.startColor = new Color(1f, 1f, 1f, 0.9f * fade);
            arc.Line.endColor = new Color(arc.Color.r, arc.Color.g, arc.Color.b, fade);
            arc.Line.enabled = true;
            if (!arc.Burst && grown >= 1f)
            {
                // The energy reaches the target gem: a small burst in that gem's colour.
                arc.Burst = true;
                float cell = CellSize();
                EmitRadial(arc.To, 6, 3f * cell, 0.3f, 0.32f * cell, arc.Color, 0.15f);
            }
        }

        private void StartPulse(Sprite sprite, Vector3 from, Vector3 to, float fromSize, float toSize, float life,
            float fadeFrom, Color color)
        {
            Pulse pulse = TakePulse();
            Begin(pulse, sprite, color, life, fadeFrom, 0f);
            pulse.FromPosition = from;
            pulse.ToPosition = to;
            pulse.FromScale = new Vector3(fromSize, fromSize, 1f);
            pulse.ToScale = new Vector3(toSize, toSize, 1f);
            ApplyPulse(pulse, 0f);
        }

        private void Begin(Pulse pulse, Sprite sprite, Color color, float life, float fadeFrom, float angle)
        {
            pulse.Active = true;
            pulse.Start = Time.time;
            pulse.Life = life;
            pulse.FadeFrom = fadeFrom;
            pulse.Color = color;
            pulse.Renderer.sprite = sprite;
            pulse.Transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            pulse.Renderer.enabled = true;
        }

        private static void ApplyPulse(Pulse pulse, float t)
        {
            float eased = 1f - (1f - t) * (1f - t);
            pulse.Transform.localPosition = Vector3.LerpUnclamped(pulse.FromPosition, pulse.ToPosition, eased);
            pulse.Transform.localScale = Vector3.LerpUnclamped(pulse.FromScale, pulse.ToScale, eased);
            float alpha = t <= pulse.FadeFrom ? 1f : 1f - (t - pulse.FadeFrom) / (1f - pulse.FadeFrom);
            Color color = pulse.Color;
            color.a *= alpha;
            pulse.Renderer.color = color;
        }

        private static void Deactivate(Pulse pulse)
        {
            pulse.Active = false;
            pulse.Renderer.enabled = false;
        }

        // A free pulse, or the one started longest ago: the pool never grows.
        private Pulse TakePulse()
        {
            Pulse oldest = pulses[0];
            foreach (var pulse in pulses)
            {
                if (!pulse.Active)
                {
                    return pulse;
                }

                if (pulse.Start < oldest.Start)
                {
                    oldest = pulse;
                }
            }

            return oldest;
        }

        private Arc TakeArc()
        {
            Arc oldest = arcs[0];
            foreach (var arc in arcs)
            {
                if (!arc.Active)
                {
                    return arc;
                }

                if (arc.Start < oldest.Start)
                {
                    oldest = arc;
                }
            }

            return oldest;
        }

        // Evenly spaced directions with a fixed speed pattern: deterministic, and no gameplay randomness touched.
        private void EmitRadial(Vector3 center, int count, float speed, float life, float size, Color color, float phase)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i + phase) * Mathf.PI * 2f / count;
                float pace = speed * (0.75f + 0.25f * ((i * 3) % 4) / 3f);
                Emit(center, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * pace, life, size, color);
            }
        }

        private void Emit(Vector3 position, Vector3 velocity, float life, float size, Color color)
        {
            emit.position = position;
            emit.velocity = velocity;
            emit.startLifetime = life;
            emit.startSize = size;
            emit.startColor = color;
            sparks.Emit(emit, 1);
        }

        private Vector3 Local(GridPosition position)
        {
            return transform.InverseTransformPoint(boardView.GetCellWorldPosition(position));
        }

        private float CellSize()
        {
            return Vector3.Distance(Local(new GridPosition(0, 0)), Local(new GridPosition(1, 0)));
        }

        private float WorldCellSize()
        {
            return Vector3.Distance(boardView.GetCellWorldPosition(new GridPosition(0, 0)),
                boardView.GetCellWorldPosition(new GridPosition(1, 0)));
        }

        // Brightened versions of the gem art, so arcs read against the dark board.
        private static Color GemColor(TileType? type)
        {
            switch (type)
            {
                case TileType.Red: return new Color(1f, 0.33f, 0.33f, 1f);
                case TileType.Green: return new Color(0.27f, 0.9f, 0.5f, 1f);
                case TileType.Blue: return new Color(0.3f, 0.62f, 1f, 1f);
                case TileType.Yellow: return new Color(1f, 0.84f, 0.27f, 1f);
                case TileType.Purple: return new Color(0.72f, 0.42f, 1f, 1f);
                case TileType.Orange: return new Color(1f, 0.56f, 0.25f, 1f);
                default: return Color.white;
            }
        }

        // Built once, on first use: every later effect reuses these objects, so playing allocates nothing.
        private void EnsurePool()
        {
            if (pulses != null)
            {
                return;
            }

            ValidateConfiguration();
            boardView ??= GetComponent<BoardView>();
            var root = new GameObject("SpecialEffectVisuals").transform;
            root.SetParent(transform, false);

            pulses = new Pulse[PulseCapacity];
            for (int i = 0; i < pulses.Length; i++)
            {
                var go = new GameObject("VfxPulse");
                go.transform.SetParent(root, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sharedMaterial = spriteMaterial;
                renderer.sortingOrder = sortingOrder;
                renderer.enabled = false;
                pulses[i] = new Pulse { Transform = go.transform, Renderer = renderer };
            }

            var widths = new AnimationCurve(new Keyframe(0f, 0.35f), new Keyframe(0.15f, 1f), new Keyframe(1f, 0.55f));
            arcs = new Arc[ArcCapacity];
            for (int i = 0; i < arcs.Length; i++)
            {
                var go = new GameObject("VfxArc");
                go.transform.SetParent(root, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.positionCount = ArcPoints;
                line.sharedMaterial = lineMaterial;
                line.textureMode = LineTextureMode.Stretch;
                line.numCapVertices = 2;
                line.widthCurve = widths;
                line.sortingOrder = sortingOrder;
                line.enabled = false;
                arcs[i] = new Arc { Line = line };
            }

            var trailAlpha = new Gradient();
            trailAlpha.SetKeys(
                new[] { new GradientColorKey(WispTrail, 0f), new GradientColorKey(WispTrail, 1f) },
                new[] { new GradientAlphaKey(WispTrail.a, 0f), new GradientAlphaKey(0f, 1f) });
            flyers = new Flyer[FlyerCapacity];
            for (int i = 0; i < flyers.Length; i++)
            {
                var go = new GameObject("WispFlight");
                go.transform.SetParent(root, false);
                var renderer = go.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = sortingOrder + 2;
                var trail = go.AddComponent<TrailRenderer>();
                trail.time = TrailTime;
                trail.sharedMaterial = lineMaterial;
                trail.colorGradient = trailAlpha;
                trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
                trail.sortingOrder = sortingOrder;
                trail.emitting = false;
                go.SetActive(false);
                flyers[i] = new Flyer { Object = go, Renderer = renderer, Trail = trail };
            }

            var sparkObject = new GameObject("VfxSparks");
            sparkObject.transform.SetParent(root, false);
            sparks = sparkObject.AddComponent<ParticleSystem>();
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = ParticleCapacity;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            main.startSpeed = 0f;
            var emission = sparks.emission;
            emission.enabled = false;
            var shape = sparks.shape;
            shape.enabled = false;
            var fade = sparks.colorOverLifetime;
            fade.enabled = true;
            var fadeGradient = new Gradient();
            fadeGradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.5f), new GradientAlphaKey(0f, 1f) });
            fade.color = fadeGradient;
            var shrink = sparks.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0.2f)));
            var drag = sparks.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.drag = 2.5f;
            var particleRenderer = sparkObject.GetComponent<ParticleSystemRenderer>();
            particleRenderer.sharedMaterial = particleMaterial;
            particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            particleRenderer.sortingOrder = sortingOrder + 1;
            emit = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            sparks.Play();
        }

        private static int Count<T>(T[] items, Func<T, bool> active)
        {
            if (items == null)
            {
                return 0;
            }

            int count = 0;
            foreach (var item in items)
            {
                if (active(item))
                {
                    count++;
                }
            }

            return count;
        }
    }
}
