using UnityEngine;

namespace BiteBack.Prototype
{
    public sealed class BiteBackZombie : MonoBehaviour
    {
        BiteBackGame game;
        CharacterController motor;
        Animator animator;
        BiteBackHitFlash hitFlash;
        float health, speed, nextAttack;
        bool dead = true;
        Vector3 waypoint;
        public void Initialize(BiteBackGame owner)
        {
            game = owner;
            motor = gameObject.AddComponent<CharacterController>();
            motor.height = 1.6f; motor.radius = .3f;
            motor.center = Vector3.up * .8f;
            motor.stepOffset = .15f; motor.skinWidth = .025f;
            animator = BiteBackVisuals.Character(transform, game.settings, game.settings.zombieMaterial);
            hitFlash = gameObject.AddComponent<BiteBackHitFlash>();
            hitFlash.Initialize(transform, game.Feedback.HitFlashMaterial);
            gameObject.SetActive(false);
        }
        public void Spawn(Vector3 position, int pressure)
        {
            motor.enabled = false;
            transform.position = position;
            health = 50 + Mathf.Min(pressure, 12) * 4;
            speed = Mathf.Min(3.6f, 1.8f + pressure * .1f);
            nextAttack = 0; dead = false; waypoint = position;
            ResetCombatFeedback();
            gameObject.SetActive(true);
            motor.enabled = true;
        }
        void Update()
        {
            if (dead || game == null || !game.IsPlaying) return;
            Vector3 player = game.Player.transform.position;
            Vector3 delta = player - transform.position; delta.y = 0;
            if (delta.sqrMagnitude < 1.05f * 1.05f)
            {
                if (Time.time >= nextAttack)
                {
                    nextAttack = Time.time + .9f;
                    RaycastHit hit;
                    if (!Physics.Linecast(transform.position + Vector3.up * .9f, player + Vector3.up * .9f,
                        out hit, ~0, QueryTriggerInteraction.Ignore) || hit.collider.GetComponentInParent<BiteBackPlayer>() == game.Player)
                        game.Player.TakeDamage(10);
                }
                Animate(0);
                return;
            }
            Vector3 toWaypoint = waypoint - transform.position; toWaypoint.y = 0;
            if (toWaypoint.sqrMagnitude < .1f * .1f)
            {
                waypoint = game.World.NextWaypoint(transform.position, player);
                toWaypoint = waypoint - transform.position; toWaypoint.y = 0;
            }
            Vector3 step = Vector3.ClampMagnitude(toWaypoint, speed * Time.deltaTime);
            motor.Move(step + Vector3.down * 10 * Time.deltaTime);
            if (step.sqrMagnitude > .00001f) transform.rotation = Quaternion.LookRotation(step.normalized);
            Animate(step.sqrMagnitude > .00001f ? 1 : 0);
        }
        void Animate(float value)
        { if (animator != null && animator.runtimeAnimatorController != null) animator.SetFloat("Speed", value); }
        public void Damage(float amount)
        {
            if (dead || !game.IsPlaying) return;
            health -= amount;
            if (health > 0) { hitFlash.Flash(game.Feedback.HitFlashSeconds); return; }
            dead = true;
            motor.enabled = false;
            game.ZombieKilled(transform.position);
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
        { dead = true; motor.enabled = false; gameObject.SetActive(false); }
    }
}
