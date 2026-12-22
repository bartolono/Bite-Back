using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace BiteBack.Prototype
{
    // Shares meshes, bones and one material. No baking, per-frame allocations or material instances.
    public sealed class BiteBackOccludedBody
    {
        sealed class Part
        {
            public Renderer Source, View;
            public MeshFilter SourceFilter, ViewFilter;
            public SkinnedMeshRenderer SourceSkin, ViewSkin;
            public Mesh Mesh;
        }
        readonly List<Part> parts = new List<Part>();
        readonly Material material;

        public BiteBackOccludedBody(Transform body, Material silhouette)
        {
            material = silhouette;
            if (body == null || material == null || material.shader == null || !material.shader.isSupported) return;
            // Snapshot before adding children; never collect our own additional renderers.
            foreach (var source in body.GetComponentsInChildren<Renderer>(true))
            {
                var skin = source as SkinnedMeshRenderer;
                var filter = source is MeshRenderer ? source.GetComponent<MeshFilter>() : null;
                var mesh = skin != null ? skin.sharedMesh : filter != null ? filter.sharedMesh : null;
                if (mesh == null) continue;
                var child = new GameObject("Occluded silhouette");
                child.layer = source.gameObject.layer;
                child.transform.SetParent(source.transform, false);
                var part = new Part { Source = source, SourceSkin = skin, SourceFilter = filter };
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
                Bind(part, mesh);
                parts.Add(part);
            }
        }

        void Bind(Part part, Mesh mesh)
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
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            part.View.sharedMaterials = materials;
        }

        public void SetVisible(bool show)
        {
            foreach (var part in parts)
            {
                if (part.View == null) continue;
                bool visible = show && part.Source != null && part.Source.enabled &&
                    !part.Source.forceRenderingOff && part.Source.gameObject.activeInHierarchy;
                if (!visible) { part.View.enabled = false; continue; }
                var mesh = part.SourceSkin != null ? part.SourceSkin.sharedMesh :
                    part.SourceFilter != null ? part.SourceFilter.sharedMesh : null;
                if (mesh == null) { part.View.enabled = false; continue; }
                if (mesh != part.Mesh) Bind(part, mesh);
                if (part.ViewSkin != null)
                {
                    part.ViewSkin.localBounds = part.SourceSkin.localBounds;
                    for (int i = 0; i < mesh.blendShapeCount; i++)
                        part.ViewSkin.SetBlendShapeWeight(i, part.SourceSkin.GetBlendShapeWeight(i));
                }
                part.View.enabled = true;
            }
        }

        public void Dispose()
        {
            foreach (var part in parts) if (part.View != null) UnityEngine.Object.Destroy(part.View.gameObject);
            parts.Clear(); // Shared meshes and materials are not owned by this helper.
        }
    }
}
