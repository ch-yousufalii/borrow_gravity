using UnityEngine;

namespace BorrowGravity.Chapter2
{
    /// <summary>
    /// Personal energy shield (E away from consoles). While it is up it soaks every hit into its own health and
    /// slowly bleeds charge; when its health runs out it shatters and needs a few seconds before it recharges.
    /// Recharges on its own while lowered, once you have not been hit for a moment.
    /// </summary>
    public class Ch2Shield : MonoBehaviour
    {
        public const float Max = 100f;
        const float UpkeepPerSecond = 2.5f;   // drain just for holding it up
        const float RechargePerSecond = 9f;
        const float RechargeDelay = 2.5f;
        const float BrokenLockout = 4f;

        public float Health { get; private set; } = Max;
        public bool Up { get; private set; }
        public bool Broken => Time.time < brokenUntil;
        public float Fraction => Health / Max;

        float lastHit = -100f, brokenUntil = -100f, hitFlash, raise;
        static Texture2D edge;

        public void Toggle()
        {
            if (Up) { Lower(); return; }
            if (Broken || Health < 10f)
            {
                Sfx.Play(SfxId.Denied, 0.5f);
                return;
            }
            Up = true;
            raise = 1f;
            Ch2Audio.Play(Ch2Sound.Charge, 0.6f);
        }

        void Lower()
        {
            Up = false;
            Ch2Audio.Play(Ch2Sound.MagOut, 0.45f);
        }

        /// <summary>Takes a hit. Returns the damage that gets through to the player's health.</summary>
        public float Absorb(float amount)
        {
            if (!Up) return amount;
            lastHit = Time.time;
            hitFlash = 1f;
            Health -= amount;
            Ch2Audio.Play(Ch2Sound.ImpactWall, 0.5f);
            if (Health > 0f) return 0f;
            float through = -Health;
            Health = 0f;
            Break();
            return through;
        }

        void Break()
        {
            Up = false;
            brokenUntil = Time.time + BrokenLockout;
            Ch2Audio.Play(Ch2Sound.Explosion, 0.35f);
            var view = Camera.main != null ? Camera.main.GetComponent<Ch2FirstPersonCamera>() : null;
            if (view != null) view.Shake(0.5f);
        }

        void Update()
        {
            if (Up)
            {
                Health -= UpkeepPerSecond * Time.deltaTime;
                if (Health <= 0f) { Health = 0f; Break(); }
            }
            else if (!Broken && Time.time - lastHit > RechargeDelay)
                Health = Mathf.Min(Max, Health + RechargePerSecond * Time.deltaTime);
            hitFlash = Mathf.MoveTowards(hitFlash, 0f, Time.deltaTime * 3f);
            raise = Mathf.MoveTowards(raise, 0f, Time.deltaTime * 2.5f);
        }

        /// <summary>Full-screen shield tint (soft cyan edges that flare when hit). GUI space from UIKit.</summary>
        public void DrawOverlay(float w, float h)
        {
            if (!Up && hitFlash <= 0f) return;
            if (edge == null) edge = MakeEdge();
            float a = (Up ? 0.42f + 0.08f * Mathf.Sin(Time.time * 3f) : 0f) + hitFlash * 0.6f + raise * 0.4f;
            if (!Up) a = hitFlash * 0.5f;
            var c = Health < 25f && Up ? new Color(1f, 0.55f, 0.3f, a) : new Color(0.35f, 0.85f, 1f, a);
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(new Rect(0f, 0f, w, h), edge, ScaleMode.StretchToFill, true);
            GUI.color = old;
        }

        /// <summary>The shield row of the player card: label + bar.</summary>
        public void DrawBar(Rect r)
        {
            string label = Broken ? "SHIELD DOWN · " + Mathf.CeilToInt(brokenUntil - Time.time) + "s"
                : Up ? "SHIELD ON · " + Mathf.CeilToInt(Health)
                : "SHIELD · " + (Mathf.CeilToInt(Health)) + (ControlWords.Touch ? "" : "  [E]");
            var col = Broken ? new Color(1f, 0.45f, 0.35f) : Up ? MenuStyle.Focus : MenuStyle.Muted;
            MenuStyle.Text(new Rect(r.x, r.y, r.width, 16f), label, UIKit.Face.Heavy, 12, col, 0.04f, TextAnchor.MiddleLeft);
            var bar = new Rect(r.x, r.y + 20f, r.width, 5f);
            UIKit.Fill(bar, new Color(0.04f, 0.11f, 0.17f, 0.95f));
            var fill = new Rect(bar.x, bar.y, bar.width * Fraction, bar.height);
            UIKit.Fill(fill, Broken ? new Color(1f, 0.4f, 0.3f, 0.7f) : Up ? new Color(0.55f, 0.95f, 1f) : new Color(0.45f, 0.62f, 0.95f));
        }

        static Texture2D MakeEdge()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = Mathf.Abs(x / (n - 1f) * 2f - 1f), v = Mathf.Abs(y / (n - 1f) * 2f - 1f);
                    float d = Mathf.Max(u, v * 0.9f);
                    float a = Mathf.Clamp01((d - 0.62f) / 0.38f);
                    a = a * a;
                    // faint hex-ish scan lines
                    if (y % 6 == 0) a += 0.04f;
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(a)));
                }
            t.Apply();
            return t;
        }
    }
}
