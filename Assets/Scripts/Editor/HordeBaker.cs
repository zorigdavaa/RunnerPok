using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Turns the animations of the horde's enemies into plain meshes, one for each frame, so that a hundred can be shown at once.</summary>
public static class HordeBaker
{
    const string Folder = "Assets/Prefabs/Horde";
    const int MoveFrames = 10, AttackFrames = 6;

    [MenuItem("Tools/Horde/Bake Enemies")]
    public static void Bake()
    {
        HordeSettings set = HordeSettings.Instance;
        string path = Folder + "/HordeFrames.asset";
        AssetDatabase.DeleteAsset(path);
        var holder = ScriptableObject.CreateInstance<HordeFrames>();
        AssetDatabase.CreateAsset(holder, path);
        var done = new Dictionary<Animal, HordeSettings.Kind>();
        foreach (var kind in set.kinds)
        {
            if (done.TryGetValue(kind.source, out var same))
            {
                kind.move = same.move; kind.attack = same.attack; kind.material = same.material; kind.moveSeconds = same.moveSeconds;
                continue;
            }
            GameObject copy = Object.Instantiate(kind.source.gameObject);
            try
            {
                var animator = copy.GetComponentInChildren<Animator>();
                var skin = copy.GetComponentInChildren<SkinnedMeshRenderer>();
                var clips = animator.runtimeAnimatorController.animationClips;
                AnimationClip move = clips.First(x => x.name.EndsWith("FWD")), attack = clips.First(x => x.name.StartsWith("Attack01"));
                kind.move = Frames(copy, animator, skin, move, MoveFrames, true, holder, kind.name + " move");
                kind.attack = Frames(copy, animator, skin, attack, AttackFrames, false, holder, kind.name + " attack");
                kind.material = skin.sharedMaterial;
                kind.moveSeconds = move.length;
            }
            finally { Object.DestroyImmediate(copy); }
            done[kind.source] = kind;
        }
        EditorUtility.SetDirty(set);
        AssetDatabase.SaveAssets();
    }

    static Mesh[] Frames(GameObject root, Animator animator, SkinnedMeshRenderer skin, AnimationClip clip, int count, bool loops, Object holder, string name)
    {
        root.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var frames = new Mesh[count];
        for (int i = 0; i < count; i++)
        {
            clip.SampleAnimation(animator.gameObject, clip.length * i / (loops ? count : count - 1f));
            var baked = new Mesh();
            skin.BakeMesh(baked, true);
            Matrix4x4 place = root.transform.worldToLocalMatrix * skin.transform.localToWorldMatrix;
            var mesh = new Mesh { name = name + " " + i, indexFormat = baked.indexFormat };
            mesh.vertices = baked.vertices.Select(place.MultiplyPoint3x4).ToArray();
            mesh.normals = baked.normals.Select(x => place.MultiplyVector(x).normalized).ToArray();
            mesh.uv = baked.uv;
            mesh.subMeshCount = 1;
            mesh.triangles = baked.triangles;
            mesh.RecalculateBounds();
            MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.Medium);
            MeshUtility.Optimize(mesh);
            Object.DestroyImmediate(baked);
            AssetDatabase.AddObjectToAsset(mesh, holder);
            frames[i] = mesh;
        }
        return frames;
    }
}
