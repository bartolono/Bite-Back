using UnityEngine;

namespace BiteBack.Prototype
{
    [DefaultExecutionOrder(110)]
    public sealed class BiteBackPlayerVisibility : MonoBehaviour
    {
        BiteBackGame game;
        BiteBackOccludedBody body;
        public void Initialize(BiteBackGame owner)
        {
            game = owner;
            if (body != null) return;
            body = new BiteBackOccludedBody(transform, Resources.Load<Material>("BiteBackVisibility/PlayerOccluded"));
        }
        void LateUpdate()
        {
            if (body != null) body.SetVisible(game != null && game.IsPlaying && !game.IsTransitioning &&
                game.Player != null && game.Player.Health > 0 && game.Ads != null && !game.Ads.IsShowing);
        }
        void OnDisable() { if (body != null) body.SetVisible(false); }
        void OnDestroy() { if (body != null) body.Dispose(); }
    }
}
