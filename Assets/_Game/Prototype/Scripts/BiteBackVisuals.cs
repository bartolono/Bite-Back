using UnityEngine;
using UnityEngine.Rendering;

namespace BiteBack.Prototype
{
    public static class BiteBackVisuals
    {
        const float CharacterHeight = 1.65f;
        const float Epsilon = 0.00001f;

        public static GameObject Primitive(
            string name, PrimitiveType type, Transform parent,
            Vector3 position, Vector3 scale, Material material,
            bool collision = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;

            var collider = go.GetComponent<Collider>();
            if (!collision && collider != null)
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }

            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        static GameObject CreateVisual(
            GameObject prefab, Transform parent, Material material,
            out Transform normalization, out GameObject content,
            bool preserveImportRotation = false)
        {
            normalization = null;
            content = null;

            if (prefab == null)
                return null;

            var root = new GameObject(prefab.name + " Visual");
            root.transform.SetParent(parent, false);

            normalization = new GameObject("Normalized Size").transform;
            normalization.SetParent(root.transform, false);

            content = Object.Instantiate(prefab, normalization, false);
            content.transform.localPosition = Vector3.zero;

            if (!preserveImportRotation)
                content.transform.localRotation = Quaternion.identity;

            foreach (var animator in
                     content.GetComponentsInChildren<Animator>(true))
                animator.enabled = false;

            foreach (var collider in
                     content.GetComponentsInChildren<Collider>(true))
            {
                collider.enabled = false;
                Object.Destroy(collider);
            }

            foreach (var camera in
                     content.GetComponentsInChildren<Camera>(true))
                camera.enabled = false;

            foreach (var light in
                     content.GetComponentsInChildren<Light>(true))
                light.enabled = false;

            foreach (var renderer in
                     content.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.Off;

                if (material == null)
                    continue;

                var materials =
                    new Material[Mathf.Max(1, renderer.sharedMaterials.Length)];

                for (int i = 0; i < materials.Length; i++)
                    materials[i] = material;

                renderer.sharedMaterials = materials;
            }

            return root;
        }

        public static bool GeometryBounds(Transform space, out Bounds bounds)
        {
            bounds = new Bounds();
            bool found = false;

            if (space == null)
                return false;

            // Static meshes: buildings, roads, weapons.
            foreach (var filter in
                     space.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null)
                    continue;

                Matrix4x4 matrix =
                    space.worldToLocalMatrix *
                    filter.transform.localToWorldMatrix;

                AddBounds(filter.sharedMesh.bounds, matrix,
                    ref bounds, ref found);
            }

            // Characters: calculate geometry directly from the current bones.
            foreach (var skin in
                     space.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.sharedMesh == null)
                    continue;

                if (!AddSkinBounds(space, skin, ref bounds, ref found))
                    return false;
            }

            return found &&
                   bounds.size.y > Epsilon &&
                   IsFinite(bounds.size) &&
                   IsFinite(bounds.center);
        }

        static bool AddSkinBounds(
            Transform space, SkinnedMeshRenderer skin,
            ref Bounds bounds, ref bool found)
        {
            Mesh mesh = skin.sharedMesh;

            if (!mesh.isReadable)
                return false;

            Vector3[] vertices = mesh.vertices;
            Matrix4x4[] bindPoses = mesh.bindposes;
            Transform[] bones = skin.bones;

            // These NativeArrays belong to the mesh; do not dispose them.
            var bonesPerVertex = mesh.GetBonesPerVertex();
            var weights = mesh.GetAllBoneWeights();

            Matrix4x4 worldToSpace = space.worldToLocalMatrix;
            Matrix4x4 meshToSpace =
                worldToSpace * skin.transform.localToWorldMatrix;

            if (vertices.Length == 0)
                return false;

            // A mesh without bone weights behaves as static geometry here.
            if (bonesPerVertex.Length == 0)
            {
                AddBounds(mesh.bounds, meshToSpace, ref bounds, ref found);
                return true;
            }

            if (bonesPerVertex.Length != vertices.Length)
                return false;

            var matrices = new Matrix4x4[bindPoses.Length];
            var validBones = new bool[bindPoses.Length];

            for (int i = 0; i < bindPoses.Length; i++)
            {
                if (i >= bones.Length || bones[i] == null)
                    continue;

                // Model vertex -> bone -> world -> requested local space.
                // Each scale is included exactly once.
                matrices[i] =
                    worldToSpace *
                    bones[i].localToWorldMatrix *
                    bindPoses[i];

                validBones[i] = true;
            }

            int weightIndex = 0;
            int influenceLimit = skin.quality == SkinQuality.Auto
                ? (int)QualitySettings.skinWeights
                : (int)skin.quality;

            for (int vertexIndex = 0;
                 vertexIndex < vertices.Length;
                 vertexIndex++)
            {
                Vector3 vertex = vertices[vertexIndex];
                Vector3 point = Vector3.zero;
                float totalWeight = 0f;

                int count = bonesPerVertex[vertexIndex];

                for (int influence = 0; influence < count; influence++)
                {
                    if (weightIndex >= weights.Length)
                        return false;

                    var weight = weights[weightIndex++];

                    if (influenceLimit > 0 && influence >= influenceLimit)
                        continue;

                    if (weight.weight <= 0f)
                        continue;

                    int boneIndex = weight.boneIndex;

                    if (boneIndex < 0 ||
                        boneIndex >= matrices.Length ||
                        !validBones[boneIndex])
                        return false;

                    point += matrices[boneIndex].MultiplyPoint3x4(vertex)
                             * weight.weight;

                    totalWeight += weight.weight;
                }

                point = totalWeight > Epsilon
                    ? point / totalWeight
                    : meshToSpace.MultiplyPoint3x4(vertex);

                if (!IsFinite(point))
                    return false;

                if (!found)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    found = true;
                }
                else
                {
                    bounds.Encapsulate(point);
                }
            }

            return true;
        }

        static bool IsFinite(Vector3 value)
        {
            return !float.IsNaN(value.x) && !float.IsInfinity(value.x) &&
                   !float.IsNaN(value.y) && !float.IsInfinity(value.y) &&
                   !float.IsNaN(value.z) && !float.IsInfinity(value.z);
        }

        static void AddBounds(
            Bounds local, Matrix4x4 matrix,
            ref Bounds result, ref bool found)
        {
            Vector3 min = local.min;
            Vector3 max = local.max;

            for (int corner = 0; corner < 8; corner++)
            {
                var point = matrix.MultiplyPoint3x4(new Vector3(
                    (corner & 1) == 0 ? min.x : max.x,
                    (corner & 2) == 0 ? min.y : max.y,
                    (corner & 4) == 0 ? min.z : max.z));

                if (!found)
                {
                    result = new Bounds(point, Vector3.zero);
                    found = true;
                }
                else
                {
                    result.Encapsulate(point);
                }
            }
        }

        static bool Fit(
            Transform normalization,
            float height, float width, float depth, bool fillFootprint)
        {
            // Every fit starts from the same reference transform.
            normalization.localPosition = Vector3.zero;
            normalization.localRotation = Quaternion.identity;
            normalization.localScale = Vector3.one;

            Bounds bounds;
            if (!GeometryBounds(normalization, out bounds))
                return false;

            Vector3 ratios = new Vector3(
                width / Mathf.Max(Epsilon, bounds.size.x),
                height / bounds.size.y,
                depth / Mathf.Max(Epsilon, bounds.size.z));

            Vector3 scale = fillFootprint
                ? ratios
                : Vector3.one * Mathf.Min(ratios.x, ratios.y, ratios.z);

            if (!IsFinite(scale))
                return false;

            normalization.localScale = scale;

            // Centre the visual and place its feet on local Y = 0.
            Vector3 bottomCentre = new Vector3(
                bounds.center.x, bounds.min.y, bounds.center.z);

            normalization.localPosition =
                -Vector3.Scale(bottomCentre, scale);

            return true;
        }

        public static GameObject Model(
            GameObject prefab, Transform parent, Material material,
            float height, float maxWidth = 100, float maxDepth = 100,
            bool fillFootprint = false)
        {
            Transform normalization;
            GameObject content;

            var root = CreateVisual(
                prefab, parent, material, out normalization, out content);

            if (root == null)
                return null;

            if (Fit(normalization, height, maxWidth, maxDepth, fillFootprint))
                return root;

            root.SetActive(false);
            Object.Destroy(root);
            Debug.LogWarning(
                "Bite Back: nie mozna zmierzyc modelu " + prefab.name);
            return null;
        }

        static bool FitCharacter(Transform normalization, Transform root)
        {
            if (!Fit(normalization, CharacterHeight, 100f, 100f, false))
                return false;

            Bounds bounds;
            return GeometryBounds(root, out bounds) &&
                   Mathf.Abs(bounds.size.y - CharacterHeight) <= 0.05f;
        }

        static Animator CharacterPlaceholder(
            GameObject visual, Transform parent,
            Material material, string reason)
        {
            if (visual != null)
            {
                visual.SetActive(false);
                Object.Destroy(visual);
            }

            Debug.LogWarning("Bite Back: " + reason, parent);

            Primitive(
                "Character placeholder",
                PrimitiveType.Capsule,
                parent,
                Vector3.up * 0.825f,
                new Vector3(0.65f, 0.825f, 0.65f),
                material);

            return null;
        }

        public static Animator Character(
            Transform parent, BiteBackSettings settings, Material material)
        {
            Transform normalization;
            GameObject content;

            var root = CreateVisual(
                settings.characterModel, parent, material,
                out normalization, out content, true);

            if (root == null)
            {
                return CharacterPlaceholder(
                    null, parent, material,
                    "Brak modelu postaci. Pokazano kapsule.");
            }

            root.transform.localRotation =
                Quaternion.Euler(0f, settings.characterYaw, 0f);

            foreach (var skin in
                     content.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.updateWhenOffscreen = true;

                if (skin.sharedMesh != null && !skin.sharedMesh.isReadable)
                {
                    return CharacterPlaceholder(
                        root, parent, material,
                        "Wlacz Model > Read/Write w characterMedium.fbx " +
                        "i kliknij Apply. Tymczasowo pokazano kapsule.");
                }
            }

            var animator = content.GetComponentInChildren<Animator>(true);
            if (animator == null)
                animator = content.AddComponent<Animator>();

            animator.enabled = false;
            animator.runtimeAnimatorController = null;

            if (settings.characterAvatar != null)
                animator.avatar = settings.characterAvatar;

            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            // Save the imported pose before evaluating any animation.
            var transforms = content.GetComponentsInChildren<Transform>(true);
            var positions = new Vector3[transforms.Length];
            var rotations = new Quaternion[transforms.Length];
            var scales = new Vector3[transforms.Length];

            for (int i = 0; i < transforms.Length; i++)
            {
                positions[i] = transforms[i].localPosition;
                rotations[i] = transforms[i].localRotation;
                scales[i] = transforms[i].localScale;
            }

            bool validAnimation =
                animator.avatar != null &&
                animator.avatar.isValid &&
                animator.avatar.isHuman &&
                settings.characterAnimator != null &&
                settings.characterAnimator.animationClips.Length > 0;

            if (validAnimation)
            {
                foreach (var clip in settings.characterAnimator.animationClips)
                {
                    if (clip == null || !clip.humanMotion)
                    {
                        validAnimation = false;
                        break;
                    }
                }
            }

            if (validAnimation)
            {
                animator.runtimeAnimatorController = settings.characterAnimator;
                animator.enabled = true;

                // Initialise the pose before calculating the final size.
                animator.Rebind();
                animator.Update(0f);
            }

            if (FitCharacter(normalization, root.transform))
            {
                if (!validAnimation)
                {
                    Debug.LogWarning(
                        "Bite Back: brak poprawnego Avatara lub animacji " +
                        "Humanoid. Model pokazano bez animacji.", parent);
                }

                return animator;
            }

            if (validAnimation)
            {
                // Restore the original pose, then measure and fit it again.
                animator.enabled = false;
                animator.runtimeAnimatorController = null;

                for (int i = 0; i < transforms.Length; i++)
                {
                    transforms[i].localPosition = positions[i];
                    transforms[i].localRotation = rotations[i];
                    transforms[i].localScale = scales[i];
                }

                if (FitCharacter(normalization, root.transform))
                {
                    Debug.LogWarning(
                        "Bite Back: nie udalo sie dopasowac animowanej " +
                        "postaci. Pokazano poze bazowa o poprawnym rozmiarze.",
                        parent);

                    return animator;
                }
            }

            return CharacterPlaceholder(
                root, parent, material,
                "Nie udalo sie zmierzyc siatki postaci. Pokazano kapsule.");
        }
    }
}