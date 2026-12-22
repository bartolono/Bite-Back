using UnityEngine;

namespace BiteBack.Prototype
{
    [DefaultExecutionOrder(110)]
    public sealed class BiteBackZombieVisibility : MonoBehaviour
    {
        BiteBackGame game;
        BiteBackZombie zombie;
        BiteBackOccludedBody body;

        public void Initialize(BiteBackGame owner, BiteBackZombie actor, Transform visual)
        {
            game = owner; zombie = actor;
            if (body != null) return;
            body = new BiteBackOccludedBody(visual, Resources.Load<Material>("BiteBackVisibility/ZombieOccluded"));
        }
        void LateUpdate()
        {
            if (body != null) body.SetVisible(zombie != null && zombie.IsAlive && game != null &&
                game.IsPlaying && !game.IsTransitioning && game.Player != null && game.Player.Health > 0 &&
                game.Ads != null && !game.Ads.IsShowing);
        }
        void OnDisable() { if (body != null) body.SetVisible(false); }
        void OnDestroy() { if (body != null) body.Dispose(); }
    }
}
