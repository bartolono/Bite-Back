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
            renderers = body.GetComponentsInChildren<Renderer>(true);
            original = new Material[renderers.Length][];
            bright = flashMaterial == null ? null : new Material[renderers.Length][];
            for (int i = 0; i < renderers.Length; i++)
            {
                original[i] = renderers[i].sharedMaterials;
                if (bright == null) continue;
                bright[i] = new Material[original[i].Length];
                for (int j = 0; j < bright[i].Length; j++) bright[i][j] = flashMaterial;
            }
        }

        // A pooled body can change type. Update the cached restore palette without creating new arrays.
        public void SetBaseMaterial(Material material)
        {
            Restore();
            if (renderers == null || material == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                for (int j = 0; j < original[i].Length; j++) original[i][j] = material;
                if (renderers[i] != null) renderers[i].sharedMaterials = original[i];
            }
        }

        public void Flash(float seconds)
        {
            if (bright == null || !isActiveAndEnabled) return;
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
