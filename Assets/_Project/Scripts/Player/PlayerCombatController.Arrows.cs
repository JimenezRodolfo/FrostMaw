using Abyss.Core;
using UnityEngine;
namespace Abyss.Player
{
    public sealed partial class PlayerCombatController
    {
        private struct Arrow { public bool active; public Vector3 position, velocity; public float remaining, stuck; public CombatWeapon weapon; }
        private Arrow[] projectiles;
        private int FreeArrow()
        {
            int oldestStuck = -1; float least = float.PositiveInfinity;
            for (int i = 0; i < projectiles.Length; i++)
            {
                if (projectiles[i].active) continue;
                if (projectiles[i].stuck <= 0f) return i;
                if (projectiles[i].stuck < least) { least = projectiles[i].stuck; oldestStuck = i; } // recycle the bolt that would vanish first
            }
            return oldestStuck;
        }
        private void LaunchArrow(int index, Vector3 origin, Vector3 direction, CombatWeapon weapon)
        {
            projectiles[index] = new Arrow { active = true, stuck = 0f, position = origin, velocity = direction * balance.ArrowSpeed, remaining = balance.ArrowLifetime, weapon = weapon };
            arrowVisuals[index].enabled = true; arrowVisuals[index].SetPosition(0, origin); arrowVisuals[index].SetPosition(1, origin);
        }
        private void ClearArrows()
        {
            if (projectiles == null) return;
            for (int i = 0; i < projectiles.Length; i++) { projectiles[i].active = false; projectiles[i].stuck = 0f; arrowVisuals[i].enabled = false; }
        }
        private void SimulateArrows(float delta)
        {
            if (projectiles == null || delta <= 0f) return;
            for (int i = 0; i < projectiles.Length; i++)
            {
                Arrow arrow = projectiles[i];
                if (!arrow.active)
                {
                    if (arrow.stuck > 0f) { arrow.stuck -= delta; projectiles[i] = arrow; if (arrow.stuck <= 0f) arrowVisuals[i].enabled = false; }
                    continue;
                }
                float step = Mathf.Min(delta, arrow.remaining); Vector3 next = arrow.position + arrow.velocity * step + Vector3.down * (0.5f * balance.ArrowGravity * step * step);
                Vector3 flight = next - arrow.position; bool impact = NearestHit(arrow.position, flight.normalized, flight.magnitude, out RaycastHit hit);
                bool stick = false;
                if (impact)
                {
                    if (registry.TryGet(hit.collider, out IDamageable target))
                    {
                        if (target.IsAlive)
                        {
                            float applied = ApplyHit(target, arrow.weapon, out bool execution);
                            if (applied > 0f && !execution) loadout.WearWeapon(arrow.weapon, balance.WeaponWear);
                            if (applied > 0f) events.RaiseCombatImpacted(new CombatImpact(hit.point, hit.normal, applied, ImpactSurface.Target, true, execution, !target.IsAlive, false));
                        }
                    }
                    else { stick = balance.BoltStickSeconds > 0f; events.RaiseCombatImpacted(new CombatImpact(hit.point, hit.normal, 0f, ImpactSurface.World, true, false, false, false)); }
                    next = hit.point;
                }
                if (stick) // bolt buries its tip in terrain and stays visible for a while
                {
                    Vector3 along = flight.sqrMagnitude > Mathf.Epsilon ? flight.normalized : arrow.velocity.normalized;
                    arrowVisuals[i].SetPosition(0, next - along * BoltLength); arrowVisuals[i].SetPosition(1, next + along * BoltBuried);
                }
                else { arrowVisuals[i].SetPosition(0, arrow.position); arrowVisuals[i].SetPosition(1, next); }
                arrow.position = next; arrow.velocity += Vector3.down * balance.ArrowGravity * step; arrow.remaining -= step;
                arrow.active = !impact && arrow.remaining > 0f; arrow.stuck = stick ? balance.BoltStickSeconds : 0f;
                projectiles[i] = arrow; arrowVisuals[i].enabled = arrow.active || stick;
            }
        }
    }
}
