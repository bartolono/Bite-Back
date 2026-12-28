using UnityEngine;

namespace BiteBack.Prototype
{
    // Unity sends OnAnimatorIK to components on the Animator's own GameObject.
    // Keep targets outside the bone hierarchy to avoid a hand/weapon feedback loop.
    public sealed class BiteBackHumanoidPose : MonoBehaviour
    {
        Animator animator;
        Transform body, weapon;
        BiteBackWeaponGrip grip;
        BiteBackMeleePose melee;
        bool holding;
        float importedWeight;
        Finger[] fingers;

        struct Finger
        {
            public Transform Joint;
            public Quaternion Rest;
            public Vector3 BendAxis;
            public float Degrees;
        }

        public static BiteBackHumanoidPose Attach(Animator animator, Transform body)
        {
            if (animator == null || !animator.enabled || !animator.isHuman ||
                animator.runtimeAnimatorController == null) return null;
            var pose = animator.gameObject.AddComponent<BiteBackHumanoidPose>();
            pose.animator = animator;
            pose.body = body;
            pose.fingers = new Finger[6];
            pose.CacheFingers(false, 0);
            pose.CacheFingers(true, 3);
            return pose;
        }

        void CacheFingers(bool left, int first)
        {
            Transform hand = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            Transform index = animator.GetBoneTransform(left ? HumanBodyBones.LeftIndexProximal : HumanBodyBones.RightIndexProximal);
            Transform thumb = animator.GetBoneTransform(left ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal);
            if (hand == null || index == null || thumb == null) return;
            Vector3 forward = (index.position - hand.position).normalized;
            Vector3 thumbDirection = (thumb.position - hand.position).normalized;
            Vector3 back = (left ? Vector3.Cross(forward, thumbDirection) : Vector3.Cross(thumbDirection, forward)).normalized;
            Vector3 axis = Vector3.Cross(forward, -back).normalized;
            CacheFinger(first, index, axis, 15);
            CacheFinger(first + 1, animator.GetBoneTransform(left ? HumanBodyBones.LeftIndexIntermediate : HumanBodyBones.RightIndexIntermediate), axis, 60);
            CacheFinger(first + 2, animator.GetBoneTransform(left ? HumanBodyBones.LeftIndexDistal : HumanBodyBones.RightIndexDistal), axis, 35);
        }

        void CacheFinger(int index, Transform joint, Vector3 axis, float degrees)
        {
            if (joint == null || axis.sqrMagnitude < .01f) return;
            fingers[index] = new Finger { Joint = joint, Rest = joint.localRotation,
                BendAxis = joint.InverseTransformDirection(axis), Degrees = degrees };
        }

        void LateUpdate()
        {
            if (!holding || weapon == null || animator == null || !animator.enabled) return;
            if (importedWeight >= 1 || (importedWeight > 0 && Time.deltaTime <= 0)) return;
            // Let the reload clip open the fingers. Outside that clip retain the
            // original grip; never accumulate another bend on an already bent joint.
            foreach (var finger in fingers)
                if (finger.Joint != null)
                    finger.Joint.localRotation = Quaternion.Slerp(
                        finger.Rest * Quaternion.AngleAxis(finger.Degrees, finger.BendAxis),
                        finger.Joint.localRotation, importedWeight);
        }

        public void HoldWeapon(Transform target, BiteBackWeaponGrip weaponGrip)
        { weapon = target; grip = weaponGrip; holding = target != null; }
        public void SetMelee(BiteBackMeleePose pose) { melee = pose; }
        public void ResetMelee() { melee = default(BiteBackMeleePose); }
        public void SetImportedWeight(float weight) { importedWeight = Mathf.Clamp01(weight); }

        void OnAnimatorIK(int layerIndex)
        {
            if (layerIndex != 0 || animator == null || body == null) return;
            if (holding && weapon != null)
            {
                Quaternion forward = weapon.rotation * Quaternion.Inverse(grip.VisualRotation);
                Hand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, 1,
                    weapon.TransformPoint(grip.RightHand),
                    forward * Quaternion.LookRotation(new Vector3(0, -1, .3f), Vector3.right),
                    body.TransformPoint(new Vector3(.40f, .78f, -.08f)));
                Hand(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, 1,
                    weapon.TransformPoint(grip.LeftHand),
                    forward * Quaternion.LookRotation(new Vector3(1, .1f, 0), Vector3.down),
                    body.TransformPoint(new Vector3(-.36f, .76f, .06f)));
                return;
            }

            Vector3 right = SwingHand(1, melee);
            Vector3 left = SwingHand(-1, melee);
            // IK goal axes are normalized by Humanoid: Z points toward fingers,
            // Y points out of the back of the hand, independently of FBX bone axes.
            Quaternion reach = body.rotation;
            Hand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, melee.Weight,
                body.TransformPoint(right), reach,
                body.TransformPoint(new Vector3(.43f, .84f, .04f)));
            Hand(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow, melee.Weight,
                body.TransformPoint(left), reach,
                body.TransformPoint(new Vector3(-.43f, .84f, .04f)));
        }

        static Vector3 SwingHand(float side, BiteBackMeleePose pose)
        {
            Vector3 ready = new Vector3(side * .24f, .88f, .10f);
            Vector3 raised = new Vector3(side * .30f, 1.15f, -.03f);
            Vector3 hit = new Vector3(side * .16f, .94f, side > 0 ? .43f : .38f);
            return Vector3.Lerp(Vector3.Lerp(ready, raised, pose.Windup), hit, pose.Strike);
        }

        void Hand(AvatarIKGoal goal, AvatarIKHint hint, float weight,
            Vector3 position, Quaternion rotation, Vector3 elbow)
        {
            weight *= 1 - importedWeight;
            animator.SetIKPositionWeight(goal, weight);
            animator.SetIKRotationWeight(goal, weight);
            animator.SetIKHintPositionWeight(hint, weight * .7f);
            if (weight <= 0) return;
            animator.SetIKPosition(goal, position);
            animator.SetIKRotation(goal, rotation);
            animator.SetIKHintPosition(hint, elbow);
        }
    }
}
