using Abyss.Core;
using UnityEngine;
namespace Abyss.Systems
{
    /// <summary>Event-driven combat VFX and SFX: world-space particle bursts emitted in place (no instantiation) and a
    /// round-robin AudioSource pool with pitch variation. Reduced effects keeps the sounds and trims the particles.</summary>
    public sealed class CombatImpactEffects : MonoBehaviour
    {
        /// <summary>Generated combat sound set.</summary>
        [System.Serializable]
        public struct Clips
        {
            /// <summary>Melee swing whoosh.</summary>
            public AudioClip swing;
            /// <summary>Hit on a target.</summary>
            public AudioClip hit;
            /// <summary>Kill / finisher crunch.</summary>
            public AudioClip heavy;
            /// <summary>Bolt into terrain.</summary>
            public AudioClip thunk;
            /// <summary>Crossbow string release.</summary>
            public AudioClip shot;
            /// <summary>Crossbow raised.</summary>
            public AudioClip aim;
            /// <summary>Crank ratchet.</summary>
            public AudioClip crank;
            /// <summary>Bolt seated click.</summary>
            public AudioClip loaded;
            /// <summary>Perfect-dodge shimmer.</summary>
            public AudioClip evade;
            /// <summary>Footstep crunch.</summary>
            public AudioClip step;
            /// <summary>Landing thud.</summary>
            public AudioClip land;
            /// <summary>Exhausted pant.</summary>
            public AudioClip pant;
            /// <summary>Body hitting deep snow.</summary>
            public AudioClip snowThump;
            /// <summary>Crashing through branches and leaves.</summary>
            public AudioClip leafCrash;
        }

        [Header("Generated bindings")]
        [SerializeField, Tooltip("Feel tunables.")] private GameBalanceSO balance;
        [SerializeField, Tooltip("Bright pixel sparks.")] private ParticleSystem sparks;
        [SerializeField, Tooltip("Expanding impact flash ring.")] private ParticleSystem flash;
        [SerializeField, Tooltip("Terrain dust puff.")] private ParticleSystem dust;
        [SerializeField, Tooltip("Player-centred sounds (swing, shot, reload).")] private AudioSource playerVoice;
        [SerializeField, Tooltip("Positional impact voices.")] private AudioSource[] impactVoices;
        [SerializeField, Tooltip("Sound set.")] private Clips clips;
        [SerializeField, Tooltip("Spark colour on normal hits.")] private Color hitColor = Color.white;
        [SerializeField, Tooltip("Spark colour on kills, finishers and executions.")] private Color heavyColor = Color.yellow;
        [SerializeField, Tooltip("Dust colour.")] private Color dustColor = Color.gray;
        [SerializeField, Tooltip("Pitch randomisation (+/-)."), Range(0f, 0.5f)] private float pitchJitter = 0.08f;
        [SerializeField, Tooltip("Player feet, for roll dust.")] private Transform player;
        [SerializeField, Tooltip("Looping snow scrape while sliding.")] private AudioSource slideLoop;
        [SerializeField, Tooltip("Slide spray colour in the snow.")] private Color snowSpray = new Color(0.95f, 0.97f, 1f, 0.75f);
        [SerializeField, Tooltip("Slide spray colour below the snow line.")] private Color mudSpray = new Color(0.42f, 0.5f, 0.32f, 0.7f);
        [SerializeField, Tooltip("Leaves torn off a canopy.")] private Color leafBurst = new Color(0.36f, 0.62f, 0.27f, 0.95f);
        [SerializeField, Tooltip("Axe biting into a trunk.")] private AudioClip chopClip;
        [SerializeField, Tooltip("Pickaxe striking rock.")] private AudioClip pickClip;
        private const float SnowLine = -300f, DeepRockLine = -700f;
        private GameEvents events;
        private int nextVoice;
        private bool reducedEffects;

        /// <summary>Total particles currently alive across the systems (tests and validation).</summary>
        public int LiveParticles => (sparks != null ? sparks.particleCount : 0) + (flash != null ? flash.particleCount : 0) + (dust != null ? dust.particleCount : 0);

        /// <summary>Wires the generated systems and sounds; called by BatchSceneBuilder.</summary>
        public void Configure(GameBalanceSO tuning, ParticleSystem sparkSystem, ParticleSystem flashSystem, ParticleSystem dustSystem, AudioSource voice,
            AudioSource[] voices, Clips sounds, Color normal, Color heavy, Color earth)
        {
            balance = tuning; sparks = sparkSystem; flash = flashSystem; dust = dustSystem; playerVoice = voice; impactVoices = voices; clips = sounds;
            hitColor = normal; heavyColor = heavy; dustColor = earth;
        }

        /// <summary>Wires the player transform used for movement dust; called by BatchSceneBuilder.</summary>
        public void ConfigurePlayer(Transform feet) => player = feet;

        /// <summary>Wires the woodcutting and mining strike sounds; called by BatchSceneBuilder.</summary>
        public void ConfigureGather(AudioClip chop, AudioClip pick) { chopClip = chop; pickClip = pick; }

        /// <summary>Wires the looping slide scrape; called by BatchSceneBuilder.</summary>
        public void ConfigureSlide(AudioSource loop) => slideLoop = loop;

        private void OnEnable()
        {
            events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (events == null) return;
            events.CombatImpacted += OnImpact; events.MeleeSwing += OnSwing; events.CrossbowFired += OnShot;
            events.AimChanged += OnAim; events.CrossbowReloadChanged += OnReload; events.ReducedEffectsChanged += OnReduced;
            events.DodgeStarted += OnDodge; events.DodgeEvaded += OnEvaded; events.ClimbDashed += OnClimbDash;
            events.Footstep += OnFootstep; events.PlayerLanded += OnLanded; events.ExhaustionChanged += OnExhausted;
            events.TitanSlammed += OnTitanSlam; events.TraversalChanged += OnTraversal; events.SlideSpray += OnSlideSpray; events.CushionImpact += OnCushion;
            events.TreeChopped += OnChopped; events.VibrationActionPerformed += OnGatherAction;
        }

        private void OnDisable()
        {
            if (events == null) return;
            events.CombatImpacted -= OnImpact; events.MeleeSwing -= OnSwing; events.CrossbowFired -= OnShot;
            events.AimChanged -= OnAim; events.CrossbowReloadChanged -= OnReload; events.ReducedEffectsChanged -= OnReduced;
            events.DodgeStarted -= OnDodge; events.DodgeEvaded -= OnEvaded; events.ClimbDashed -= OnClimbDash;
            events.Footstep -= OnFootstep; events.PlayerLanded -= OnLanded; events.ExhaustionChanged -= OnExhausted;
            events.TitanSlammed -= OnTitanSlam; events.TraversalChanged -= OnTraversal; events.SlideSpray -= OnSlideSpray; events.CushionImpact -= OnCushion;
            events.TreeChopped -= OnChopped; events.VibrationActionPerformed -= OnGatherAction;
        }

        // every axe bite knocks on the trunk; every pickaxe strike clinks on the rock
        private void OnChopped(Vector3 face) { PlayAt(chopClip != null ? chopClip : clips.thunk, face, 1f); PlayPlayer(clips.swing, 0.45f, 0.8f); }
        private void OnGatherAction(VibrationAction action, Vector3 origin)
        {
            if (action != VibrationAction.Mining) return;
            PlayPlayer(pickClip != null ? pickClip : clips.thunk, 0.9f, 1f); PlayPlayer(clips.swing, 0.4f, 0.75f);
        }

        private void OnTitanSlam(Vector3 point, float radius)
        {
            Burst(dust, point + Vector3.up * 0.1f, Vector3.up, (reducedEffects ? 1 : 3) * balance.ImpactDust, GroundDust(point.y), Mathf.Clamp(radius * 0.6f, 1.5f, 4f)); // ground shockwave
            PlayAt(clips.heavy, point, 1f); PlayAt(clips.land, point, 1f);
        }

        private bool exhausted;
        private float nextPant;

        private void OnFootstep(Vector3 position, float intensity)
        {
            PlayPlayer(clips.step, balance.FootstepVolume * Mathf.Lerp(0.35f, 1f, intensity), Mathf.Lerp(1.1f, 0.92f, intensity));
            if (intensity > 0.85f && !reducedEffects) Burst(dust, position + Vector3.up * 0.03f, Vector3.up, 2, GroundDust(position.y), 0.6f); // sprint kicks up snow
        }

        private void OnLanded(float height)
        {
            if (balance == null || height < balance.LandEffectMinHeight || player == null) return;
            float weight = Mathf.Clamp01(height / 6f);
            PlayPlayer(clips.land, Mathf.Lerp(0.45f, 1f, weight), Mathf.Lerp(1.1f, 0.85f, weight));
            Burst(dust, player.position + Vector3.up * 0.05f, Vector3.up, Mathf.RoundToInt(Mathf.Lerp(balance.ImpactDust * 0.5f, balance.ImpactDust * 2f, weight)) / (reducedEffects ? 2 : 1), GroundDust(player.position.y), Mathf.Lerp(0.9f, 1.6f, weight));
        }

        private void OnExhausted(bool value) { exhausted = value; nextPant = Time.time; }

        private bool sliding;
        private float slideSpeed;
        private int sprayCount;

        private void OnTraversal(TraversalMode mode)
        {
            sliding = mode == TraversalMode.Sliding;
            if (!sliding) slideSpeed = 0f;
        }

        private Color GroundDust(float y) => y > DeepRockLine ? (y > SnowLine ? snowSpray : mudSpray) : dustColor; // snow, jungle earth, then the deep layers' rock

        private static readonly Color PetalBurst = new Color(1f, 0.72f, 0.84f, 1f), SandBurst = new Color(0.93f, 0.74f, 0.46f, 1f);

        private void OnCushion(Vector3 point, CushionKind kind, float strength)
        {
            bool snow = kind == CushionKind.SnowDrift;
            PlayPlayer(snow ? clips.snowThump : clips.leafCrash, Mathf.Lerp(0.55f, 1f, strength), snow ? Mathf.Lerp(1.08f, 0.86f, strength) : Mathf.Lerp(1.12f, 0.92f, strength));
            int puffs = Mathf.RoundToInt(Mathf.Lerp(balance.ImpactDust, balance.ImpactDust * 3f, strength)) / (reducedEffects ? 2 : 1);
            Color burst = kind == CushionKind.FlowerBed ? PetalBurst : kind == CushionKind.SandPile ? SandBurst : snow ? snowSpray : leafBurst;
            Burst(dust, point, Vector3.up, puffs, burst, Mathf.Lerp(1.1f, snow ? 2.6f : 1.8f, strength));
            if (!snow) Burst(sparks, point + Vector3.up * 0.8f, kind == CushionKind.FlowerBed ? Vector3.up : Vector3.down, reducedEffects ? 6 : kind == CushionKind.FlowerBed ? 40 : 16, burst, 1.6f); // torn leaves, or a cloud of petals
        }

        private void OnSlideSpray(Vector3 feet, float speed)
        {
            slideSpeed = speed;
            if (reducedEffects && (sprayCount & 1) == 1) { sprayCount++; return; }
            sprayCount++;
            Color spray = GroundDust(feet.y);
            Vector3 heel = feet + Vector3.up * 0.12f - (player != null ? player.forward * 0.25f : Vector3.zero);
            Vector3 kick = Vector3.up + (player != null ? -player.forward * 0.9f : Vector3.zero);
            Burst(dust, heel, kick.normalized, 1 + Mathf.RoundToInt(speed * 2f), spray, Mathf.Lerp(0.35f, 0.7f, speed));
        }

        private void Update()
        {
            if (balance == null) return;
            if (slideLoop != null)
            {
                float target = sliding ? Mathf.Lerp(0.12f, 0.62f, slideSpeed) : 0f;
                slideLoop.volume = Mathf.MoveTowards(slideLoop.volume, target, Time.unscaledDeltaTime * 3.5f);
                slideLoop.pitch = Mathf.Lerp(0.78f, 1.28f, slideSpeed);
                if (slideLoop.volume > 0.001f) { if (!slideLoop.isPlaying) slideLoop.Play(); }
                else if (slideLoop.isPlaying) slideLoop.Stop();
            }
            if (!exhausted || Time.time < nextPant) return;
            nextPant = Time.time + balance.PantInterval;
            PlayPlayer(clips.pant, 0.7f, 1f);
        }

        private void OnDodge(Vector3 direction)
        {
            PlayPlayer(clips.swing, 0.8f, 0.7f);
            if (player != null) Burst(dust, player.position + Vector3.up * 0.05f, Vector3.up - direction, reducedEffects ? 3 : balance.ImpactDust, GroundDust(player.position.y), 1.2f);
        }

        private void OnEvaded(Vector3 origin)
        {
            PlayPlayer(clips.evade, 1f, 1f);
            if (player != null && !reducedEffects) Burst(flash, player.position + Vector3.up, Vector3.up, 1, heavyColor, 2.2f);
        }

        private void OnClimbDash(Vector2 direction)
        {
            PlayPlayer(clips.swing, 0.65f, 1.15f);
            if (player != null) Burst(dust, player.position + Vector3.up * 1.2f + player.forward * 0.3f, -player.forward, reducedEffects ? 2 : balance.ImpactDust / 2, GroundDust(player.position.y), 0.8f);
        }

        private void OnReduced(bool value) => reducedEffects = value;

        private void OnImpact(CombatImpact impact)
        {
            Vector3 normal = impact.Normal.sqrMagnitude > 1e-6f ? impact.Normal.normalized : Vector3.up;
            if (impact.Surface == ImpactSurface.World)
            {
                Burst(dust, impact.Point, normal, reducedEffects ? balance.ImpactDust / 2 : balance.ImpactDust, dustColor, 1f);
                Burst(sparks, impact.Point, normal, reducedEffects ? 2 : 5, hitColor, 0.7f);
                PlayAt(clips.thunk, impact.Point, 0.8f);
                return;
            }
            bool heavy = impact.Heavy;
            Color color = heavy ? heavyColor : hitColor;
            int count = heavy ? balance.ImpactHeavySparks : balance.ImpactSparks;
            Burst(sparks, impact.Point, normal, reducedEffects ? count / 3 : count, color, heavy ? 1.35f : 1f);
            if (!reducedEffects) Burst(flash, impact.Point, normal, 1, color, heavy ? 1.6f : 1f);
            PlayAt(heavy ? clips.heavy : clips.hit, impact.Point, heavy ? 1f : 0.85f);
        }

        private void OnSwing(int step) => PlayPlayer(clips.swing, step == 2 ? 1f : 0.75f, step == 2 ? 0.85f : 1f + step * 0.06f);
        private void OnShot() => PlayPlayer(clips.shot, 1f, 1f);
        private void OnAim(bool aiming) { if (aiming) PlayPlayer(clips.aim, 0.55f, 1f); }
        private void OnReload(bool reloading) => PlayPlayer(reloading ? clips.crank : clips.loaded, reloading ? 0.7f : 0.9f, 1f);

        private static void Burst(ParticleSystem system, Vector3 point, Vector3 normal, int count, Color color, float size)
        {
            if (system == null || count <= 0) return;
            system.transform.SetPositionAndRotation(point + normal * 0.03f, Quaternion.LookRotation(normal));
            ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams { startColor = color, applyShapeToPosition = true };
            ParticleSystem.MainModule main = system.main;
            emit.startSize = main.startSize.constantMax * size;
            system.Emit(emit, count);
        }

        private void PlayAt(AudioClip clip, Vector3 point, float volume)
        {
            if (clip == null || impactVoices == null || impactVoices.Length == 0) return;
            AudioSource voice = impactVoices[nextVoice]; nextVoice = (nextVoice + 1) % impactVoices.Length;
            voice.transform.position = point; voice.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            voice.clip = clip; voice.volume = volume; voice.Play();
        }

        private void PlayPlayer(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || playerVoice == null) return;
            playerVoice.pitch = pitch + Random.Range(-pitchJitter, pitchJitter);
            playerVoice.PlayOneShot(clip, volume);
        }
    }
}
