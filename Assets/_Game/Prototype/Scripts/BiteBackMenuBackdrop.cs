using UnityEngine;

namespace BiteBack.Prototype
{
    // Cosmetic actors only: no Zombie, health, collision, combat, score or reward components.
    // This small pool uses a fresh preview city on each menu visit and is hidden before a run starts.
    public sealed class BiteBackMenuBackdrop : MonoBehaviour
    {
        const int WalkerCount = 8;
        const float TravelRadius = 24;
        const float CameraLoopSeconds = 40;
        BiteBackGame game;
        Transform pool;
        Walker[] walkers;
        Vector3 anchor;
        float clock;
        bool active, suspended, focused = true, applicationPaused;

        sealed class Walker
        {
            public Transform Root;
            public Animator Animator;
            public BiteBackImportedAnimation Imported;
            public Vector3 Target;
            public float Speed, Wait;
            public bool Placed, Moving;
        }

        public void Initialize(BiteBackGame owner)
        {
            game = owner;
            pool = new GameObject("Menu zombie walkers").transform;
            pool.SetParent(transform, false);
            walkers = new Walker[WalkerCount];
            for (int i = 0; i < walkers.Length; i++)
            {
                var root = new GameObject("Menu walker " + i).transform;
                root.SetParent(pool, false);
                var animator = BiteBackVisuals.Character(root, game.settings, game.settings.zombieMaterial);
                var pose = BiteBackHumanoidPose.Attach(animator, root);
                walkers[i] = new Walker { Root = root, Animator = animator,
                    Imported = BiteBackImportedAnimation.Attach(animator, pose, false), Speed = .65f + i * .045f };
                root.gameObject.SetActive(false);
            }
            // Character() initializes the Animator and measures its evaluated pose while active.
            // Hide only after construction; nothing is rendered between these synchronous calls.
            pool.gameObject.SetActive(false);
        }

        public void Enter(Vector3 center)
        {
            anchor = new Vector3(center.x, 0, center.z); clock = 0; active = true; suspended = false;
            pool.gameObject.SetActive(true);
            game.World.UpdateTarget(anchor);
            for (int i = 0; i < walkers.Length; i++)
            {
                var walker = walkers[i];
                walker.Placed = false; walker.Moving = false; walker.Wait = i * .15f;
                walker.Root.gameObject.SetActive(false);
                if (walker.Imported != null) walker.Imported.Stop();
                if (walker.Animator != null) walker.Animator.speed = 1;
            }
            // All placement happens before the new menu is shown, never on a later visible frame.
            foreach (var walker in walkers) PlaceWalker(walker);
            PositionCamera();
        }

        public void Exit()
        {
            active = false;
            if (pool != null) pool.gameObject.SetActive(false);
        }

        // Called by Game.LateUpdate, so the player-follow camera cannot overwrite this camera.
        public void Tick(float deltaTime)
        {
            if (!active || game == null || game.State != PrototypeState.Menu) return;
            bool blocked = !focused || applicationPaused || game.IsTransitioning ||
                (game.Ads != null && game.Ads.IsShowing) || (game.Store != null && game.Store.CheckoutOpen) || AudioListener.pause;
            Suspend(blocked);
            if (blocked || deltaTime <= 0 || float.IsNaN(deltaTime) || float.IsInfinity(deltaTime)) return;
            float dt = Mathf.Min(deltaTime, .05f);
            clock = (clock + dt) % CameraLoopSeconds;
            // A small continuous loop keeps the city in view without endless chunk allocations.
            var focus = Focus();
            game.World.UpdateTarget(focus);
            foreach (var walker in walkers) TickWalker(walker, dt);
            PositionCamera();
        }

        Vector3 Focus()
        {
            float angle = clock * (Mathf.PI * 2 / CameraLoopSeconds);
            return anchor + new Vector3(Mathf.Sin(angle) * 8, 0, (1 - Mathf.Cos(angle)) * 5);
        }

        void PositionCamera()
        {
            game.sceneCamera.transform.position = Focus() + Vector3.up * .8f - game.sceneCamera.transform.forward * 32;
        }

        void Suspend(bool value)
        {
            if (suspended == value) return;
            suspended = value;
            foreach (var walker in walkers)
                if (walker.Animator != null) walker.Animator.speed = value ? 0 : 1;
        }

        void PlaceWalker(Walker walker)
        {
            for (int attempt = 0; attempt < 4; attempt++)
            {
                Vector3 point;
                if (!game.World.RandomFree(anchor, 3, 18, null, out point)) return;
                bool crowded = false;
                foreach (var other in walkers)
                    if (other != walker && other.Placed && (point - other.Root.position).sqrMagnitude < 2.25f)
                    { crowded = true; break; }
                if (crowded) continue;
                walker.Root.position = point; walker.Placed = true;
                walker.Root.gameObject.SetActive(true);
                Animate(walker, 0);
                return;
            }
        }

        void TickWalker(Walker walker, float dt)
        {
            if (!walker.Placed) return;
            if (walker.Wait > 0) { walker.Wait -= dt; return; }
            if (!walker.Moving)
            {
                var position = walker.Root.position;
                for (int attempt = 0; attempt < 4; attempt++)
                {
                    Vector3 target;
                    if (!game.World.RandomFree(position, 3, 10, null, out target) ||
                        (target - anchor).sqrMagnitude > TravelRadius * TravelRadius) continue;
                    if (!game.World.Navigation.ClearPath(Point(position), Point(target))) continue;
                    walker.Target = target; walker.Moving = true; break;
                }
                if (!walker.Moving) { walker.Wait = 1; return; }
            }
            Vector3 from = walker.Root.position;
            Vector3 direction = walker.Target - from; direction.y = 0;
            float length = direction.magnitude;
            if (length <= .08f) { Rest(walker); return; }
            Vector3 desired = direction / length * Mathf.Min(length, walker.Speed * dt);
            var step = game.World.Navigation.ConstrainStep(Point(from), Point(desired));
            var movement = new Vector3(step.X, 0, step.Z);
            if (movement.sqrMagnitude < .000001f) { Rest(walker); return; }
            walker.Root.position = from + movement;
            walker.Root.rotation = Quaternion.RotateTowards(walker.Root.rotation, Quaternion.LookRotation(direction), 100 * dt);
            Animate(walker, movement.magnitude / dt);
        }

        static BiteBackNavPoint Point(Vector3 point) { return new BiteBackNavPoint(point.x, point.z); }
        static void Rest(Walker walker)
        {
            walker.Moving = false; walker.Wait = .8f; Animate(walker, 0);
        }
        static void Animate(Walker walker, float speed)
        {
            if (walker.Animator != null && walker.Animator.enabled && walker.Animator.runtimeAnimatorController != null)
                walker.Animator.SetFloat("Speed", speed > .01f ? 1 : 0);
            if (walker.Imported != null) walker.Imported.SetZombieMovement(speed);
        }
        void OnApplicationFocus(bool value) { focused = value; }
        void OnApplicationPause(bool value) { applicationPaused = value; }
    }
}
