using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace BiteBack.Prototype
{
    public sealed class BiteBackPlayer : MonoBehaviour
    {
        BiteBackGame game;
        CharacterController motor;
        Animator animator;
        BiteBackHumanoidPose handPose;
        BiteBackImportedAnimation importedAnimation;
        BiteBackWeaponGrip weaponGrip;
        BiteBackHitFlash hitFlash;
        Transform holder;
        GameObject gun;
        WeaponSpec weapon;
        float nextShot, reloadLeft, reloadDuration, invulnerableUntil, boostUntil;
        float recoil;
        static readonly Vector3 HolderPosition = new Vector3(.10f, .79f, .22f);
        int ammo;
        public int Health { get; private set; } = 100;
        public int Ammo { get { return ammo; } }
        public int Magazine { get { return weapon == null ? 0 : weapon.magazine; } }
        public bool Reloading { get { return reloadLeft > 0; } }
        public float ReloadRemaining { get { return Mathf.Max(0, reloadLeft); } }
        public float ReloadProgress { get { return Reloading && reloadDuration > 0 ? Mathf.Clamp01(1 - reloadLeft / reloadDuration) : 1; } }
        public float BoostRemaining { get { return Mathf.Max(0, boostUntil - Time.time); } }
        Vector3 ShotOrigin { get { return transform.position + Vector3.up * .9f; } }

        public void Initialize(BiteBackGame owner)
        {
            game = owner;
            motor = gameObject.AddComponent<CharacterController>();
            motor.height = 1.7f; motor.radius = .33f;
            motor.center = new Vector3(0, .85f, 0);
            motor.stepOffset = .2f; motor.skinWidth = .035f;
            animator = BiteBackVisuals.Character(transform, game.settings, game.settings.playerMaterial);
            handPose = BiteBackHumanoidPose.Attach(animator, transform);
            importedAnimation = BiteBackImportedAnimation.Attach(animator, handPose, true);
            hitFlash = gameObject.AddComponent<BiteBackHitFlash>();
            hitFlash.Initialize(transform, game.Feedback.HitFlashMaterial);
            // Capture the body after the hit-flash cache, before adding the replaceable weapon.
            gameObject.AddComponent<BiteBackPlayerVisibility>().Initialize(game);
            holder = new GameObject("Weapon Holder").transform;
            holder.SetParent(transform, false);
            holder.localPosition = HolderPosition;
        }
        public void ResetPlayer(WeaponSpec selected)
        {
            motor.enabled = false;
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            motor.enabled = true;
            Health = 100; boostUntil = 0; invulnerableUntil = 0; nextShot = 0; reloadLeft = 0;
            weapon = selected; ammo = weapon.magazine;
            ResetCombatFeedback();
            if (gun != null) { gun.SetActive(false); Destroy(gun); }
            gun = BiteBackVisuals.Model(weapon.model, holder, game.settings.weaponMaterial, .32f, .85f, .85f);
            weaponGrip = BiteBackWeaponGrip.ForModel(gun != null && weapon.model != null ? weapon.model.name : null);
            if (gun == null)
            {
                gun = new GameObject("Weapon placeholder");
                gun.transform.SetParent(holder, false);
                BiteBackVisuals.Primitive("Blaster placeholder", PrimitiveType.Cube, gun.transform,
                    Vector3.zero, new Vector3(.18f, .18f, .65f), game.settings.weaponMaterial);
            }
            gun.transform.localRotation = Quaternion.Euler(game.settings.weaponRotation) * weaponGrip.VisualRotation;
            if (handPose != null) handPose.HoldWeapon(gun.transform, weaponGrip);
            SetAnimation(0);
        }
        public void SetAnimation(float speed)
        {
            if (animator != null && animator.runtimeAnimatorController != null) animator.SetFloat("Speed", speed);
        }
        void Update()
        {
            if (game == null || !game.IsPlaying) return;
            recoil = Mathf.MoveTowards(recoil, 0, Time.deltaTime * .7f);
            ApplyRecoil();
            Vector2 move = game.UI.MoveStick.Value;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                move.x += (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
                move.y += (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0);
                if (keyboard.rKey.wasPressedThisFrame) Reload();
                if (keyboard.gKey.wasPressedThisFrame) game.ThrowGrenade();
            }
            move = Vector2.ClampMagnitude(move, 1);
            Vector3 right = game.sceneCamera.transform.right;
            right.y = 0; right.Normalize();
            Vector3 forward = game.sceneCamera.transform.forward;
            forward.y = 0; forward.Normalize();
            Vector3 movement = right * move.x + forward * move.y;
            motor.Move((movement * game.settings.playerSpeed + Vector3.down * 10) * Time.deltaTime);
            SetAnimation(move.magnitude);

            bool firing;
            Vector3 aim;
            if (game.Preferences.AutomaticFire)
            {
                firing = game.AutoAim.TryGetDirection(ShotOrigin, out aim);
                if (!firing) aim = movement.sqrMagnitude > .01f ? movement.normalized : transform.forward;
                // Reload even when the last enemy died on the last bullet.
                if (ammo <= 0 && reloadLeft <= 0) Reload();
            }
            else aim = ManualAim(right, forward, keyboard, out firing);
            if (aim.sqrMagnitude > .01f) transform.rotation = Quaternion.LookRotation(aim, Vector3.up);
            if (reloadLeft > 0)
            {
                reloadLeft -= Time.deltaTime;
                if (reloadLeft <= 0)
                {
                    if (importedAnimation != null) importedAnimation.Stop();
                    ammo = weapon.magazine;
                    game.Feedback.ReloadCompleted();
                }
                else if (importedAnimation != null) importedAnimation.SampleReload(reloadLeft, reloadDuration);
            }
            if (firing && reloadLeft <= 0 && Time.time >= nextShot) Shoot();
        }
        Vector3 ManualAim(Vector3 right, Vector3 forward, Keyboard keyboard, out bool firing)
        {
            Vector2 stick = game.UI.AimStick.Value;
            firing = stick.sqrMagnitude > .04f;
            Vector3 aim = transform.forward;
            if (firing) aim = (right * stick.x + forward * stick.y).normalized;
            else if (!Application.isMobilePlatform && Mouse.current != null)
            {
                Ray ray = game.sceneCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
                float distance;
                if (new Plane(Vector3.up, ShotOrigin).Raycast(ray, out distance))
                {
                    Vector3 delta = ray.GetPoint(distance) - ShotOrigin;
                    if (delta.sqrMagnitude > .04f) aim = delta.normalized;
                }
                firing = Mouse.current.leftButton.isPressed &&
                    (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject());
            }
            if (keyboard != null && keyboard.spaceKey.isPressed) firing = true;
            return aim;
        }
        void Shoot()
        {
            if (ammo <= 0) { Reload(); return; }
            ammo--;
            nextShot = Time.time + 1 / Mathf.Max(.1f, weapon.shotsPerSecond);
            Vector3 origin = ShotOrigin;
            recoil = weapon.pellets > 1 ? .11f : weapon.shotsPerSecond >= 6 ? .045f : .07f;
            ApplyRecoil();
            Vector3 muzzle = gun.transform.TransformPoint(weaponGrip.Muzzle);
            game.Feedback.WeaponFired(weapon, muzzle, transform.forward);
            for (int i = 0; i < weapon.pellets; i++)
            {
                Vector3 direction = Quaternion.Euler(0, Random.Range(-weapon.spread, weapon.spread), 0) * transform.forward;
                Vector3 end = origin + direction * 32;
                RaycastHit hit;
                if (Physics.Raycast(origin, direction, out hit, 32, ~0, QueryTriggerInteraction.Ignore))
                {
                    end = hit.point;
                    var zombie = hit.collider.GetComponentInParent<BiteBackZombie>();
                    if (zombie != null) zombie.Damage(weapon.damage * (BoostRemaining > 0 ? 1.5f : 1), hit.point, hit.normal);
                    else game.Feedback.SurfaceHit(hit.point, hit.normal);
                }
                game.Trace(muzzle, end);
            }
        }
        public void Reload()
        {
            if (!game.IsPlaying || reloadLeft > 0 || ammo >= weapon.magazine) return;
            reloadLeft = weapon.reloadSeconds;
            reloadDuration = reloadLeft;
            if (importedAnimation != null) importedAnimation.BeginReload(weapon, holder);
            game.Feedback.ReloadStarted();
        }
        void ApplyRecoil()
        {
            holder.localPosition = HolderPosition - Vector3.forward * recoil;
            holder.localRotation = Quaternion.Euler(-recoil * 45, 0, 0);
        }
        public void ResetCombatFeedback()
        {
            if (importedAnimation != null) importedAnimation.Stop();
            recoil = 0;
            if (holder != null) ApplyRecoil();
            if (hitFlash != null) hitFlash.Restore();
            game.Feedback.CancelReload();
        }
        public void TakeDamage(int amount)
        {
            if (!game.IsPlaying || Time.time < invulnerableUntil || Health <= 0) return;
            Health = Mathf.Max(0, Health - amount);
            invulnerableUntil = Time.time + .45f;
            game.UI.FlashDamage();
            if (Health == 0) game.EndRun();
            else
            {
                hitFlash.Flash(game.Feedback.HitFlashSeconds);
                game.Feedback.PlayerHit(transform.position);
            }
        }
        public void Heal() { Health = Mathf.Min(100, Health + 30); }
        public void Boost() { boostUntil = Time.time + 10; }
    }
}
