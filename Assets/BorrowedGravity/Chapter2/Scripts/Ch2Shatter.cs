using System.Collections.Generic;
using UnityEngine;

namespace BorrowGravity.Chapter2
{
    /// <summary>
    /// Breaks a robot apart when it is destroyed: its meshes are cut into chunks (by splitting the triangles
    /// into a coarse 3D grid), and every chunk flies off as its own physics body, tumbling, bouncing off the
    /// floor and walls, some trailing sparks and smoke, then fading away. Works on any robot model, whole-mesh
    /// or multi-part, as long as the mesh is readable; otherwise falls back to flung panels in its materials.
    /// </summary>
    public static class Ch2Shatter
    {
        const int MaxChunks = 16;

        public static void Break(IEnumerable<Renderer> renderers, Vector3 center, float force)
        {
            var chunks = new Dictionary<Vector3Int, ChunkBuilder>();
            var fallback = new List<Material>();
            Bounds all = default;
            bool hasBounds = false;
            foreach (var r in renderers)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!hasBounds) { all = r.bounds; hasBounds = true; } else all.Encapsulate(r.bounds);
            }
            if (!hasBounds) return;
            float cell = Mathf.Max(0.22f, all.size.magnitude / 3.6f);

            foreach (var r in renderers)
            {
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                Mesh mesh = null;
                bool baked = false;
                if (r is SkinnedMeshRenderer skinned)
                {
                    mesh = new Mesh();
                    skinned.BakeMesh(mesh, true);
                    baked = true;
                }
                else if (r.TryGetComponent(out MeshFilter filter)) mesh = filter.sharedMesh;
                if (mesh == null) continue;
                if (!mesh.isReadable) { fallback.AddRange(r.sharedMaterials); continue; }

                var verts = mesh.vertices;
                var normals = mesh.normals;
                var uvs = mesh.uv;
                var toWorld = r.transform.localToWorldMatrix;
                var mats = r.sharedMaterials;
                for (int sub = 0; sub < mesh.subMeshCount && sub < mats.Length; sub++)
                {
                    var tris = mesh.GetTriangles(sub);
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        Vector3 a = toWorld.MultiplyPoint3x4(verts[tris[t]]);
                        Vector3 b = toWorld.MultiplyPoint3x4(verts[tris[t + 1]]);
                        Vector3 c = toWorld.MultiplyPoint3x4(verts[tris[t + 2]]);
                        Vector3 mid = (a + b + c) / 3f - all.min;
                        var key = new Vector3Int(Mathf.FloorToInt(mid.x / cell), Mathf.FloorToInt(mid.y / cell), Mathf.FloorToInt(mid.z / cell));
                        if (!chunks.TryGetValue(key, out var chunk))
                        {
                            if (chunks.Count >= MaxChunks) key = Nearest(chunks, key);
                            if (!chunks.TryGetValue(key, out chunk)) chunks[key] = chunk = new ChunkBuilder();
                        }
                        Vector3 na = normals.Length > 0 ? toWorld.MultiplyVector(normals[tris[t]]).normalized : Vector3.up;
                        Vector3 nb = normals.Length > 0 ? toWorld.MultiplyVector(normals[tris[t + 1]]).normalized : Vector3.up;
                        Vector3 nc = normals.Length > 0 ? toWorld.MultiplyVector(normals[tris[t + 2]]).normalized : Vector3.up;
                        Vector2 ua = uvs.Length > 0 ? uvs[tris[t]] : Vector2.zero;
                        Vector2 ub = uvs.Length > 0 ? uvs[tris[t + 1]] : Vector2.zero;
                        Vector2 uc = uvs.Length > 0 ? uvs[tris[t + 2]] : Vector2.zero;
                        chunk.Add(mats[sub], a, b, c, na, nb, nc, ua, ub, uc);
                    }
                }
                if (baked) Object.Destroy(mesh);
            }

            int index = 0;
            foreach (var chunk in chunks.Values)
            {
                if (chunk.Empty) continue;
                Spawn(chunk, center, force, index++);
            }
            if (fallback.Count > 0) Panels(fallback, all, center, force);
        }

        static Vector3Int Nearest(Dictionary<Vector3Int, ChunkBuilder> chunks, Vector3Int key)
        {
            Vector3Int best = key; int bestD = int.MaxValue;
            foreach (var k in chunks.Keys)
            {
                int d = (k - key).sqrMagnitude;
                if (d < bestD) { bestD = d; best = k; }
            }
            return best;
        }

        static void Spawn(ChunkBuilder chunk, Vector3 center, float force, int index)
        {
            var go = new GameObject("Robot chunk");
            var (mesh, materials, bounds) = chunk.Build();
            go.transform.position = bounds.center;
            // the mesh was built around the chunk centre
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            // scorched: the pieces come out darker than the robot was
            var mpb = new MaterialPropertyBlock();
            mpb.SetColor("_BaseColor", new Color(0.55f, 0.5f, 0.48f));
            mr.SetPropertyBlock(mpb);
            var box = go.AddComponent<BoxCollider>();
            box.size = Vector3.Max(bounds.size, Vector3.one * 0.06f);
            go.layer = 2; // never blocks shots or ground checks
            var body = go.AddComponent<Rigidbody>();
            body.mass = Mathf.Clamp(bounds.size.x * bounds.size.y * bounds.size.z * 40f, 0.3f, 6f);
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            Vector3 away = (bounds.center - center);
            away = away.sqrMagnitude < 0.001f ? Random.onUnitSphere : away.normalized;
            body.linearVelocity = (away * Random.Range(0.6f, 1.2f) + Vector3.up * Random.Range(0.5f, 1.1f) + Random.insideUnitSphere * 0.4f) * force;
            body.angularVelocity = Random.insideUnitSphere * 14f;
            go.AddComponent<Ch2Fade>().life = Random.Range(4.5f, 6.5f);
            go.AddComponent<Ch2ChunkMesh>().mesh = mesh;
            if (index % 3 == 0) Trail(go.transform);
        }

        /// <summary>Sparks and smoke that stream behind a flying piece for a second.</summary>
        static void Trail(Transform piece)
        {
            var go = new GameObject("Chunk trail");
            go.transform.SetParent(piece, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 1.3f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.12f, 0.3f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = -0.05f;
            var emission = ps.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(26f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(new Color(1f, 0.6f, 0.2f), 0f), new GradientColorKey(new Color(0.12f, 0.11f, 0.12f), 0.3f), new GradientColorKey(new Color(0.05f, 0.05f, 0.06f), 1f) },
                      new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0.45f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 2f));
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = SmokeMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ps.Play();
        }

        static Material smoke;
        static Material SmokeMat
        {
            get
            {
                if (smoke != null) return smoke;
                var s = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default");
                smoke = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
                if (smoke.HasProperty("_Surface"))
                {
                    smoke.SetFloat("_Surface", 1f);
                    smoke.SetFloat("_Blend", 0f);
                    smoke.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    smoke.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    smoke.SetInt("_ZWrite", 0);
                    smoke.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                    smoke.renderQueue = 3050;
                }
                if (smoke.HasProperty("_BaseMap")) smoke.SetTexture("_BaseMap", Ch2Fx.Soft);
                if (smoke.HasProperty("_MainTex")) smoke.SetTexture("_MainTex", Ch2Fx.Soft);
                return smoke;
            }
        }

        static void Panels(List<Material> materials, Bounds bounds, Vector3 center, float force)
        {
            for (int i = 0; i < 9; i++)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.name = "Robot panel";
                p.layer = 2;
                p.transform.position = bounds.center + Vector3.Scale(Random.insideUnitSphere, bounds.extents * 0.7f);
                p.transform.rotation = Random.rotation;
                p.transform.localScale = new Vector3(Random.Range(0.15f, 0.35f), Random.Range(0.04f, 0.1f), Random.Range(0.12f, 0.3f));
                p.GetComponent<MeshRenderer>().sharedMaterial = materials[i % materials.Count];
                var body = p.AddComponent<Rigidbody>();
                body.mass = 0.5f;
                body.linearVelocity = ((p.transform.position - center).normalized + Vector3.up) * force * Random.Range(0.5f, 1f);
                body.angularVelocity = Random.insideUnitSphere * 14f;
                p.AddComponent<Ch2Fade>().life = Random.Range(4f, 6f);
            }
        }

        sealed class ChunkBuilder
        {
            readonly Dictionary<Material, List<int>> subs = new Dictionary<Material, List<int>>();
            readonly List<Vector3> v = new List<Vector3>();
            readonly List<Vector3> n = new List<Vector3>();
            readonly List<Vector2> u = new List<Vector2>();
            public bool Empty => v.Count == 0;

            public void Add(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Vector2 ua, Vector2 ub, Vector2 uc)
            {
                if (m == null) return;
                if (!subs.TryGetValue(m, out var list)) subs[m] = list = new List<int>();
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                n.Add(na); n.Add(nb); n.Add(nc);
                u.Add(ua); u.Add(ub); u.Add(uc);
                list.Add(i); list.Add(i + 1); list.Add(i + 2);
            }

            public (Mesh, Material[], Bounds) Build()
            {
                var bounds = new Bounds(v[0], Vector3.zero);
                foreach (var p in v) bounds.Encapsulate(p);
                var local = new Vector3[v.Count];
                for (int i = 0; i < v.Count; i++) local[i] = v[i] - bounds.center;
                var mesh = new Mesh { indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
                mesh.vertices = local;
                mesh.normals = n.ToArray();
                mesh.uv = u.ToArray();
                mesh.subMeshCount = subs.Count;
                var mats = new Material[subs.Count];
                int s = 0;
                foreach (var kv in subs) { mats[s] = kv.Key; mesh.SetTriangles(kv.Value, s, false); s++; }
                mesh.RecalculateBounds();
                return (mesh, mats, bounds);
            }
        }
    }

    /// <summary>Frees a chunk's runtime mesh when the chunk goes away.</summary>
    public class Ch2ChunkMesh : MonoBehaviour
    {
        public Mesh mesh;
        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
