using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace BorrowGravity.Chapter2.EditorTools
{
    /// <summary>
    /// Chapter 2 collision repair. The station's prop meshes (counters, benches, tanks...) are each one merged mesh
    /// with a single non-convex MeshCollider. Those are hollow shells: a jumping player that clips an edge gets pushed
    /// inside and then walks straight through. This splits every such mesh into its connected pieces and gives each piece
    /// a solid convex collider, so the player can stand on props but never pass through them.
    /// Safe to run again: it removes the colliders it made before rebuilding them.
    /// </summary>
    [InitializeOnLoad]
    public static class Ch2ColliderFix
    {
        // Chapter2Builder rebuilds and saves the scene from scratch; re-apply the fix on every save of that scene,
        // so a rebuild can never bring the walk-through colliders back.
        static Ch2ColliderFix()
        {
            EditorSceneManager.sceneSaving += (scene, path) =>
            {
                if (!path.EndsWith("Chapter2_Stage2.unity")) return;
                var station = System.Array.Find(scene.GetRootGameObjects(), g => g.name == "Station");
                if (station != null && NeedsFix(station)) Run();
                if (station != null && Ch2EnvPatches.Missing()) Ch2EnvPatches.Apply();
            };
        }

        static bool NeedsFix(GameObject station)
        {
            foreach (var mc in station.GetComponentsInChildren<MeshCollider>(true))
                if (mc.enabled && IsSource(mc)) return true;
            return false;
        }

        static bool IsSource(MeshCollider mc)
        {
            if (mc.convex || mc.sharedMesh == null || mc.isTrigger || mc.name == ChildName) return false;
            if (mc.name.StartsWith("Door") || mc.name.StartsWith("door")) return false; // moved by Ch2Station
            // A convex hull fills the opening of an arch and blocks movement and shots through it.
            if (mc.name.StartsWith("metal-archway", System.StringComparison.OrdinalIgnoreCase)) return false;
            for (var p = mc.transform.parent; p != null; p = p.parent)
                if (p.name.Contains("Enemies_Pickups") || p.name.Contains("Gameplay_Markers")) return false; // gameplay owns these
            if (IsProp(mc.name)) return true;
            // anything small enough to walk around (not a room shell, corridor or floor) must be solid
            var r = mc.GetComponent<Renderer>();
            var size = r != null ? r.bounds.size : mc.bounds.size;
            return Mathf.Max(size.x, Mathf.Max(size.y, size.z)) < 8f && Mathf.Min(size.x, size.z) > 0.25f;
        }

        const string ChildName = "__SolidCollider";
        static readonly string[] PropKeys = { "_Props", "_Machinery", "_Tanks", "Rocket_Crew", "Engineer_Seat", "hospital-bed", "medit_box", "MissileLocker", "Railing" };

        [MenuItem("BorrowGravity/Chapter 2/Fix Prop Colliders")]
        public static void Run()
        {
            var station = GameObject.Find("Station");
            if (station == null) { Debug.LogWarning("[Ch2ColliderFix] No 'Station' in the open scene."); return; }
            int meshes = 0, pieces = 0;
            var sources = new List<MeshCollider>();
            foreach (var mc in station.GetComponentsInChildren<MeshCollider>(true))
                if (IsSource(mc)) sources.Add(mc);
            foreach (var mc in sources)
            {
                pieces += Split(mc);
                meshes++;
            }
            foreach (var mc in station.GetComponentsInChildren<MeshCollider>(true))
                if (mc.name == ChildName) mc.gameObject.isStatic = true;
            EditorSceneManager.MarkSceneDirty(station.scene);
            Debug.Log($"[Ch2ColliderFix] Rebuilt {meshes} prop meshes into {pieces} solid colliders.");
        }

        /// <summary>
        /// Walks a player-sized capsule into every wall it can find, holding forward and double-jumping,
        /// and reports the spots where it ends up on the far side.
        /// </summary>
        [MenuItem("BorrowGravity/Chapter 2/Run Wall Tunnel Test")]
        public static void TunnelTestMenu() => Debug.Log(TunnelTest());

        public static string TunnelTest() => TunnelTest(1f, 4f);

        public static string TunnelTest(float probeHeight, float step)
        {
            var sb = new System.Text.StringBuilder();
            var prev = Physics.simulationMode; Physics.simulationMode = SimulationMode.Script;
            var go = new GameObject("__TunnelTest");
            var cap = go.AddComponent<CapsuleCollider>(); cap.radius = 0.4f; cap.height = 1.8f;
            var rb = go.AddComponent<Rigidbody>();
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.freezeRotation = true; rb.useGravity = false;
            const int mask = ~(1 << 2);
            var walls = new List<KeyValuePair<Vector3, Vector3>>();
            var seen = new HashSet<Vector3Int>();
            RaycastHit h;
            for (float x = -90; x <= 270; x += step)
            for (float z = -60; z <= 60; z += step)
            {
                if (!Physics.Raycast(new Vector3(x, 4.5f, z), Vector3.down, out h, 6f, mask, QueryTriggerInteraction.Ignore) || h.normal.y < 0.8f) continue;
                var o = new Vector3(x, h.point.y + probeHeight, z);
                if (Physics.CheckSphere(o, 0.45f, mask, QueryTriggerInteraction.Ignore)) continue;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * 45f * Mathf.Deg2Rad;
                    var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                    if (Physics.Raycast(o, d, out h, 8f, mask, QueryTriggerInteraction.Ignore) && Mathf.Abs(h.normal.y) < 0.3f &&
                        seen.Add(Vector3Int.RoundToInt(h.point / 2f)))
                        walls.Add(new KeyValuePair<Vector3, Vector3>(h.point, -h.normal));
                }
            }
            int tested = 0, through = 0;
            float g = 9.81f * 2f;
            foreach (var w in walls)
            {
                var dir = new Vector3(w.Value.x, 0, w.Value.z).normalized;
                if (dir == Vector3.zero) continue;
                var start = w.Key - dir * 1.3f;
                if (!Physics.Raycast(start + Vector3.up * 0.2f, Vector3.down, out h, 3f, mask, QueryTriggerInteraction.Ignore)) continue;
                start.y = h.point.y + 0.92f;
                if (Physics.CheckCapsule(start + Vector3.up * 0.5f, start - Vector3.up * 0.5f, 0.41f, mask, QueryTriggerInteraction.Ignore)) continue;
                tested++;
                go.transform.position = start; rb.position = start; rb.linearVelocity = Vector3.zero; Physics.SyncTransforms();
                for (int s = 0; s < 90; s++)
                {
                    float vy = rb.linearVelocity.y - g * 0.02f;
                    if (s == 0) vy = 7f;
                    if (s == 12) vy = Mathf.Max(vy, 5.25f);
                    rb.linearVelocity = dir * 6f + Vector3.up * vy;
                    Physics.Simulate(0.02f);
                }
                var end = rb.position;
                float pen = Vector3.Dot(end - w.Key, dir);
                bool onTop = end.y > w.Key.y + 0.6f; // climbed onto a low prop: fine
                if (pen > 0.6f && !onTop)
                {
                    through++;
                    var hit = Physics.OverlapSphere(w.Key - dir * 0.05f, 0.1f, mask, QueryTriggerInteraction.Ignore);
                    sb.AppendLine(w.Key.ToString("F1") + " dir=" + dir.ToString("F1") + " pen=" + pen.ToString("F1") + " endY=" + end.y.ToString("F1") + " " + (hit.Length > 0 ? hit[0].name + "/" + hit[0].transform.parent?.name : "?"));
                }
            }
            Object.DestroyImmediate(go);
            Physics.simulationMode = prev;
            return $"walls {walls.Count} tested {tested} passed-through {through}\n" + sb;
        }

        static bool IsProp(string n)
        {
            foreach (var k in PropKeys) if (n.Contains(k)) return true;
            return false;
        }

        static int Split(MeshCollider source)
        {
            var t = source.transform;
            for (int i = t.childCount - 1; i >= 0; i--)
                if (t.GetChild(i).name == ChildName) Object.DestroyImmediate(t.GetChild(i).gameObject);

            var mesh = source.sharedMesh;
            var verts = mesh.vertices;
            var tris = mesh.triangles;

            // weld by position (FBX splits vertices on UV / normal seams)
            var weld = new int[verts.Length];
            var byPos = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < verts.Length; i++)
            {
                var key = Vector3Int.RoundToInt(verts[i] * 1000f);
                if (!byPos.TryGetValue(key, out int w)) { w = i; byPos[key] = i; }
                weld[i] = w;
            }
            var parent = new int[verts.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            int Find(int x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            void Union(int a, int b) { a = Find(a); b = Find(b); if (a != b) parent[a] = b; }
            for (int i = 0; i < tris.Length; i += 3)
            {
                Union(weld[tris[i]], weld[tris[i + 1]]);
                Union(weld[tris[i]], weld[tris[i + 2]]);
            }

            var islands = new Dictionary<int, List<Vector3>>();
            var seen = new HashSet<int>();
            for (int i = 0; i < tris.Length; i++)
            {
                int v = tris[i];
                if (!seen.Add(v)) continue;
                int root = Find(weld[v]);
                if (!islands.TryGetValue(root, out var list)) islands[root] = list = new List<Vector3>();
                list.Add(verts[v]);
            }

            int made = 0;
            foreach (var pts in islands.Values)
            {
                var b = new Bounds(pts[0], Vector3.zero);
                foreach (var p in pts) b.Encapsulate(p);
                var size = Vector3.Scale(b.size, t.lossyScale);
                if (size.x < 0.12f && size.y < 0.12f || size.y < 0.12f && size.z < 0.12f || size.x < 0.12f && size.z < 0.12f) continue; // wires, tiny trim
                var go = new GameObject(ChildName) { layer = source.gameObject.layer };
                go.transform.SetParent(t, false);
                // flat or simple pieces get a box; anything else a convex hull of the piece
                float thin = Mathf.Min(b.size.x, Mathf.Min(b.size.y, b.size.z));
                if (thin < 0.2f || pts.Count < 8)
                {
                    // flat panels, shelves, table tops: a slab box at least 20 cm thick (hulls fail on coplanar points)
                    var bc = go.AddComponent<BoxCollider>();
                    bc.center = b.center;
                    bc.size = Vector3.Max(b.size, Vector3.one * 0.2f);
                    made++;
                    continue;
                }
                var hull = new Mesh { name = source.name + "_piece" + made };
                hull.SetVertices(pts);
                var idx = new int[(pts.Count / 3) * 3];
                for (int i = 0; i < idx.Length; i++) idx[i] = i;
                hull.SetTriangles(idx, 0);
                var mc = go.AddComponent<MeshCollider>();
                mc.cookingOptions = MeshColliderCookingOptions.CookForFasterSimulation | MeshColliderCookingOptions.EnableMeshCleaning | MeshColliderCookingOptions.WeldColocatedVertices;
                mc.sharedMesh = hull;
                mc.convex = true;
                made++;
            }
            source.enabled = false;
            return made;
        }
    }
}
