using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BiteBack.Prototype
{
    // A second draw of the body shares its meshes and bones. The shader draws only occluded fragments.
    [DefaultExecutionOrder(110)]
    public sealed class BiteBackPlayerVisibility : MonoBehaviour
    {
        sealed class BodyPart
        {
            public Renderer Source, View;
            public MeshFilter SourceFilter, ViewFilter;
            public SkinnedMeshRenderer SourceSkin, ViewSkin;
            public Mesh Mesh;
        }

        BiteBackGame game;
        Material silhouette;
        readonly List<BodyPart> parts = new List<BodyPart>();

        public void Initialize(BiteBackGame owner)
        {
            game = owner;
            silhouette = Resources.Load<Material>("BiteBackVisibility/PlayerOccluded");
            if (silhouette == null || silhouette.shader == null || !silhouette.shader.isSupported)
            {
                Debug.LogWarning("Bite Back: brak obsługi materiału PlayerOccluded. Sprawdź import folderu Resources/BiteBackVisibility i użycie URP.", this);
                enabled = false;
                return;
            }
            // Snapshot before adding children so the silhouette never duplicates itself.
            foreach (var source in GetComponentsInChildren<Renderer>(true))
            {
                var skin = source as SkinnedMeshRenderer;
                var filter = source is MeshRenderer ? source.GetComponent<MeshFilter>() : null;
                Mesh mesh = skin != null ? skin.sharedMesh : filter != null ? filter.sharedMesh : null;
                if (mesh == null) continue;
                var child = new GameObject("Player silhouette");
                child.layer = source.gameObject.layer;
                child.transform.SetParent(source.transform, false);
                var part = new BodyPart { Source = source, SourceSkin = skin, SourceFilter = filter };
                if (skin != null)
                {
                    part.ViewSkin = child.AddComponent<SkinnedMeshRenderer>();
                    part.ViewSkin.quality = skin.quality;
                    part.ViewSkin.updateWhenOffscreen = true;
                    part.View = part.ViewSkin;
                }
                else
                {
                    part.ViewFilter = child.AddComponent<MeshFilter>();
                    part.View = child.AddComponent<MeshRenderer>();
                }
                part.View.enabled = false;
                part.View.shadowCastingMode = ShadowCastingMode.Off;
                part.View.receiveShadows = false;
                part.View.allowOcclusionWhenDynamic = false;
                part.View.lightProbeUsage = LightProbeUsage.Off;
                part.View.reflectionProbeUsage = ReflectionProbeUsage.Off;
                part.View.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                BindMesh(part, mesh);
                parts.Add(part);
            }
        }

        void BindMesh(BodyPart part, Mesh mesh)
        {
            part.Mesh = mesh;
            if (part.ViewSkin != null)
            {
                part.ViewSkin.sharedMesh = mesh;
                part.ViewSkin.bones = part.SourceSkin.bones;
                part.ViewSkin.rootBone = part.SourceSkin.rootBone;
                part.ViewSkin.localBounds = part.SourceSkin.localBounds;
            }
            else part.ViewFilter.sharedMesh = mesh;
            var materials = new Material[Mathf.Max(1, mesh.subMeshCount)];
            for (int i = 0; i < materials.Length; i++) materials[i] = silhouette;
            part.View.sharedMaterials = materials;
        }

        void LateUpdate()
        {
            bool show = game != null && game.IsPlaying && !game.IsTransitioning &&
                game.Player != null && game.Player.Health > 0 && game.Ads != null && !game.Ads.IsShowing;
            foreach (var part in parts)
            {
                if (part.View == null) continue;
                bool visible = show && part.Source != null && part.Source.enabled &&
                    !part.Source.forceRenderingOff && part.Source.gameObject.activeInHierarchy;
                if (!visible) { part.View.enabled = false; continue; }
                Mesh mesh = part.SourceSkin != null ? part.SourceSkin.sharedMesh :
                    part.SourceFilter != null ? part.SourceFilter.sharedMesh : null;
                if (mesh == null) { part.View.enabled = false; continue; }
                if (mesh != part.Mesh) BindMesh(part, mesh);
                if (part.ViewSkin != null)
                {
                    part.ViewSkin.localBounds = part.SourceSkin.localBounds;
                    for (int i = 0; i < mesh.blendShapeCount; i++)
                        part.ViewSkin.SetBlendShapeWeight(i, part.SourceSkin.GetBlendShapeWeight(i));
                }
                part.View.enabled = true;
            }
        }

        void OnDisable()
        { foreach (var part in parts) if (part.View != null) part.View.enabled = false; }

        void OnDestroy()
        {
            // Meshes and material are shared assets, not owned by this component.
            foreach (var part in parts) if (part.View != null) Destroy(part.View.gameObject);
        }
    }
}
