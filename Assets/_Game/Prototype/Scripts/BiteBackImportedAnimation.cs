using System;
using UnityEngine;

namespace BiteBack.Prototype
{
    // The existing controller still drives locomotion. A masked upper-body layer
    // samples a one-shot from gameplay time; it never sends damage/ammo events.
    [DefaultExecutionOrder(100)]
    public sealed class BiteBackImportedAnimation : MonoBehaviour
    {
        public const string LayerName = "BiteBack Imported";
        public const string TimeParameter = "BiteBack Clip Time";
        public const string PistolState = "Pistol Reload";
        public const string ShotgunState = "Shotgun Reload";
        public const string RifleState = "Rifle Reload";
        public const string AttackState = "Zombie Attack";
        public const string WalkRateParameter = "BiteBack Walk Rate";

        Animator animator;
        BiteBackHumanoidPose pose;
        BiteBackImportedAnimationSettings settings;
        RuntimeAnimatorController controller;
        Transform hand, holder;
        Vector3 handOffset, holderHome;
        Quaternion handRotation, holderRotation;
        bool player, active, hasWalkRate;
        int layer;
        public float Weight { get; private set; }

        public static BiteBackImportedAnimation Attach(Animator animator, BiteBackHumanoidPose pose, bool player)
        {
            var settings = Resources.Load<BiteBackImportedAnimationSettings>(BiteBackImportedAnimationSettings.ResourceName);
            if (settings == null || animator == null || !animator.enabled || !animator.isHuman ||
                animator.runtimeAnimatorController == null || animator.runtimeAnimatorController != settings.sourceController)
                return null;
            var controller = player ? settings.playerController : settings.zombieController;
            if (controller == null) return null;
            var hand = player ? animator.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (player && hand == null) return null;
            var original = animator.runtimeAnimatorController;
            animator.runtimeAnimatorController = controller;
            int layer = animator.GetLayerIndex(LayerName);
            bool parameterFound = false;
            bool walkRateFound = false;
            foreach (var parameter in animator.parameters)
            {
                if (parameter.name == TimeParameter && parameter.type == AnimatorControllerParameterType.Float)
                    parameterFound = true;
                if (parameter.name == WalkRateParameter && parameter.type == AnimatorControllerParameterType.Float)
                    walkRateFound = true;
            }
            if (layer < 1 || !parameterFound)
            { animator.runtimeAnimatorController = original; return null; }

            var result = animator.gameObject.AddComponent<BiteBackImportedAnimation>();
            result.animator = animator; result.pose = pose; result.settings = settings;
            result.controller = controller; result.player = player; result.hand = hand; result.layer = layer;
            result.hasWalkRate = !player && walkRateFound;
            if (result.hasWalkRate) animator.SetFloat(WalkRateParameter, 1);
            animator.SetLayerWeight(layer, 0);
            return result;
        }

        bool Available
        {
            get { return settings != null && animator != null && animator.enabled &&
                animator.runtimeAnimatorController == controller &&
                (player ? settings.playerReload : settings.zombieAttack); }
        }

        bool Begin(string state)
        {
            Stop();
            if (!Available) return false;
            int hash = Animator.StringToHash(LayerName + "." + state);
            if (!animator.HasState(layer, hash)) return false;
            animator.SetFloat(TimeParameter, 0);
            animator.Play(hash, layer, 0);
            active = true;
            return true;
        }

        public static string ReloadState(WeaponSpec weapon)
        {
            if (weapon != null && weapon.pellets > 1) return ShotgunState;
            // Fire-rate upgrades must not turn a pistol into a rifle animation.
            if (weapon != null && weapon.model != null &&
                weapon.model.name.IndexOf("blaster-n", StringComparison.OrdinalIgnoreCase) >= 0) return RifleState;
            return PistolState;
        }

        public void BeginReload(WeaponSpec weapon, Transform weaponHolder)
        {
            if (!player || weaponHolder == null || hand == null || !Begin(ReloadState(weapon))) return;
            holder = weaponHolder;
            holderHome = holder.localPosition; holderRotation = holder.localRotation;
            handOffset = hand.InverseTransformPoint(holder.position);
            handRotation = Quaternion.Inverse(hand.rotation) * holder.rotation;
        }

        public void SampleReload(float remaining, float duration)
        {
            if (!player || !active) return;
            if (!Available || remaining <= 0) { Stop(); return; }
            // Player.Update has restored the normal recoil/grip transform for this frame.
            holderHome = holder.localPosition; holderRotation = holder.localRotation;
            Sample(BiteBackAnimationTiming.Reload(remaining, duration));
        }

        public void BeginAttack() { if (!player) Begin(AttackState); }
        public void SetZombieMovement(float metresPerSecond)
        {
            if (!hasWalkRate || animator == null || !animator.enabled || settings == null ||
                animator.runtimeAnimatorController != controller) return;
            animator.SetFloat(WalkRateParameter, BiteBackAnimationTiming.ZombieWalkRate(
                metresPerSecond, settings.zombieWalkReferenceSpeed, animator.speed));
        }
        public void SampleAttack(BiteBackMeleeAttack attack, double now)
        {
            if (player || !active) return;
            if (!Available || !attack.IsActive) { Stop(); return; }
            Sample(attack.ImportedPose(now, settings.zombieContactTime));
        }

        void Sample(BiteBackClipSample frame)
        {
            Weight = frame.Weight;
            animator.SetFloat(TimeParameter, frame.Time);
            animator.SetLayerWeight(layer, Weight);
            if (pose != null) pose.SetImportedWeight(Weight);
        }

        void LateUpdate()
        {
            if (!active || !player || holder == null || Weight <= 0 || Time.deltaTime <= 0) return;
            // Keep the gun in the animated right hand without making it an IK target
            // inside the skeleton. The captured grip offset preserves each weapon's axes.
            var parent = holder.parent;
            Vector3 home = parent != null ? parent.TransformPoint(holderHome) : holderHome;
            Quaternion rotation = parent != null ? parent.rotation * holderRotation : holderRotation;
            holder.SetPositionAndRotation(Vector3.Lerp(home, hand.TransformPoint(handOffset), Weight),
                Quaternion.Slerp(rotation, hand.rotation * handRotation, Weight));
        }

        public void Stop()
        {
            active = false; Weight = 0;
            if (animator != null && animator.runtimeAnimatorController == controller && layer > 0)
            {
                animator.SetLayerWeight(layer, 0); animator.SetFloat(TimeParameter, 0);
                if (hasWalkRate) animator.SetFloat(WalkRateParameter, 1);
            }
            if (pose != null) pose.SetImportedWeight(0);
            if (holder != null)
            { holder.localPosition = holderHome; holder.localRotation = holderRotation; }
            holder = null;
        }

        void OnDisable() { Stop(); }
    }
}
