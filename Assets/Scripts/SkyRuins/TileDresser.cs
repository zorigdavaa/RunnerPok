using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Splines;

/// <summary>
/// Adds curbs, deck sides, piers and roadside props to a road tile when it is spawned.
/// Everything follows the tile's own spline, so curved and sloped tiles are dressed as well.
/// Visual only: no colliders are added.
/// </summary>
public static class TileDresser
{
    const float Step = 2.5f;
    const float PropSpacing = 12.5f;
    const float CurbCenter = 9.15f;
    const float ArchSpacing = 240f;

    // Cross-section of the right-hand side: offset from the centre line, height, palette cell.
    static readonly Vector2[] Profile =
    {
        new Vector2(8.72f, -0.05f), new Vector2(8.76f, 0.22f), new Vector2(9.55f, 0.22f), new Vector2(9.6f, -0.45f),
        new Vector2(9.28f, -0.55f), new Vector2(9.28f, -1.75f), new Vector2(9.62f, -1.85f), new Vector2(9.55f, -2.45f),
        new Vector2(8.2f, -2.6f)
    };
    static readonly int[] ProfileColor = { 0, 0, 0, 2, 1, 2, 2, 2 };
    const int AccentCell = 17; // teal
    static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

    public static void Dress(Tile tile, LevelTheme theme, bool allowArch)
    {
        if (!theme) return;
        SplineExtrude road = tile.GetComponentInChildren<SplineExtrude>();
        if (!road || !road.Container || road.Container.Spline.Count < 2) return;

        SplineContainer path = road.Container;
        float length = path.CalculateLength();
        if (length < 1f) return;

        GameObject root = new GameObject("Dressing");
        root.transform.SetParent(tile.transform, false);

        GameObject curb = new GameObject("Curb");
        curb.transform.SetParent(root.transform, false);
        curb.AddComponent<MeshFilter>().sharedMesh = GetCurbMesh(tile, path, length);
        curb.AddComponent<MeshRenderer>().sharedMaterial = theme.propMaterial;

        // Side pushers slide in from beyond the edge and would pass through props.
        bool clearSides = false;
        foreach (LeftRightMover mover in tile.GetComponentsInChildren<LeftRightMover>(true))
        {
            if (mover.name.StartsWith("SidePush")) { clearSides = true; break; }
        }
        if (tile.GetComponentInChildren<RPushers>(true)) clearSides = true;

        int count = Mathf.FloorToInt(length / PropSpacing);
        for (int i = 0; i < count; i++)
        {
            float distance = (i + 0.5f) * PropSpacing;
            Sample(path, distance / length, out Vector3 pos, out Vector3 right, out Vector3 forward);
            Quaternion rot = Quaternion.LookRotation(forward, Vector3.up);
            if (i % 2 == 0) Place(theme.pier, pos, rot, root.transform);
            if (clearSides) continue;
            // Hash the world position so a tile respawned in the same place looks the same.
            int slot = Mathf.RoundToInt(pos.z / PropSpacing);
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject prop = slot % 2 == 0 ? theme.lantern : (slot % 4 == 1) == (side > 0) ? theme.planter : theme.banner;
                Quaternion facing = side > 0 ? rot : rot * Quaternion.Euler(0, 180, 0);
                Place(prop, pos + right * (CurbCenter * side) + Vector3.up * 0.2f, facing, root.transform);
            }
        }

        if (allowArch && theme.arch && IsStraightAndLevel(tile, path))
        {
            float start = tile.start.position.z;
            float next = Mathf.Ceil(start / ArchSpacing) * ArchSpacing;
            if (next < start + length && next > 1f)
            {
                Place(theme.arch, new Vector3(tile.start.position.x, tile.start.position.y, next), Quaternion.identity, root.transform);
            }
        }
    }

    public static void PlaceFinishGate(Vector3 position, LevelTheme theme, Transform parent)
    {
        if (theme) Place(theme.finishGate, position, Quaternion.identity, parent);
    }

    public static void PlayFinishEffect(Vector3 position, LevelTheme theme, Transform parent)
    {
        if (!theme) return;
        for (int side = -1; side <= 1; side += 2)
        {
            Place(theme.finishEffect, position + new Vector3(side * 5f, 3f, 14f), Quaternion.identity, parent);
        }
    }

    static bool IsStraightAndLevel(Tile tile, SplineContainer path)
    {
        if (path.Spline.Count != 2) return false;
        Vector3 delta = tile.end.position - tile.start.position;
        return Mathf.Abs(delta.x) < 0.1f && Mathf.Abs(delta.y) < 0.1f;
    }

    static void Place(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent)
    {
        if (prefab) Object.Instantiate(prefab, position, rotation, parent);
    }

    static void Sample(SplineContainer path, float t, out Vector3 pos, out Vector3 right, out Vector3 forward)
    {
        path.Evaluate(Mathf.Clamp01(t), out float3 p, out float3 tangent, out float3 _);
        pos = p;
        forward = new Vector3(tangent.x, 0, tangent.z);
        forward = forward.sqrMagnitude < 0.0001f ? Vector3.forward : forward.normalized;
        right = Vector3.Cross(Vector3.up, forward);
    }

    static Mesh GetCurbMesh(Tile tile, SplineContainer path, float length)
    {
        string key = tile.name;
        if (Cache.TryGetValue(key, out Mesh cached) && cached) return cached;

        int rings = Mathf.Max(1, Mathf.CeilToInt(length / Step)) + 1;
        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();
        Transform space = tile.transform;
        Vector3[] pos = new Vector3[rings], right = new Vector3[rings];
        for (int i = 0; i < rings; i++)
        {
            Sample(path, (float)i / (rings - 1), out pos[i], out right[i], out Vector3 _);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < rings - 1; i++)
            {
                for (int k = 0; k < Profile.Length - 1; k++)
                {
                    int cell = k < 3 && i % 4 == 0 ? AccentCell : ProfileColor[k];
                    int first = verts.Count;
                    AddPoint(i, k, 0.75f); AddPoint(i + 1, k, 0.75f); AddPoint(i, k + 1, 0.6f); AddPoint(i + 1, k + 1, 0.6f);
                    if (side > 0) tris.AddRange(new[] { first, first + 1, first + 2, first + 2, first + 1, first + 3 });
                    else tris.AddRange(new[] { first, first + 2, first + 1, first + 2, first + 3, first + 1 });

                    void AddPoint(int ring, int p, float shade)
                    {
                        Vector3 world = pos[ring] + right[ring] * (Profile[p].x * side) + Vector3.up * Profile[p].y;
                        verts.Add(space.InverseTransformPoint(world));
                        uvs.Add(new Vector2((cell % 8 + 0.5f) / 8f, 1f - (cell / 8 + 1) / 4f + shade / 4f));
                    }
                }
            }
        }
        Mesh mesh = new Mesh { name = "Curb " + key };
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        mesh.UploadMeshData(true);
        Cache[key] = mesh;
        return mesh;
    }
}
