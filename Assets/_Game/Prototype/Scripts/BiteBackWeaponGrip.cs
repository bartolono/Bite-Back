using UnityEngine;

namespace BiteBack.Prototype
{
    // Positions refer to the normalized, 0.32 m high weapon, before its visual rotation.
    // These Kenney meshes point along -Z; gameplay and the character face +Z.
    public struct BiteBackWeaponGrip
    {
        public Vector3 RightHand, LeftHand, Muzzle;
        public Quaternion VisualRotation;

        public static BiteBackWeaponGrip ForModel(string modelName)
        {
            Vector3 right = new Vector3(.025f, .16f, -.145f);
            Vector3 left = new Vector3(-.085f, .14f, .12f);
            Vector3 muzzle = new Vector3(0, .255f, .281f);
            bool kenney = modelName == "blaster-a" || modelName == "blaster-c" || modelName == "blaster-n";
            if (modelName == "blaster-c")
            {
                right = new Vector3(.025f, .15f, -.15f);
                left = new Vector3(-.09f, .12f, .08f);
                muzzle = new Vector3(0, .175f, .225f);
            }
            else if (modelName == "blaster-n")
            {
                right = new Vector3(.025f, .15f, -.13f);
                left = new Vector3(-.10f, .17f, .12f);
                muzzle = new Vector3(0, .23f, .311f);
            }
            else if (!kenney)
            {
                // Generic forward-facing replacement / placeholder.
                right = new Vector3(.025f, .02f, -.15f);
                left = new Vector3(-.10f, -.06f, .12f);
                muzzle = new Vector3(0, 0, .325f);
            }
            Quaternion rotation = Quaternion.Euler(0, kenney ? 180 : 0, 0);
            Quaternion inverse = Quaternion.Inverse(rotation);
            return new BiteBackWeaponGrip
            {
                RightHand = inverse * right, LeftHand = inverse * left,
                Muzzle = inverse * muzzle, VisualRotation = rotation
            };
        }
    }
}
