using UnityEngine;

namespace BiteBack.Prototype
{
    // One bounded scan of the existing zombie pool, not FindObjects/OverlapSphere per frame.
    public sealed class BiteBackAutoAim : IBiteBackAutoTargets
    {
        readonly BiteBackGame game;
        readonly BiteBackZombie[] enemies;
        readonly BiteBackAutoTargetSelector selector;
        Vector3 origin;
        public int Count { get { return enemies.Length; } }

        public BiteBackAutoAim(BiteBackGame owner, BiteBackZombie[] pool)
        {
            game = owner; enemies = pool;
            var config = Resources.Load<BiteBackControlsSettings>("BiteBackControlsSettings");
            float range = config == null ? 16 : config.autoAimRange;
            float interval = config == null ? .12f : config.targetScanInterval;
            if (float.IsNaN(range) || float.IsInfinity(range)) range = 16;
            if (float.IsNaN(interval) || float.IsInfinity(interval)) interval = .12f;
            selector = new BiteBackAutoTargetSelector(Mathf.Clamp(range, 4, 32), Mathf.Clamp(interval, .06f, .5f));
        }

        public bool TryGetDirection(Vector3 shotOrigin, out Vector3 direction)
        {
            origin = shotOrigin;
            direction = Vector3.zero;
            int index = selector.Select(this, Time.time, game.IsPlaying && game.Preferences.AutomaticFire);
            if (index < 0) return false;
            direction = enemies[index].transform.position - origin;
            direction.y = 0;
            direction.Normalize();
            return true;
        }

        public bool TryGetDistanceSquared(int index, out float distanceSquared)
        {
            distanceSquared = 0;
            var enemy = enemies[index];
            if (enemy == null || !enemy.IsAlive || game.sceneCamera == null)
                return false;
            Vector3 viewport = game.sceneCamera.WorldToViewportPoint(enemy.transform.position + Vector3.up * .9f);
            if (viewport.z <= game.sceneCamera.nearClipPlane || viewport.z >= game.sceneCamera.farClipPlane ||
                viewport.x < 0 || viewport.x > 1 || viewport.y < 0 || viewport.y > 1) return false;
            Vector3 delta = enemy.transform.position - origin; delta.y = 0;
            distanceSquared = delta.sqrMagnitude;
            return true;
        }

        public bool HasLineOfFire(int index)
        {
            if (enemies[index] == null || !enemies[index].IsAlive) return false;
            Vector3 delta = enemies[index].transform.position - origin; delta.y = 0;
            float distance = delta.magnitude;
            if (distance <= .05f) return false;
            RaycastHit hit;
            // Same origin, height, collision mask and trigger policy as the real bullet.
            return Physics.Raycast(origin, delta / distance, out hit, distance + .35f, ~0, QueryTriggerInteraction.Ignore) &&
                hit.collider.GetComponentInParent<BiteBackZombie>() == enemies[index];
        }

        public void Reset() { selector.Reset(); }
    }
}
