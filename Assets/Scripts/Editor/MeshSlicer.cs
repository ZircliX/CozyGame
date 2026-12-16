using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CozyGame.Editor
{
    /// <summary>
    /// Maillage de travail de <see cref="MeshSlicer"/> : une simple liste de triangles (3 sommets chacun).
    /// Les sommets sont rapprochés par leur position : les coutures d'UV et de normales ne comptent pas comme des trous.
    /// </summary>
    public sealed class SliceMesh
    {
        public struct Vertex
        {
            public Vector3 Position;
            public Vector3 Normal;
            public Vector4 Tangent;
            public Vector2 Uv;

            public static Vertex Lerp(Vertex a, Vertex b, float t) => new()
            {
                Position = Vector3.Lerp(a.Position, b.Position, t),
                Normal = Vector3.Lerp(a.Normal, b.Normal, t).normalized,
                Tangent = WithHandedness(Vector3.Lerp(a.Tangent, b.Tangent, t).normalized, a.Tangent.w),
                Uv = Vector2.Lerp(a.Uv, b.Uv, t),
            };

            public static Vector4 WithHandedness(Vector3 tangent, float w) => new(tangent.x, tangent.y, tangent.z, w);
        }

        // Deux positions plus proches que ça (en mètres) sont le même point.
        private const float Precision = 1e-5f;

        /// <summary>Les sommets, trois par triangle.</summary>
        public readonly List<Vertex> Vertices = new();

        /// <summary>Copie un mesh, même si sa lecture est désactivée à l'import.</summary>
        public static SliceMesh From(Mesh mesh, Matrix4x4 matrix)
        {
            var result = new SliceMesh();
            using Mesh.MeshDataArray array = MeshUtility.AcquireReadOnlyMeshData(mesh);
            Mesh.MeshData data = array[0];
            int count = data.vertexCount;
            using var positions = new Unity.Collections.NativeArray<Vector3>(count, Unity.Collections.Allocator.TempJob);
            using var normals = new Unity.Collections.NativeArray<Vector3>(count, Unity.Collections.Allocator.TempJob);
            using var tangents = new Unity.Collections.NativeArray<Vector4>(count, Unity.Collections.Allocator.TempJob);
            using var uvs = new Unity.Collections.NativeArray<Vector2>(count, Unity.Collections.Allocator.TempJob);
            data.GetVertices(positions);
            if (mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Normal))
                data.GetNormals(normals);
            if (mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Tangent))
                data.GetTangents(tangents);
            if (mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
                data.GetUVs(0, uvs);

            // Un modèle en miroir inverse l'ordre des sommets.
            bool flipped = matrix.determinant < 0f;
            Matrix4x4 normalMatrix = matrix.inverse.transpose;
            for (int subMesh = 0; subMesh < data.subMeshCount; subMesh++)
            {
                using var indices = new Unity.Collections.NativeArray<int>(data.GetSubMesh(subMesh).indexCount, Unity.Collections.Allocator.TempJob);
                data.GetIndices(indices, subMesh);
                for (int i = 0; i < indices.Length; i += 3)
                {
                    for (int corner = 0; corner < 3; corner++)
                    {
                        int index = indices[i + (flipped ? 2 - corner : corner)];
                        result.Vertices.Add(new Vertex
                        {
                            Position = matrix.MultiplyPoint3x4(positions[index]),
                            Normal = normalMatrix.MultiplyVector(normals[index]).normalized,
                            Tangent = Vertex.WithHandedness(matrix.MultiplyVector(tangents[index]).normalized, tangents[index].w),
                            Uv = uvs[index],
                        });
                    }
                }
            }

            return result;
        }

        /// <summary>Le mesh Unity, avec <paramref name="pivot"/> pour origine.</summary>
        public Mesh ToMesh(string name, Vector3 pivot)
        {
            var unique = new Dictionary<Vertex, int>();
            var triangles = new int[Vertices.Count];
            for (int i = 0; i < Vertices.Count; i++)
            {
                if (!unique.TryGetValue(Vertices[i], out triangles[i]))
                    unique.Add(Vertices[i], triangles[i] = unique.Count);
            }

            List<Vertex> vertices = unique.OrderBy(pair => pair.Value).Select(pair => pair.Key).ToList();
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices.Select(vertex => vertex.Position - pivot).ToList());
            mesh.SetNormals(vertices.Select(vertex => vertex.Normal).ToList());
            mesh.SetTangents(vertices.Select(vertex => vertex.Tangent).ToList());
            mesh.SetUVs(0, vertices.Select(vertex => vertex.Uv).ToList());
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public float Area
        {
            get
            {
                float area = 0f;
                for (int i = 0; i < Vertices.Count; i += 3)
                    area += Cross(i).magnitude * 0.5f;
                return area;
            }
        }

        /// <summary>Volume enfermé. N'a de sens que pour un maillage fermé.</summary>
        public float Volume
        {
            get
            {
                float volume = 0f;
                for (int i = 0; i < Vertices.Count; i += 3)
                    volume += Vector3.Dot(Vertices[i].Position, Vector3.Cross(Vertices[i + 1].Position, Vertices[i + 2].Position)) / 6f;
                return volume;
            }
        }

        /// <summary>Centre de la surface.</summary>
        public Vector3 Centroid
        {
            get
            {
                Vector3 sum = Vector3.zero;
                float total = 0f;
                for (int i = 0; i < Vertices.Count; i += 3)
                {
                    float area = Cross(i).magnitude;
                    sum += (Vertices[i].Position + Vertices[i + 1].Position + Vertices[i + 2].Position) / 3f * area;
                    total += area;
                }

                return total > 0f ? sum / total : sum;
            }
        }

        /// <summary>Aucun trou : chaque arête est partagée par deux triangles.</summary>
        public bool IsClosed => OpenEdges().Count == 0;

        /// <summary>Nombre de morceaux qui ne se touchent pas.</summary>
        public int PartCount
        {
            get
            {
                var parents = new Dictionary<Vector3Int, Vector3Int>();
                Vector3Int Root(Vector3Int key)
                {
                    while (parents[key] != key)
                        key = parents[key] = parents[parents[key]];
                    return key;
                }

                for (int i = 0; i < Vertices.Count; i += 3)
                {
                    for (int corner = 0; corner < 3; corner++)
                        parents.TryAdd(Key(Vertices[i + corner]), Key(Vertices[i + corner]));
                    parents[Root(Key(Vertices[i + 1]))] = Root(Key(Vertices[i]));
                    parents[Root(Key(Vertices[i + 2]))] = Root(Key(Vertices[i]));
                }

                return parents.Keys.Count(key => parents[key] == key);
            }
        }

        public void AddTriangle(Vertex a, Vertex b, Vertex c)
        {
            // Un triangle réduit à une arête n'a pas de surface et fausserait la recherche des trous.
            if (Key(a) == Key(b) || Key(b) == Key(c) || Key(c) == Key(a))
                return;

            Vertices.Add(a);
            Vertices.Add(b);
            Vertices.Add(c);
        }

        /// <summary>
        /// Rebouche chaque trou par une face plate, d'une seule couleur (celle du bord). False si un contour n'est pas simple.
        /// </summary>
        /// <param name="facing">Si donné, la face doit regarder de ce côté : le contour d'un vide intérieur regarde à l'opposé et est refusé.</param>
        public bool TryClose(Vector3? facing = null)
        {
            // Le bouchon parcourt les arêtes ouvertes à l'envers.
            var next = new Dictionary<Vector3Int, Vertex>();
            foreach ((Vertex from, Vertex to) in OpenEdges())
            {
                if (!next.TryAdd(Key(to), from))
                    return false;
            }

            while (next.Count > 0)
            {
                var loop = new List<Vertex>();
                Vector3Int start = next.Keys.First();
                Vector3Int current = start;
                do
                {
                    if (!next.Remove(current, out Vertex vertex))
                        return false;

                    loop.Add(vertex);
                    current = Key(vertex);
                } while (current != start);

                if (loop.Count < 3 || !TryFill(loop, facing))
                    return false;
            }

            return true;
        }

        private bool TryFill(List<Vertex> loop, Vector3? facing)
        {
            Vector3 normal = Vector3.zero;
            for (int i = 0; i < loop.Count; i++)
                normal += Vector3.Cross(loop[i].Position - loop[0].Position, loop[(i + 1) % loop.Count].Position - loop[0].Position);
            if (normal.sqrMagnitude < 1e-18f)
                return false;

            normal.Normalize();
            if (facing.HasValue && Vector3.Dot(normal, facing.Value) < 0f)
                return false;

            Vector3 right = Vector3.Cross(normal, Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 up = Vector3.Cross(normal, right);
            Vector2[] points = loop.Select(vertex => new Vector2(Vector3.Dot(vertex.Position, right), Vector3.Dot(vertex.Position, up))).ToArray();
            if (!EarClipper.TryTriangulate(points, out List<int> triangles))
                return false;

            Vertex Cap(int index) => new()
            {
                Position = loop[index].Position,
                Normal = normal,
                Tangent = Vertex.WithHandedness(right, 1f),
                Uv = loop[0].Uv,
            };

            for (int i = 0; i < triangles.Count; i += 3)
                AddTriangle(Cap(triangles[i]), Cap(triangles[i + 1]), Cap(triangles[i + 2]));
            return true;
        }

        // Les arêtes qui n'ont pas de triangle de l'autre côté.
        private List<(Vertex from, Vertex to)> OpenEdges()
        {
            var edges = new Dictionary<(Vector3Int, Vector3Int), (Vertex, Vertex)>();
            for (int i = 0; i < Vertices.Count; i += 3)
            {
                for (int corner = 0; corner < 3; corner++)
                {
                    Vertex from = Vertices[i + corner];
                    Vertex to = Vertices[i + (corner + 1) % 3];
                    if (!edges.Remove((Key(to), Key(from))))
                        edges[(Key(from), Key(to))] = (from, to);
                }
            }

            return edges.Values.ToList();
        }

        private Vector3 Cross(int triangle) => Vector3.Cross(
            Vertices[triangle + 1].Position - Vertices[triangle].Position, Vertices[triangle + 2].Position - Vertices[triangle].Position);

        private static Vector3Int Key(Vertex vertex) => Vector3Int.RoundToInt(vertex.Position / Precision);
    }

    /// <summary>Coupe un maillage fermé en deux par un plan et rebouche la section des deux côtés. Outil d'éditeur.</summary>
    public static class MeshSlicer
    {
        // Un sommet plus proche du plan que ça (en mètres) est posé dessus : pas d'éclats minuscules.
        private const float OnPlane = 1e-4f;

        /// <summary>
        /// False si le plan ne coupe pas proprement : il passe à côté, longe une face, ou traverse un creux (section en anneau).
        /// </summary>
        public static bool TrySlice(SliceMesh source, Plane plane, out SliceMesh front, out SliceMesh back)
        {
            front = new SliceMesh();
            back = new SliceMesh();
            var corners = new SliceMesh.Vertex[3];
            var distances = new float[3];
            for (int i = 0; i < source.Vertices.Count; i += 3)
            {
                for (int corner = 0; corner < 3; corner++)
                {
                    corners[corner] = source.Vertices[i + corner];
                    float distance = plane.GetDistanceToPoint(corners[corner].Position);
                    distances[corner] = Mathf.Abs(distance) < OnPlane ? 0f : distance;
                }

                if (distances[0] == 0f && distances[1] == 0f && distances[2] == 0f)
                    return false;

                AddClipped(front, corners, distances, 1f);
                AddClipped(back, corners, distances, -1f);
            }

            return front.Vertices.Count > 0 && back.Vertices.Count > 0
                && front.TryClose(-plane.normal) && back.TryClose(plane.normal);
        }

        // Garde la partie du triangle du côté demandé (1 = devant, -1 = derrière).
        private static void AddClipped(SliceMesh target, SliceMesh.Vertex[] corners, float[] distances, float side)
        {
            var kept = new List<SliceMesh.Vertex>(4);
            for (int i = 0; i < 3; i++)
            {
                int j = (i + 1) % 3;
                if (distances[i] * side >= 0f)
                    kept.Add(corners[i]);
                if (distances[i] * distances[j] < 0f)
                    kept.Add(Cut(corners[i], distances[i], corners[j], distances[j]));
            }

            for (int i = 2; i < kept.Count; i++)
                target.AddTriangle(kept[0], kept[i - 1], kept[i]);
        }

        // Toujours calculé de l'arrière vers l'avant : les deux triangles d'une arête trouvent exactement le même point.
        private static SliceMesh.Vertex Cut(SliceMesh.Vertex a, float distanceA, SliceMesh.Vertex b, float distanceB) =>
            distanceA < distanceB
                ? SliceMesh.Vertex.Lerp(a, b, distanceA / (distanceA - distanceB))
                : SliceMesh.Vertex.Lerp(b, a, distanceB / (distanceB - distanceA));
    }

    /// <summary>Triangule un polygone simple (sens direct), en retirant ses oreilles une à une.</summary>
    public static class EarClipper
    {
        public static bool TryTriangulate(IReadOnlyList<Vector2> points, out List<int> triangles)
        {
            triangles = new List<int>();
            List<int> remaining = Enumerable.Range(0, points.Count).ToList();
            while (remaining.Count > 3)
            {
                int best = -1;
                float bestQuality = -1f;
                for (int i = 0; i < remaining.Count; i++)
                {
                    float quality = Quality(points, remaining, i);
                    if (quality > bestQuality)
                        (best, bestQuality) = (i, quality);
                }

                if (best < 0)
                    return false;

                AddEar(triangles, remaining, best);
                remaining.RemoveAt(best);
            }

            AddEar(triangles, remaining, 1);
            return true;
        }

        private static void AddEar(List<int> triangles, List<int> remaining, int i)
        {
            triangles.Add(remaining[(i + remaining.Count - 1) % remaining.Count]);
            triangles.Add(remaining[i]);
            triangles.Add(remaining[(i + 1) % remaining.Count]);
        }

        // Plus le triangle est équilibré, mieux c'est ; 0 = points alignés, négatif = pas une oreille.
        private static float Quality(IReadOnlyList<Vector2> points, List<int> remaining, int i)
        {
            int count = remaining.Count;
            Vector2 a = points[remaining[(i + count - 1) % count]];
            Vector2 b = points[remaining[i]];
            Vector2 c = points[remaining[(i + 1) % count]];
            float area = Cross(a, b, c);
            float size = (b - a).sqrMagnitude + (c - b).sqrMagnitude + (a - c).sqrMagnitude;
            float quality = size > 0f ? area / size : 0f;
            if (quality < -1e-5f)
                return -1f;

            for (int j = 2; j < count - 1; j++)
            {
                Vector2 point = points[remaining[(i + j) % count]];
                if (Cross(a, b, point) >= 0f && Cross(b, c, point) >= 0f && Cross(c, a, point) >= 0f)
                    return -1f;
            }

            return Mathf.Max(0f, quality);
        }

        private static float Cross(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    }
}
