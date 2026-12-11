using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using DaoTriThuc.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace DaoTriThuc.EditorTools.Art
{
    public static class ArtPrefabBuilder
    {
        public const string PrefabFolder = "Assets/_Project/Art/Prefabs";
        public const float Lod0Threshold = 0.35f;
        public const float Lod1Threshold = 0.08f;
        private const string PrefabVersion = "4";
        private const float FlyerHoverHeight = 2.35f;

        [MenuItem("DaoTriThuc/Art/Build Prefabs")]
        public static void BuildAll()
        {
            BuildModelPrefabs();
            ArtRegionBuilder.Build();
        }

        public static void BuildModelPrefabs()
        {
            ArtMaterials.Ensure();
            var main = Load<Material>(ArtMaterials.PathFor(ArtMaterials.MainName));
            var emissive = Load<Material>(ArtMaterials.PathFor(ArtMaterials.EmissiveName));
            var animators = new ArtAnimatorBuilder();
            var models = AssetDatabase.FindAssets("t:GameObject", new[] { ArtImportRules.ModelFolder })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => path, StringComparer.Ordinal).ToArray();

            if (models.Length == 0 || models.Select(PrefabPathFor).Distinct(StringComparer.OrdinalIgnoreCase).Count() != models.Length)
                throw new InvalidOperationException("The model catalog is empty or has conflicting prefab paths.");

            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                foreach (string modelPath in models)
                    BuildVariant(scene, modelPath, main, emissive, animators);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
            Debug.Log($"Art prefabs ready: {models.Length} models.");
        }

        public static string PrefabPathFor(string modelPath)
        {
            string relative = modelPath.Substring(ArtImportRules.ModelFolder.Length + 1);
            string folder = Path.GetDirectoryName(relative).Replace(Path.DirectorySeparatorChar, '/');
            string name = Path.GetFileNameWithoutExtension(relative);
            if (name == "SK_Robot_Archer")
                name += "_Lv1";
            return $"{PrefabFolder}/{folder}/PF_{name.Substring(3)}.prefab";
        }

        private static void BuildVariant(Scene scene, string modelPath, Material main, Material emissive,
            ArtAnimatorBuilder animators)
        {
            string output = PrefabPathFor(modelPath);
            string relative = modelPath.Substring(ArtImportRules.ModelFolder.Length + 1);
            string category = relative.Substring(0, relative.IndexOf('/'));
            string modelName = Path.GetFileNameWithoutExtension(relative);
            var controller = category == "Characters" ? animators.ForModel(modelName) : null;
            string inputs = InputHash(PrefabVersion, modelPath, AssetDatabase.GetAssetPath(main),
                AssetDatabase.GetAssetPath(emissive), controller == null ? null : AssetDatabase.GetAssetPath(controller));
            if (IsCurrent(output, inputs))
                return;

            ArtMaterials.EnsureFolder(Path.GetDirectoryName(output).Replace(Path.DirectorySeparatorChar, '/'));
            var model = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(modelPath), scene);
            var root = model;
            try
            {
                // Characters face -Z in the FBX. Arrow and IceShard already face +Z, and Cannonball is symmetric.
                if (category == "Characters")
                {
                    root = new GameObject();
                    SceneManager.MoveGameObjectToScene(root, scene);
                    AttachCharacterModel(root.transform, model, modelName == ArtAnimatorBuilder.Flyer);
                }

                root.name = Path.GetFileNameWithoutExtension(output);
                PrefabUtility.RecordPrefabInstancePropertyModifications(root);
                var renderers = root.GetComponentsInChildren<Renderer>(true);
                foreach (var renderer in renderers)
                {
                    renderer.sharedMaterials = renderer.sharedMaterials.Select(material =>
                        material != null && material.name == ArtMaterials.EmissiveName ? emissive : main).ToArray();
                    PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                }

                // Aiming heads and the landing ramp must remain movable after batching.
                bool batching = category != "Characters" && category != "Projectiles" && category != "Turrets"
                    && modelName != "SM_Prop_LandingBoat";
                var movingPart = ConfigureMotion(root, modelName);
                SetStaticFlags(root, batching, movingPart);
                var movingRenderers = movingPart == null
                    ? Array.Empty<Renderer>() : movingPart.GetComponentsInChildren<Renderer>(true);
                var highestDetail = ConfigureLods(root, renderers, movingRenderers);
                AddCollider(root, category, modelName, highestDetail.Except(movingRenderers).ToArray());
                if (controller != null)
                    ConfigureAnimator(model, modelName, controller);

                PrefabUtility.SaveAsPrefabAsset(root, output, out bool saved);
                if (!saved)
                    throw new IOException($"Could not save {output}.");
                Stamp(output, inputs);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void AttachCharacterModel(Transform root, GameObject model, bool flying)
        {
            var facing = model.transform;
            if (flying)
            {
                // Expose a hover anchor while preserving the elevation built into the mesh and clips.
                facing = new GameObject("Model").transform;
                facing.SetParent(root, false);
                facing.localPosition = Vector3.up * FlyerHoverHeight;
                model.name = "Rig";
                model.transform.SetParent(facing, false);
                model.transform.localPosition = Vector3.down * FlyerHoverHeight;
            }
            else
            {
                model.name = "Model";
                facing.SetParent(root, false);
            }
            facing.localRotation = Quaternion.Euler(0f, 180f, 0f);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model);
            PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
        }

        private static Transform ConfigureMotion(GameObject root, string modelName)
        {
            string part = modelName switch
            {
                "SM_Bld_Windmill" => "blades",
                "SM_Prop_ClassFlag" => "cloth",
                _ => null
            };
            if (part == null)
                return null;

            var pivot = root.GetComponentsInChildren<Transform>(true).Single(child => child.name == part);
            var motion = pivot.gameObject.AddComponent<ArtDisplayMotion>();
            if (part == "blades")
                motion.Configure(Vector3.forward, 42f, 0f);
            else
                motion.Configure(Vector3.up, 0f, 9f);
            return pivot;
        }

        private static void SetStaticFlags(GameObject root, bool batching, Transform movingPart)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(child.gameObject,
                    batching && (movingPart == null || (child != movingPart && !child.IsChildOf(movingPart)))
                        ? StaticEditorFlags.BatchingStatic : 0);
                PrefabUtility.RecordPrefabInstancePropertyModifications(child.gameObject);
            }
        }

        private static Renderer[] ConfigureLods(GameObject root, Renderer[] renderers, Renderer[] shared)
        {
            var groups = root.GetComponentsInChildren<LODGroup>(true);
            var low = renderers.Where(renderer => HasLodSuffix(renderer, "_LOD1")).ToArray();
            if (low.Length == 0)
            {
                foreach (var group in groups)
                    Object.DestroyImmediate(group);
                return renderers;
            }

            var high = renderers.Where(renderer => HasLodSuffix(renderer, "_LOD0")).ToArray();
            if (high.Length == 0)
                throw new InvalidOperationException($"{root.name} has LOD1 renderers without LOD0.");

            var groupToKeep = groups.FirstOrDefault();
            foreach (var extra in groups.Skip(1))
                Object.DestroyImmediate(extra);
            if (groupToKeep == null)
                groupToKeep = root.AddComponent<LODGroup>();

            groupToKeep.fadeMode = LODFadeMode.None;
            groupToKeep.SetLODs(new[]
            {
                new LOD(Lod0Threshold, high.Union(shared).ToArray()),
                new LOD(Lod1Threshold, low.Union(shared).ToArray())
            });
            groupToKeep.RecalculateBounds();
            PrefabUtility.RecordPrefabInstancePropertyModifications(groupToKeep);
            return renderers.Except(low).ToArray();
        }

        private static bool HasLodSuffix(Renderer renderer, string suffix)
        {
            for (var node = renderer.transform; node != null; node = node.parent)
                if (node.name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase))
                    return true;
            return MeshOf(renderer)?.name.EndsWith(suffix, StringComparison.OrdinalIgnoreCase) == true;
        }

        private static void AddCollider(GameObject root, string category, string modelName, Renderer[] renderers)
        {
            if (category == "Buildings" || category == "Turrets")
            {
                var bounds = LocalBounds(root, renderers);
                var box = root.AddComponent<BoxCollider>();
                box.center = bounds.center;
                box.size = bounds.size;
                var footprint = modelName switch
                {
                    "SM_Bld_Library_Lv2" or "SM_Bld_Library_Lv3" => new Vector2(4f, 4f),
                    "SM_Bld_DockGrand" => new Vector2(6f, 4f),
                    _ => Vector2.zero
                };
                if (footprint != Vector2.zero)
                {
                    var fit = new Vector3(footprint.x / bounds.size.x, 1f, footprint.y / bounds.size.z);
                    root.transform.localScale = Vector3.Scale(root.transform.localScale, fit);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(root.transform);
                }
            }
            else if (category == "Characters")
            {
                var bounds = LocalBounds(root, renderers);
                var capsule = root.AddComponent<CapsuleCollider>();
                capsule.isTrigger = true;
                capsule.center = bounds.center;
                capsule.radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
                capsule.height = Mathf.Max(bounds.size.y, 2f * capsule.radius);
            }
            else if (category == "Region" && modelName.StartsWith("SM_Region_Isle_", StringComparison.Ordinal))
            {
                var filter = renderers.Select(item => item.GetComponent<MeshFilter>())
                    .Single(item => item != null && item.sharedMesh != null);
                var collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.convex = true;
                collider.sharedMesh = filter.sharedMesh;
            }
        }

        private static Bounds LocalBounds(GameObject root, Renderer[] renderers)
        {
            var bounds = new Bounds();
            bool hasPoint = false;
            foreach (var renderer in renderers)
            {
                var mesh = MeshOf(renderer);
                if (mesh == null)
                    continue;
                var toRoot = root.transform.worldToLocalMatrix * renderer.transform.localToWorldMatrix;
                var local = mesh.bounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    var sign = new Vector3((corner & 1) == 0 ? -1 : 1,
                        (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1);
                    var point = toRoot.MultiplyPoint3x4(local.center + Vector3.Scale(local.extents, sign));
                    if (hasPoint)
                        bounds.Encapsulate(point);
                    else
                        bounds = new Bounds(point, Vector3.zero);
                    hasPoint = true;
                }
            }
            return hasPoint ? bounds : throw new InvalidOperationException($"{root.name} has no mesh bounds.");
        }

        private static Mesh MeshOf(Renderer renderer) => renderer is SkinnedMeshRenderer skin
            ? skin.sharedMesh : renderer.GetComponent<MeshFilter>()?.sharedMesh;

        private static void ConfigureAnimator(GameObject model, string modelName, RuntimeAnimatorController controller)
        {
            // Generic clip bindings are relative to the FBX root.
            if (!model.TryGetComponent(out Animator animator))
                animator = model.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullCompletely;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            if (modelName != ArtAnimatorBuilder.Flyer && modelName.StartsWith("SK_Monster_", StringComparison.Ordinal))
                model.AddComponent<CharacterAnimDefaults>().Configure(ArtAnimatorBuilder.WalkSpeed(modelName));
        }

        internal static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new FileNotFoundException($"Missing art asset: {path}");

        internal static string InputHash(string version, params string[] dependencies) =>
            Hash128.Compute(version + "|" + string.Join("|", dependencies.Where(path => !string.IsNullOrEmpty(path))
                .Select(path => path + ":" + AssetDatabase.GetAssetDependencyHash(path)))).ToString();

        internal static bool IsCurrent(string path, string inputs) =>
            AssetImporter.GetAtPath(path) is AssetImporter importer && importer.userData == StampValue(path, inputs);

        internal static void Stamp(string path, string inputs)
        {
            var importer = AssetImporter.GetAtPath(path);
            importer.userData = StampValue(path, inputs);
            AssetDatabase.WriteImportSettingsIfDirty(path);
        }

        private static string StampValue(string path, string inputs)
        {
            string absolute = Path.Combine(Application.dataPath, path.Substring("Assets/".Length));
            using var stream = File.OpenRead(absolute);
            using var sha = SHA256.Create();
            return $"T-131:{inputs}:{BitConverter.ToString(sha.ComputeHash(stream))}";
        }
    }
}
