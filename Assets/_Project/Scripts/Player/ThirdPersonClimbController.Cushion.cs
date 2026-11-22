using Abyss.Core;
using UnityEngine;

namespace Abyss.Player
{
    /// <summary>Soft landings: falling into a deep snow drift or through a tree canopy absorbs speed and part of the fall
    /// height (so the damage on landing is reduced, not removed) and raises an impact event for sound, particles and shake.
    /// Wading through a drift slows the explorer down.</summary>
    public sealed partial class ThirdPersonClimbController
    {
        private readonly Collider[] cushionHits = new Collider[8];
        private Collider currentCushion;
        private float nextDriftPuff;

        /// <summary>Whether the explorer is inside a deep snow drift.</summary>
        public bool InSnowDrift { get; private set; }

        private void TickCushions()
        {
            float half = capsule.height * 0.5f - capsule.radius;
            Vector3 centre = transform.position + capsule.center;
            int count = Physics.OverlapCapsuleNonAlloc(centre + Vector3.down * half, centre + Vector3.up * half, capsule.radius + 0.1f,
                cushionHits, 1 << Constants.SoftLandingLayer, QueryTriggerInteraction.Collide);
            bool drift = false, stillInside = false, flowers = false;
            for (int i = 0; i < count; i++)
            {
                if (!SoftCushion.TryGet(cushionHits[i], out SoftCushion cushion)) continue;
                if (cushion.Kind == CushionKind.SnowDrift) drift = true;
                if (cushion.Kind == CushionKind.FlowerBed || cushion.Kind == CushionKind.SandPile) flowers = true;
                if (cushionHits[i] == currentCushion) { stillInside = true; continue; }
                float impact = mode == TraversalMode.Sliding ? slideVelocity.magnitude : -verticalSpeed;
                if (mode == TraversalMode.Grounded || impact < balance.CushionMinSpeed) continue;
                AbsorbFall(cushion.Kind, impact);
                currentCushion = cushionHits[i]; stillInside = true;
            }
            if (!stillInside) currentCushion = null;
            InSnowDrift = drift;
            if (flowers && mode == TraversalMode.Airborne) // the explorer sinks gently through the blooms: the whole fall is forgiven
            {
                verticalSpeed = Mathf.Max(verticalSpeed, -balance.FlowerSinkSpeed);
                fallPeakY = transform.position.y;
            }
        }

        private void AbsorbFall(CushionKind kind, float impact)
        {
            bool snow = kind == CushionKind.SnowDrift;
            bool bloom = kind == CushionKind.FlowerBed || kind == CushionKind.SandPile;
            float keep = bloom ? balance.FlowerSpeedKeep : snow ? balance.DriftSpeedKeep : balance.CanopySpeedKeep;
            if (mode == TraversalMode.Sliding) slideVelocity *= Mathf.Lerp(keep, 1f, 0.4f);
            else { verticalSpeed *= keep; planarVelocity *= Mathf.Lerp(keep, 1f, 0.5f); }
            float y = transform.position.y, height = Mathf.Max(0f, fallPeakY - y);
            fallPeakY = y + height * (bloom ? 0f : snow ? balance.DriftFallScale : balance.CanopyFallScale); // the landing computes reduced damage from this
            events?.RaiseCushionImpact(transform.position + Vector3.up, kind, Mathf.Clamp01(impact / balance.CushionFullSpeed));
        }

        private void TickDriftPuff(float planarSpeed)
        {
            if (!InSnowDrift || planarSpeed < 1.2f || Time.time < nextDriftPuff) return;
            nextDriftPuff = Time.time + balance.SlopeSprayInterval * 2.4f;
            events?.RaiseSlideSpray(transform.position + Vector3.up * 0.4f, Mathf.Clamp01(planarSpeed / balance.SprintSpeed) * 0.6f);
        }
    }
}
