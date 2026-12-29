using UnityEngine;

namespace BiteBack.Prototype
{
    public sealed partial class BiteBackGame
    {
        void RebuildWorld(bool menuPreview = false)
        {
            if (World != null) { World.gameObject.SetActive(false); Destroy(World.gameObject); }
            // Menu visits always get a fresh preview. A deliberate fixed seed still applies to gameplay.
            int nextSeed = !menuPreview && settings.fixedSeed != 0
                ? settings.fixedSeed : UnityEngine.Random.Range(1, int.MaxValue);
            if ((menuPreview || settings.fixedSeed == 0) && nextSeed == Seed)
                nextSeed = nextSeed == int.MaxValue - 1 ? 1 : nextSeed + 1;
            Seed = nextSeed;
            World = new GameObject("Generated City").AddComponent<BiteBackWorld>();
            World.transform.SetParent(transform);
            World.Generate(Seed, settings);
        }

        public void ReturnToMenu()
        {
            if (Ads.IsShowing || IsTransitioning) return;
            State = PrototypeState.Menu; Time.timeScale = 1;
            ClearEffects();
            foreach (var enemy in enemies) enemy.Despawn();
            foreach (var pickup in pickups) { pickup.active = false; pickup.view.SetActive(false); }
            Player.SetAnimation(0); Player.gameObject.SetActive(false);
            menuBackdrop.Exit();
            RebuildWorld(true);
            menuBackdrop.Enter(Vector3.zero);
            UI.ShowMenu();
        }
    }
}
