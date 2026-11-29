using System;
using System.Collections.Generic;
using System.Linq;
using Dravio.Character;
using UnityEngine;

namespace Dravio
{
    // The donor supplies geometry and weights. The resident retains its Animator, UID, LODGroup and VFX anchors.
    internal static class EmberlingDioramaSkin
    {
        static readonly Dictionary<Mesh, Mesh> BoundMeshes = new Dictionary<Mesh, Mesh>();
        static GameObject donor;

        public static bool Apply(DragonVisualInstance resident)
        {
            if (resident.Entry.speciesId != "emberling") return false;
            if (donor == null) donor = Resources.Load<GameObject>("EmberlingRedSkin");
            if (donor == null) return false;
            var targets = resident.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (targets.Length == 0) return false;
            if (targets.All(t => t.sharedMesh != null && t.sharedMesh.name.StartsWith("EmberlingSkin_LOD", StringComparison.Ordinal))) return true;
            var originals = resident.SourcePrefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var skins = donor.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var changes = new List<(SkinnedMeshRenderer target, Mesh mesh, Transform[] bones, Material material)>();
            foreach (var target in targets)
            {
                var original = Array.Find(originals, r => r.name == target.name);
                int lod = target.name.LastIndexOf("_LOD", StringComparison.Ordinal);
                if (lod < 0 || !target.name.StartsWith("DRG_emberling_Unstaged", StringComparison.Ordinal)) return false;
                var skin = Array.Find(skins, r => r.name == "EmberlingSkin" + target.name.Substring(lod));
                if (original == null || skin == null || skin.sharedMaterial == null || skin.sharedMaterial.name != "SK_Emberling_Red" || skin.sharedMesh == null) return false;
                if (original.sharedMesh == null) return false;
                var originalBones = original.bones;
                var targetBones = target.bones;
                var donorBones = skin.bones;
                var mapped = new Transform[donorBones.Length];
                var poses = new Matrix4x4[mapped.Length];
                var meshToPrefabWorld = resident.SourcePrefab.transform.localToWorldMatrix *
                    donor.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                // Use rest transforms on the source prefab. The live bones can already be mid-animation.
                for (int i = 0; i < mapped.Length; i++)
                {
                    if (donorBones[i] == null) return false;
                    string boneName = donorBones[i].name;
                    int index = Array.FindIndex(originalBones, b => b != null && b.name == boneName);
                    if (index < 0 || index >= targetBones.Length || targetBones[index] == null) return false;
                    mapped[i] = targetBones[index];
                    poses[i] = originalBones[index].worldToLocalMatrix * meshToPrefabWorld;
                }
                if (!BoundMeshes.TryGetValue(original.sharedMesh, out var mesh) || mesh == null)
                {
                    mesh = UnityEngine.Object.Instantiate(skin.sharedMesh);
                    mesh.name = skin.name;
                    mesh.bindposes = poses;
                    BoundMeshes[original.sharedMesh] = mesh;
                }
                changes.Add((target, mesh, mapped, skin.sharedMaterial));
            }
            foreach (var change in changes)
            {
                change.target.sharedMesh = change.mesh;
                change.target.bones = change.bones;
                change.target.sharedMaterial = change.material;
                var bounds = change.target.localBounds;
                bounds.Expand(bounds.size * .35f);
                change.target.localBounds = bounds;
            }
            return true;
        }
    }
}
