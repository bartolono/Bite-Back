using UnityEditor;

namespace BiteBack.Prototype.Editor
{
    public static class BiteBackWeaponUpgradeSetup
    {
        [MenuItem("Bite Back/12 Configure Weapon Upgrades")]
        public static void Configure() { BiteBackEconomySetup.Configure(); }

        [MenuItem("Bite Back/12 Configure Weapon Upgrades", true)]
        public static bool CanConfigure() { return BiteBackEconomySetup.CanConfigure(); }
    }
}
