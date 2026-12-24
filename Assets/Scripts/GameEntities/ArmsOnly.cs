using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

public class ArmsOnly : MonoBehaviour
{
    void Start()
    {
        foreach (var smr in GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            // какие кости относятся к рукам (плечо и всё ниже)
            var roots = smr.rootBone.root.GetComponentsInChildren<Transform>()
                .Where(t => t.name.EndsWith("LeftArm") || t.name.EndsWith("RightArm"))
                .ToArray();
            bool[] isArm = smr.bones.Select(b => roots.Any(r => b.IsChildOf(r))).ToArray();

            var mesh = Instantiate(smr.sharedMesh); // копия, оригинал не меняется
            var weights = mesh.boneWeights;

            float W(int bone, float w) => isArm[bone] ? w : 0;
            bool Keep(int v)
            {
                var b = weights[v];
                return W(b.boneIndex0, b.weight0) + W(b.boneIndex1, b.weight1)
                     + W(b.boneIndex2, b.weight2) + W(b.boneIndex3, b.weight3) > 0.5f;
            }

            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                int[] tris = mesh.GetTriangles(s);
                var result = new List<int>();
                for (int i = 0; i < tris.Length; i += 3)
                    if (Keep(tris[i]) && Keep(tris[i + 1]) && Keep(tris[i + 2]))
                        result.AddRange(new[] { tris[i], tris[i + 1], tris[i + 2] });
                mesh.SetTriangles(result, s);
            }

            // копия целого тела: сама не видна, только отбрасывает тень
            var shadow = new GameObject(smr.name + "_Shadow").AddComponent<SkinnedMeshRenderer>();
            shadow.gameObject.layer = smr.gameObject.layer;
            shadow.transform.SetParent(smr.transform, false);
            shadow.sharedMesh = smr.sharedMesh; // пока ещё целый меш
            shadow.sharedMaterials = smr.sharedMaterials;
            shadow.bones = smr.bones;
            shadow.rootBone = smr.rootBone;
            shadow.localBounds = smr.localBounds;
            shadow.shadowCastingMode = ShadowCastingMode.ShadowsOnly;

            // видимые руки свою тень не отбрасывают
            smr.shadowCastingMode = ShadowCastingMode.Off;
            smr.sharedMesh = mesh;
        }
    }
}