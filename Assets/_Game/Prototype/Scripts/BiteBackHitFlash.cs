using UnityEngine;

namespace BiteBack.Prototype
{
    // Cache material arrays once. A pooled zombie always restores its normal appearance.
    public sealed class BiteBackHitFlash : MonoBehaviour
    {
        Renderer[] renderers;
        Material[][] original, bright;
        bool flashing;
        float until;

        public void Initialize(Transform body, Material flashMaterial)
        {
            Restore();
            if (flashMaterial == null) return;
            renderers = body.GetComponentsInChildren<Renderer>(true);
            original = new Material[renderers.Length][];
            bright = new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                original[i] = renderers[i].sharedMaterials;
                bright[i] = new Material[original[i].Length];
                for (int j = 0; j < bright[i].Length; j++) bright[i][j] = flashMaterial;
            }
        }

        public void Flash(float seconds)
        {
            if (renderers == null || !isActiveAndEnabled) return;
            until = Time.time + Mathf.Clamp(seconds, .03f, .15f);
            if (flashing) return;
            flashing = true;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].sharedMaterials = bright[i];
        }

        void Update() { if (flashing && Time.time >= until) Restore(); }
        public void Restore()
        {
            if (!flashing || renderers == null) return;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].sharedMaterials = original[i];
            flashing = false;
        }
        void OnDisable() { Restore(); }
        void OnDestroy() { Restore(); }
    }
}
