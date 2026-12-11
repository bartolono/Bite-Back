using UnityEngine;

namespace BiteBack.Prototype
{
    public sealed class BiteBackZombie : MonoBehaviour
    {
        BiteBackGame game;
        CharacterController motor;
        Animator animator;
        BiteBackHitFlash hitFlash;
        Transform visualRoot;
        float health, maxHealth, speed, nextAttack, attackInterval;
        BiteBackHealthBarState healthBar;
        int attackDamage, killPoints;
        float nextPath, progressCheckAt, recoveringUntil;
        int agentId, routeBias;
        bool dead = true;
        Vector3 waypoint, progressAnchor;
        public BiteBackZombieType Type { get; private set; }
        public int SpawnRevision { get; private set; }
        public float ExpectedVisualHeight { get; private set; } = 1.65f;
        public bool IsAlive { get { return !dead && isActiveAndEnabled && motor != null && motor.enabled; } }
        public BiteBackHealthBarFrame GetHealthBarFrame(double gameTime) { return healthBar.Evaluate(gameTime); }
        public void Initialize(BiteBackGame owner, int index)
        {
            game = owner;
            agentId = index;
            motor = gameObject.AddComponent<CharacterController>();
            motor.height = 1.6f; motor.radius = .3f;
            motor.center = Vector3.up * .8f;
            motor.stepOffset = .15f; motor.skinWidth = .025f;
            // Scale a non-animated wrapper; preserve the repaired FBX rig and normalization.
            visualRoot = new GameObject("Zombie Appearance").transform;
            visualRoot.SetParent(transform, false);
            animator = BiteBackVisuals.Character(visualRoot, game.settings, game.settings.zombieMaterial);
            hitFlash = gameObject.AddComponent<BiteBackHitFlash>();
            hitFlash.Initialize(visualRoot, game.Feedback.HitFlashMaterial);
            gameObject.SetActive(false);
        }
        public void Spawn(Vector3 position, BiteBackZombieSpawn spawn)
        {
            motor.enabled = false;
            transform.position = position;
            Type = spawn.Type; killPoints = spawn.KillPoints;
            ExpectedVisualHeight = 1.65f * spawn.HeightScale;
            visualRoot.localScale = new Vector3(spawn.WidthScale, spawn.HeightScale, spawn.WidthScale);
            motor.height = 1.6f * spawn.HeightScale;
            motor.center = Vector3.up * (motor.height * .5f);
            motor.radius = spawn.CollisionRadius;
            var stats = spawn.Stats;
            health = maxHealth = stats.Health; speed = stats.Speed;
            healthBar.Reset(); SpawnRevision++;
            attackDamage = stats.Damage; attackInterval = stats.AttackInterval;
            nextAttack = 0; dead = false; waypoint = position;
            nextPath = 0; recoveringUntil = 0; routeBias = agentId;
            progressAnchor = position; progressCheckAt = Time.time + .8f + agentId * .01f;
            ResetCombatFeedback();
            hitFlash.SetBaseMaterial(game.ZombieMaterial(Type));
            if (animator != null)
                animator.speed = Type == BiteBackZombieType.Runner ? 1.2f : Type == BiteBackZombieType.Brute ? .85f : 1;
            gameObject.SetActive(true);
            motor.enabled = true;
            // Separation handles the crowd. Keep collisions with the player and city intact.
            // Reapply on every pool activation because collision ignores are runtime state.
            foreach (var other in game.Zombies)
                if (other != null && other != this && other.IsAlive)
                    Physics.IgnoreCollision(motor, other.motor, true);
            Animate(0);
        }
        void Update()
        {
            if (dead || game == null || !game.IsPlaying) return;
            float dt = Mathf.Min(Time.deltaTime, .1f);
            if (dt <= 0) return;
            // Recheck the safety ceiling if the player's configured speed changes during this run.
            float movementSpeed = Mathf.Min(speed, BiteBackZombieTypeDirector.PlayerSpeedLimit(game.settings.playerSpeed));
            Vector3 position = transform.position;
            Vector3 player = game.Player.transform.position;
            Vector3 delta = player - position; delta.y = 0;
            if (delta.sqrMagnitude < 1.05f * 1.05f && CanHitPlayer(position, player))
            {
                Face(delta, dt);
                if (Time.time >= nextAttack)
                {
                    nextAttack = Time.time + attackInterval;
                    game.Player.TakeDamage(attackDamage);
                }
                progressAnchor = position; progressCheckAt = Time.time + .8f;
                Animate(0);
                return;
            }
            // A blocked attack still pursues the player rather than standing behind a wall.
            bool recovering = Time.time < recoveringUntil;
            Vector3 toWaypoint = waypoint - position; toWaypoint.y = 0;
            if (Time.time >= nextPath || toWaypoint.sqrMagnitude < .18f * .18f)
            {
                waypoint = game.World.NextWaypoint(position, player, routeBias, recovering);
                nextPath = Time.time + .18f + (agentId % 5) * .02f;
                toWaypoint = waypoint - position; toWaypoint.y = 0;
            }
            var origin = new BiteBackNavPoint(position.x, position.z);
            var separation = new BiteBackNavPoint();
            foreach (var other in game.Zombies)
            {
                if (other == null || other == this || !other.IsAlive) continue;
                Vector3 otherPosition = other.transform.position;
                separation += BiteBackNavigation.Separation(agentId, origin, other.agentId,
                    new BiteBackNavPoint(otherPosition.x, otherPosition.z));
            }
            var proposed = BiteBackNavigation.Steer(new BiteBackNavPoint(toWaypoint.x, toWaypoint.z),
                separation, movementSpeed * dt, agentId, recovering);
            var step = game.World.Navigation.ConstrainStep(origin, proposed);
            motor.Move(new Vector3(step.X, -10 * dt, step.Z));
            Vector3 actual = transform.position - position; actual.y = 0;
            Face(actual, dt);
            Animate(Mathf.Clamp01(actual.magnitude / Mathf.Max(.001f, movementSpeed * dt)));
            if (Time.time >= progressCheckAt)
            {
                Vector3 progress = transform.position - progressAnchor; progress.y = 0;
                if (progress.sqrMagnitude < .25f * .25f)
                {
                    routeBias++;
                    nextPath = 0;
                    recoveringUntil = Time.time + .6f;
                }
                progressAnchor = transform.position;
                progressCheckAt = Time.time + .8f;
            }
        }
        bool CanHitPlayer(Vector3 position, Vector3 player)
        {
            RaycastHit hit;
            return !Physics.Linecast(position + Vector3.up * .9f, player + Vector3.up * .9f,
                out hit, ~0, QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<BiteBackPlayer>() == game.Player;
        }
        void Face(Vector3 direction, float dt)
        {
            if (direction.sqrMagnitude > .00001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), 540 * dt);
        }
        void Animate(float value)
        { if (animator != null && animator.runtimeAnimatorController != null) animator.SetFloat("Speed", value); }
        public void Damage(float amount)
        {
            if (dead || !game.IsPlaying || amount <= 0 || float.IsNaN(amount) || float.IsInfinity(amount)) return;
            health -= amount;
            if (health > 0)
            {
                healthBar.Reveal(health, maxHealth, Time.time);
                hitFlash.Flash(game.Feedback.HitFlashSeconds);
                return;
            }
            healthBar.Reset();
            dead = true;
            motor.enabled = false;
            game.ZombieKilled(transform.position, killPoints);
            gameObject.SetActive(false);
        }
        public void Damage(float amount, Vector3 point, Vector3 normal)
        {
            if (dead || !game.IsPlaying) return;
            game.Feedback.ZombieHit(point, normal);
            Damage(amount);
        }
        public void ResetCombatFeedback()
        { if (hitFlash != null) hitFlash.Restore(); }
        public void Despawn()
        { dead = true; healthBar.Reset(); motor.enabled = false; Animate(0); gameObject.SetActive(false); }
    }
}
