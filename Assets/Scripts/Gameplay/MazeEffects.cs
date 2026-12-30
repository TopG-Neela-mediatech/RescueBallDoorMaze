using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace tmkoc.balldoormaze
{
    /// <summary>Many small copies of one sprite, drawn as one mesh (one draw call). Positions are maze units, y down, like everything on the board.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class ParticleLayer : MaskableGraphic
    {
        private struct Bit { public Vector2 pos, vel; public float age, life, from, to, rot, spin, drag; public Color32 colour; public int frame; }
        private const int Most = 160;

        private readonly List<Bit> bits = new List<Bit>(Most);
        private Sprite sprite;
        private int columns = 1;   // a sheet of columns x columns pictures
        public override Texture mainTexture => sprite != null ? sprite.texture : s_WhiteTexture;
        public int Count => bits.Count;

        public static ParticleLayer Create(string name, Transform board, Sprite sprite, int columns = 1)
        {
            var layer = UiKit.Node(name, board, Vector2.zero).gameObject.AddComponent<ParticleLayer>();
            layer.sprite = sprite; layer.columns = columns; layer.raycastTarget = false;
            layer.SetMaterialDirty();
            return layer;
        }

        /// <summary>A sprite that goes from one size to another, slows down by "drag" and fades out over its life.</summary>
        public void Add(Vector2 pos, Vector2 vel, float life, float from, float to, Color colour, float drag = 3f, float spin = 0f)
        {
            if (sprite == null) return;
            if (bits.Count >= Most) bits.RemoveAt(0);
            bits.Add(new Bit { pos = pos, vel = vel, life = life, from = from, to = to, colour = colour, drag = drag, spin = spin,
                rot = spin == 0f ? 0f : Random.value * Mathf.PI * 2f, frame = columns > 1 ? Random.Range(0, columns * columns) : 0 });
            SetVerticesDirty();
        }

        private void Update()
        {
            if (bits.Count == 0) return;
            float dt = Time.deltaTime;
            int kept = 0;
            for (int i = 0; i < bits.Count; i++)
            {
                Bit b = bits[i];
                b.age += dt;
                if (b.age >= b.life) continue;
                b.vel *= Mathf.Exp(-b.drag * dt);
                b.pos += b.vel * dt; b.rot += b.spin * dt;
                bits[kept++] = b;
            }
            bits.RemoveRange(kept, bits.Count - kept);
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float cell = 1f / columns;
            foreach (Bit b in bits)
            {
                float u = b.age / b.life, half = Mathf.Lerp(b.from, b.to, b.to > b.from ? 1f - (1f - u) * (1f - u) : u * u) * .5f;
                Color32 c = b.colour;
                c.a = (byte)(c.a * Mathf.Clamp01((1f - u) * 1.6f));
                float x = Mathf.Cos(b.rot) * half, y = Mathf.Sin(b.rot) * half;
                var at = new Vector3(b.pos.x, -b.pos.y);
                var uv = new Vector2(b.frame % columns * cell, b.frame / columns * cell);
                int n = vh.currentVertCount;
                vh.AddVert(at + new Vector3(-x + y, -y - x), c, uv);
                vh.AddVert(at + new Vector3(-x - y, -y + x), c, uv + new Vector2(0f, cell));
                vh.AddVert(at + new Vector3(x - y, y + x), c, uv + new Vector2(cell, cell));
                vh.AddVert(at + new Vector3(x + y, y - x), c, uv + new Vector2(cell, 0f));
                vh.AddTriangle(n, n + 1, n + 2); vh.AddTriangle(n, n + 2, n + 3);
            }
        }
    }

    /// <summary>The pictures of the particle effects (Particle Image kit, the same as the win confetti).</summary>
    [System.Serializable]
    public class EffectArt { public Sprite glow, twinkle, star, ring, puffs; }

    /// <summary>
    /// The sparkle of the maze while it is played: a soft trail behind the ball, a ring and stars when a tap button is pressed, sparks and dust
    /// when the ball knocks against a barrier, leaves at the hedge, dust at an empty hole, stars at the flag. All on the board, so it turns along.
    /// </summary>
    public class MazeEffects
    {
        private static readonly Color Gold = new Color32(0xFF, 0xD2, 0x3F, 255), Orange = new Color32(0xFF, 0x7E, 0x00, 255), Cream = new Color32(0xFF, 0xF6, 0xC8, 255),
            Pink = new Color32(0xFF, 0x8F, 0xC8, 255), Sky = new Color32(0x8F, 0xE3, 0xFF, 255), Leaf = new Color32(0xD2, 0xFF, 0x5A, 255);
        private static readonly Color[] Party = { Gold, Orange, Color.white, Pink, Sky };

        private readonly ParticleLayer trail, trailStars, dust, rings, stars, twinkles;
        private Vector2 lastDot, lastStar;
        private bool rolling;

        /// <summary>Call after the board picture and its buttons, before the ball: the trail lies under the ball.</summary>
        public MazeEffects(Transform board, EffectArt art)
        {
            trail = ParticleLayer.Create("Trail", board, art.glow);
            trailStars = ParticleLayer.Create("TrailStars", board, art.twinkle);
            dust = ParticleLayer.Create("Dust", board, art.puffs, 2);
            rings = ParticleLayer.Create("Rings", board, art.ring);
            stars = ParticleLayer.Create("Stars", board, art.star);
            twinkles = ParticleLayer.Create("Twinkles", board, art.twinkle);
        }
        /// <summary>Bursts are drawn in front of the ball and the flag.</summary>
        public void BurstsToFront() { dust.transform.SetAsLastSibling(); rings.transform.SetAsLastSibling(); stars.transform.SetAsLastSibling(); twinkles.transform.SetAsLastSibling(); }

        public int Count => trail.Count + trailStars.Count + dust.Count + rings.Count + stars.Count + twinkles.Count;

        private static Vector2 Around(float speed, float least = .5f) { float a = Random.value * Mathf.PI * 2f; return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * speed * Random.Range(least, 1f); }
        private static Color Any() => Party[Random.Range(0, Party.Length)];
        private static Color Fade(Color c, float a) { c.a = a; return c; }

        /// <summary>Every frame while the ball rolls: soft dots close together, the faster the brighter, and now and then a small star.</summary>
        public void Trail(Vector2 ball, float speed)
        {
            const float step = 4f;
            Vector2 d = ball - lastDot;
            if (!rolling || d.magnitude > 60f) { rolling = true; lastDot = lastStar = ball; return; }   // back at the start: no line across the maze
            float strength = Mathf.InverseLerp(15f, 160f, speed);
            for (int n = 0; d.magnitude >= step && n < 16; n++)
            {
                lastDot += d.normalized * step; d = ball - lastDot;
                if (strength > 0f) trail.Add(lastDot, Vector2.zero, .6f, 40f, 8f, Fade(Color.Lerp(Gold, Cream, strength), .22f + .26f * strength));
            }
            if (strength > .15f && (ball - lastStar).magnitude > 20f)
            {
                lastStar = ball;
                trailStars.Add(ball + Around(7f), Around(14f), .8f, 34f, 8f, Any(), 2f, Random.Range(-2f, 2f));
            }
        }
        public void StopTrail() => rolling = false;

        public void ButtonPressed(Vector2 at)
        {
            rings.Add(at, Vector2.zero, .55f, 20f, 120f, Color.white);
            rings.Add(at, Vector2.zero, .75f, 10f, 84f, Gold);
            for (int i = 0; i < 12; i++)
            {
                float a = (i + Random.value * .6f) / 12f * Mathf.PI * 2f;
                stars.Add(at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(130f, 210f), Random.Range(.6f, .9f), 26f, 10f, Any(), 3.4f, Random.Range(-5f, 5f));
            }
            for (int i = 0; i < 8; i++) twinkles.Add(at + Around(10f), Around(90f), Random.Range(.5f, .9f), 34f, 6f, Cream, 3f, 1f);
        }

        /// <summary>The ball knocks against a shut barrier: sparks fly back from the bar. "away" points from the bar to the ball.</summary>
        public void BarrierHit(Vector2 at, Vector2 away, float speed)
        {
            float power = Mathf.InverseLerp(20f, 180f, speed);
            var side = new Vector2(-away.y, away.x);
            int n = Mathf.RoundToInt(Mathf.Lerp(5f, 11f, power));
            for (int i = 0; i < n; i++)
                stars.Add(at, (away * Random.Range(.3f, 1f) + side * Random.Range(-1f, 1f)) * Mathf.Lerp(130f, 230f, power), Random.Range(.5f, .75f), 26f, 8f, i % 3 == 0 ? Color.white : i % 3 == 1 ? Gold : Orange, 3.5f, Random.Range(-6f, 6f));
            for (int i = -1; i <= 1; i += 2) dust.Add(at + side * i * 8f, side * i * 60f + away * 10f, .45f, 10f, 24f, Fade(Color.white, .6f), 3f, .5f);
            rings.Add(at, Vector2.zero, .3f, 12f, Mathf.Lerp(44f, 70f, power), Fade(Color.white, .9f));
        }

        public void BarrierOpens(Vector2 at, bool vertical)
        {
            for (int i = 0; i < 7; i++)
            {
                float t = Random.Range(-18f, 18f);
                dust.Add(at + (vertical ? new Vector2(t, 0f) : new Vector2(0f, t)), Around(30f), Random.Range(.5f, .8f), 14f, 34f, Fade(Color.white, .8f), 2f, .5f);
                twinkles.Add(at + (vertical ? new Vector2(-t, 0f) : new Vector2(0f, -t)), Around(60f), Random.Range(.6f, 1f), 32f, 6f, i % 2 == 0 ? Gold : Color.white, 2f, 1f);
            }
        }

        /// <summary>A good knock against the hedge: a few leaves.</summary>
        public void HedgeHit(Vector2 at, Vector2 away, float speed)
        {
            int n = Mathf.RoundToInt(Mathf.Lerp(2f, 6f, Mathf.InverseLerp(70f, 220f, speed)));
            for (int i = 0; i < n; i++) dust.Add(at, away * Random.Range(20f, 70f) + Around(45f), Random.Range(.35f, .6f), 13f, 5f, Leaf, 3f, 3f);
        }

        public void HoleDust(Vector2 at)
        {
            for (int i = 0; i < 9; i++) dust.Add(at + Around(12f), Around(60f), Random.Range(.5f, .8f), 14f, 32f, Fade(Color.white, .7f), 3f, .5f);
        }

        public void FlagStars(Vector2 at)
        {
            ButtonPressed(at);
            for (int i = 0; i < 14; i++) stars.Add(at, Around(270f, .4f), Random.Range(.8f, 1.2f), 32f, 10f, Any(), 2.6f, Random.Range(-5f, 5f));
        }

        /// <summary>A quiet glint, to show where to go.</summary>
        public void Glint(Vector2 at) => twinkles.Add(at + Around(15f), Vector2.zero, .8f, 10f, 34f, Cream, 0f, 1f);
    }
}
