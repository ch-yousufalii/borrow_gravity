using System.Collections.Generic;
using UnityEngine;

namespace BorrowGravity.Chapter2
{
    /// <summary>
    /// A red laser fence across a doorway between two halls, with a code terminal beside it. The beams crackle
    /// like lightning (their shape is re-rolled many times a second) and bright pulses run along them between the
    /// emitter posts. Touching them burns and throws you back; a solid invisible wall stops you walking through.
    /// <see cref="Open"/> shuts them off top to bottom with sparks.
    /// </summary>
    public class Ch2LaserGate : MonoBehaviour
    {
        const int Beams = 6;
        const int Points = 22;
        static readonly Color Red = new Color(1f, 0.08f, 0.05f);

        public float width = 7.2f, height = 3.2f;
        public Transform terminal;
        public bool IsOpen { get; private set; }

        readonly List<LineRenderer> cores = new List<LineRenderer>();
        readonly List<LineRenderer> halos = new List<LineRenderer>();
        readonly List<Transform> pulses = new List<Transform>();
        readonly List<float> pulseT = new List<float>();
        readonly List<Light> postLights = new List<Light>();
        readonly List<Transform> emitters = new List<Transform>();
        BoxCollider wall;
        MeshRenderer terminalScreen;
        float nextShape, openTime = -1f, hum;

        /// <summary>Builds a gate whose beams run along the gate's local x axis, centred on its position.</summary>
        public static Ch2LaserGate Build(Vector3 floorCenter, Vector3 across, float width, float height, Vector3 terminalPos, Vector3 terminalFacing)
        {
            var go = new GameObject("Laser gate");
            go.transform.SetPositionAndRotation(floorCenter, Quaternion.LookRotation(Vector3.Cross(across, Vector3.up), Vector3.up));
            var gate = go.AddComponent<Ch2LaserGate>();
            gate.width = width;
            gate.height = height;
            gate.terminal = BuildTerminal(terminalPos, terminalFacing, out gate.terminalScreen);
            return gate;
        }

        void Start()
        {
            var coreMat = Ch2Fx.Glow(Ch2Fx.Streak, Color.Lerp(Red, Color.white, 0.35f), 4.5f);
            var haloMat = Ch2Fx.Glow(Ch2Fx.Streak, Red, 1.8f);
            for (int i = 0; i < Beams; i++)
            {
                cores.Add(Line("Beam core", coreMat, 0.035f));
                halos.Add(Line("Beam glow", haloMat, 0.2f));
                for (int k = 0; k < 2; k++)
                {
                    var holder = new GameObject("Pulse").transform;
                    holder.SetParent(transform, false);
                    Ch2Fx.GlowQuad(holder, Color.Lerp(Red, new Color(1f, 0.6f, 0.4f), 0.4f), 4f, 0.32f);
                    pulses.Add(holder);
                    pulseT.Add(Random.value);
                }
            }
            // emitter posts on both sides, with a red light each
            for (int s = -1; s <= 1; s += 2)
            {
                var post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(post.GetComponent<Collider>());
                post.name = "Emitter post";
                post.transform.SetParent(transform, false);
                post.transform.localPosition = new Vector3(s * width * 0.5f, height * 0.5f, 0f);
                post.transform.localScale = new Vector3(0.16f, height + 0.2f, 0.22f);
                post.GetComponent<MeshRenderer>().sharedMaterial = PostMat;
                for (int i = 0; i < Beams; i++)
                {
                    var node = new GameObject("Emitter").transform;
                    node.SetParent(post.transform.parent, false);
                    node.localPosition = new Vector3(s * (width * 0.5f - 0.1f), BeamHeight(i), 0f);
                    Ch2Fx.GlowQuad(node, Red, 3f, 0.22f);
                    emitters.Add(node);
                }
                var l = new GameObject("Emitter light").AddComponent<Light>();
                l.transform.SetParent(transform, false);
                l.transform.localPosition = new Vector3(s * (width * 0.5f - 0.4f), height * 0.5f, 0f);
                l.type = LightType.Point;
                l.color = Red;
                l.range = 6f;
                l.intensity = 2.2f;
                l.shadows = LightShadows.None;
                postLights.Add(l);
            }
            // the solid part: you cannot walk through, but shots and bolts pass (ignore-raycast layer)
            var wallGo = new GameObject("Laser wall") { layer = 2 };
            wallGo.transform.SetParent(transform, false);
            wall = wallGo.AddComponent<BoxCollider>();
            wall.center = new Vector3(0f, height * 0.5f, 0f);
            wall.size = new Vector3(width, height + 1f, 0.3f);
            Reshape();
        }

        float BeamHeight(int i) => Mathf.Lerp(0.25f, height - 0.15f, i / (float)(Beams - 1));

        LineRenderer Line(string name, Material m, float w)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var lr = go.AddComponent<LineRenderer>();
            lr.useWorldSpace = false;
            lr.positionCount = Points;
            lr.sharedMaterial = m;
            lr.widthMultiplier = w;
            lr.alignment = LineAlignment.View;
            lr.textureMode = LineTextureMode.Stretch;
            lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lr.receiveShadows = false;
            return lr;
        }

        /// <summary>New lightning shape for every beam: jagged in the middle, pinned at the emitters.</summary>
        void Reshape()
        {
            for (int i = 0; i < cores.Count; i++)
            {
                float y = BeamHeight(i);
                float seed = Random.value * 100f;
                for (int p = 0; p < Points; p++)
                {
                    float t = p / (float)(Points - 1);
                    float pin = Mathf.Sin(t * Mathf.PI); // zero at the posts
                    float jag = (Mathf.PerlinNoise(seed + t * 6f, Time.time * 3f) - 0.5f) * 0.22f + (Random.value - 0.5f) * 0.07f;
                    float jz = (Mathf.PerlinNoise(seed * 1.7f + t * 5f, Time.time * 2f) - 0.5f) * 0.14f;
                    var pos = new Vector3(Mathf.Lerp(-width * 0.5f + 0.1f, width * 0.5f - 0.1f, t), y + jag * pin, jz * pin);
                    cores[i].SetPosition(p, pos);
                    halos[i].SetPosition(p, pos);
                }
            }
        }

        void Update()
        {
            float t = Time.time;
            if (IsOpen)
            {
                // beams die from the top down, each with a pop of sparks
                float since = t - openTime;
                for (int i = 0; i < cores.Count; i++)
                {
                    bool on = since < (Beams - 1 - i) * 0.09f;
                    if (cores[i].enabled && !on)
                    {
                        Ch2Fx.Impact(transform.TransformPoint(new Vector3(Random.Range(-width * 0.4f, width * 0.4f), BeamHeight(i), 0f)), transform.forward, Red, true, 0.8f);
                        cores[i].enabled = halos[i].enabled = false;
                    }
                }
                foreach (var p in pulses) p.gameObject.SetActive(false);
                if (since > 0.6f) foreach (var e in emitters) if (e.gameObject.activeSelf) e.gameObject.SetActive(false);
                foreach (var l in postLights) l.intensity = Mathf.MoveTowards(l.intensity, 0f, Time.deltaTime * 3f);
                return;
            }
            var cam = Camera.main;
            // far-off gates hold their last shape: nobody can see the crackle from the next hall
            if (cam != null && (cam.transform.position - transform.position).sqrMagnitude > 45f * 45f) return;
            if (t >= nextShape) { nextShape = t + 0.045f; Reshape(); }
            // flicker
            for (int i = 0; i < cores.Count; i++)
            {
                float f = 0.75f + 0.25f * Mathf.PerlinNoise(i * 3.1f, t * 14f);
                cores[i].widthMultiplier = 0.03f * f;
                halos[i].widthMultiplier = 0.2f * f;
            }
            // pulses run back and forth along the beams
            for (int k = 0; k < pulses.Count; k++)
            {
                int beam = k / 2;
                pulseT[k] = Mathf.Repeat(pulseT[k] + Time.deltaTime * (k % 2 == 0 ? 0.55f : -0.42f), 1f);
                int idx = Mathf.Clamp(Mathf.RoundToInt(pulseT[k] * (Points - 1)), 0, Points - 1);
                pulses[k].localPosition = cores[beam].GetPosition(idx);
                if (cam != null) pulses[k].rotation = Quaternion.LookRotation(pulses[k].position - cam.transform.position);
                pulses[k].localScale = Vector3.one * (0.8f + 0.4f * Mathf.Sin(t * 20f + k));
            }
            if (cam != null)
                foreach (var e in emitters) e.rotation = Quaternion.LookRotation(e.position - cam.transform.position);
            foreach (var l in postLights) l.intensity = 2f + Mathf.PerlinNoise(t * 9f, l.transform.position.z) * 0.8f;
            if (terminalScreen != null) terminalScreen.sharedMaterial.SetColor("_BaseColor", new Color(1f, 0.18f, 0.1f) * (1.3f + 0.3f * Mathf.Sin(t * 4f)));
            // crackle now and then
            hum -= Time.deltaTime;
            if (hum <= 0f) { hum = Random.Range(0.6f, 1.6f); Ch2Audio.PlayAt(Ch2Sound.ImpactWall, transform.position + Vector3.up * Random.Range(0.5f, 2.5f), 0.25f, 14f); }
        }

        /// <summary>True when a point is touching the beams (used to burn the player).</summary>
        public bool Touching(Vector3 world, float radius)
        {
            if (IsOpen) return false;
            var p = transform.InverseTransformPoint(world);
            return Mathf.Abs(p.z) < radius + 0.15f && Mathf.Abs(p.x) < width * 0.5f && p.y > -0.5f && p.y < height + 0.5f;
        }

        public Vector3 PushDirection(Vector3 world)
        {
            var p = transform.InverseTransformPoint(world);
            return transform.forward * (p.z >= 0f ? 1f : -1f);
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            openTime = Time.time;
            if (wall != null) wall.enabled = false;
            Ch2Audio.PlayAt(Ch2Sound.Explosion, transform.position + Vector3.up * 1.5f, 0.35f, 40f);
            if (terminalScreen != null) terminalScreen.sharedMaterial.SetColor("_BaseColor", new Color(0.25f, 1f, 0.5f) * 1.6f);
        }

        static Material postMat;
        static Material PostMat
        {
            get
            {
                if (postMat != null) return postMat;
                postMat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.HideAndDontSave };
                postMat.SetColor("_BaseColor", new Color(0.12f, 0.13f, 0.15f));
                postMat.SetFloat("_Metallic", 0.6f);
                postMat.SetFloat("_Smoothness", 0.55f);
                return postMat;
            }
        }

        /// <summary>The code terminal: a console with a glowing screen (red while locked, green once open).</summary>
        static Transform BuildTerminal(Vector3 position, Vector3 facing, out MeshRenderer screen)
        {
            var root = new GameObject("Code terminal").transform;
            root.SetPositionAndRotation(position, Quaternion.LookRotation(facing, Vector3.up));
            var prefab = Resources.Load<GameObject>("Ch2Props/Terminal");
            if (prefab != null)
            {
                var model = Instantiate(prefab, root, false);
                model.name = "Model";
                model.transform.localScale = Vector3.one * 0.72f;
            }
            else
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.transform.SetParent(root, false);
                box.transform.localPosition = Vector3.up * 0.6f;
                box.transform.localScale = new Vector3(0.7f, 1.2f, 0.4f);
                box.GetComponent<MeshRenderer>().sharedMaterial = PostMat;
            }
            var holder = new GameObject("Screen").transform;
            holder.SetParent(root, false);
            holder.localPosition = new Vector3(0f, 1.25f, 0.42f);
            holder.localRotation = Quaternion.Euler(-12f, 180f, 0f);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(holder, false);
            q.transform.localScale = new Vector3(0.5f, 0.34f, 1f);
            screen = q.GetComponent<MeshRenderer>();
            screen.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { hideFlags = HideFlags.HideAndDontSave };
            screen.sharedMaterial.SetColor("_BaseColor", new Color(1f, 0.18f, 0.1f) * 1.4f);
            screen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var light = new GameObject("Screen light").AddComponent<Light>();
            light.transform.SetParent(holder, false);
            light.transform.localPosition = new Vector3(0f, 0f, -0.3f);
            light.type = LightType.Point;
            light.range = 2.5f;
            light.intensity = 1.2f;
            light.color = new Color(1f, 0.3f, 0.2f);
            return root;
        }
    }
}
