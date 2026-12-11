using System;
using System.Collections.Generic;
using UnityEngine;

// Pixel-level Unity port of the supplied Pixelfx Implosion painter and simulation.
// Source: https://github.com/patch-gg/pixelfx/blob/main/src/fx/explosions/implosion.js
// Pixelfx adapts Sprite Fusion's open-source energy charge (MIT, Hugo Duprez, 2026).
internal sealed class ImplosionPixelRenderer : IDisposable
{
    private const int Width = 208;
    private const int Height = 184;
    private const int OriginX = 104;
    private const int OriginY = 92;
    private const int Seed = 2;
    private const float SourceSuctionDuration = 0.8f;

    private static readonly float[] Bayer =
    {
        0.5f / 16f, 8.5f / 16f, 2.5f / 16f, 10.5f / 16f,
        12.5f / 16f, 4.5f / 16f, 14.5f / 16f, 6.5f / 16f,
        3.5f / 16f, 11.5f / 16f, 1.5f / 16f, 9.5f / 16f,
        15.5f / 16f, 7.5f / 16f, 13.5f / 16f, 5.5f / 16f
    };

    private static readonly Vector2Int[] Cross =
    {
        new Vector2Int(1, 0), new Vector2Int(-1, 0),
        new Vector2Int(0, 1), new Vector2Int(0, -1)
    };

    private static readonly Vector2Int[] Diagonal =
    {
        new Vector2Int(1, 1), new Vector2Int(1, -1),
        new Vector2Int(-1, 1), new Vector2Int(-1, -1)
    };

    private readonly uint[] colorBuffer = new uint[Width * Height];
    private readonly uint[] lightBuffer = new uint[Width * Height];
    private readonly Color32[] outputPixels = new Color32[Width * Height];
    private readonly List<Particle> particles = new List<Particle>(128);
    private readonly List<Light> lights = new List<Light>(2);
    private readonly SpriteRenderer spriteRenderer;
    private readonly Texture2D texture;
    private readonly Sprite sprite;

    private PixelFxRandom random;
    private Grit[] grit;
    private uint[] palette;
    private float time;
    private float particleTime;
    private float suctionDuration;
    private float stillTime;
    private float burstDuration;
    private float pixelScale;
    private bool popped;
    private bool initialized;
    private bool disposed;

    private sealed class Grit
    {
        public float Angle;
        public float Distance;
        public float Start;
        public float Duration;
        public float Spin;
        public uint Color;
    }

    private enum ParticleKind
    {
        Mote,
        Streak,
        Vapour,
        Star
    }

    private sealed class Particle
    {
        public ParticleKind Kind;
        public float X;
        public float Y;
        public float VelocityX;
        public float VelocityY;
        public float Life;
        public float MaxLife;
        public float Size;
        public float Seed;
        public uint Color;
    }

    private sealed class Light
    {
        public float Radius;
        public float Strength;
        public float Life;
        public float MaxLife;
        public uint Color;
    }

    public ImplosionPixelRenderer(Transform parent)
    {
        texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
        {
            name = "Implosion Pixel Frame",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        sprite = Sprite.Create(
            texture,
            new Rect(0, 0, Width, Height),
            new Vector2(0.5f, 0.5f),
            1f);
        sprite.name = "Implosion Pixel Sprite";
        sprite.hideFlags = HideFlags.HideAndDontSave;

        GameObject visual = new GameObject("Implosion Pixel VFX");
        visual.transform.SetParent(parent, false);
        visual.transform.localPosition = Vector3.zero;
        spriteRenderer = visual.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = sprite;
        spriteRenderer.sortingLayerName = "Objects";
        spriteRenderer.sortingOrder = 12;
    }

    public void Initialize(float effectRadius, float suction, float pause, float burst)
    {
        random = new PixelFxRandom(Seed);
        palette = new[]
        {
            Hex(0x0a0614), Hex(0x1c1236), Hex(0x3a2470), Hex(0x6a44c0),
            Hex(0xa080f0), Hex(0xd8c8ff), Hex(0xffffff)
        };

        suctionDuration = Mathf.Approximately(suction, 0f) ? SourceSuctionDuration : suction;
        stillTime = suctionDuration + Mathf.Max(0.05f, pause);
        burstDuration = Mathf.Max(0.05f, burst);
        pixelScale = Mathf.Max(0.1f, effectRadius) / 70f;
        spriteRenderer.transform.localScale = Vector3.one * pixelScale;

        time = 0f;
        particleTime = 0f;
        popped = false;
        initialized = true;
        particles.Clear();
        lights.Clear();
        Array.Clear(colorBuffer, 0, colorBuffer.Length);
        Array.Clear(lightBuffer, 0, lightBuffer.Length);

        grit = new Grit[70];
        for (int i = 0; i < grit.Length; i++)
        {
            float start = random.Range(0f, 0.4f);
            grit[i] = new Grit
            {
                Start = start,
                Angle = random.Range(0f, Mathf.PI * 2f),
                Distance = random.Range(40f, 86f),
                Duration = random.Range(0.3f, suctionDuration - 0.04f - start),
                Spin = random.Sign() * random.Range(0.6f, 1.6f),
                Color = Pick(palette[2], palette[3], palette[4], Hex(0x4a4458), Hex(0x6e6880))
            };
        }

        Render();
    }

    public void Advance(float deltaTime)
    {
        if (!initialized || disposed || deltaTime <= 0f)
            return;

        int steps = Mathf.Max(1, Mathf.CeilToInt(deltaTime * 120f - 1e-9f));
        float step = deltaTime / steps;
        for (int i = 0; i < steps; i++)
            Step(step);
    }

    public void Render()
    {
        if (!initialized || disposed)
            return;

        Array.Clear(colorBuffer, 0, colorBuffer.Length);
        Array.Clear(lightBuffer, 0, lightBuffer.Length);

        float suctionProgress = Clamp01(time / suctionDuration);
        if (time < stillTime)
            DrawGathering(suctionProgress);
        else
            DrawRelease(Mathf.Max(0f, time - stillTime));

        DrawParticles();
        DrawLights();
        CompositeToTexture();
    }

    public void Dispose()
    {
        if (disposed)
            return;

        disposed = true;
        if (spriteRenderer != null)
            spriteRenderer.enabled = false;

        if (sprite != null)
            UnityEngine.Object.Destroy(sprite);
        if (texture != null)
            UnityEngine.Object.Destroy(texture);
    }

    private void Step(float deltaTime)
    {
        time += deltaTime;
        if (time < suctionDuration - 0.26f)
            SpawnSuctionParticles(deltaTime);

        if (!popped && time >= stillTime)
        {
            popped = true;
            lights.Add(new Light
            {
                Radius = 90f,
                Color = palette[4],
                Strength = 1f,
                Life = 0.4f,
                MaxLife = 0.4f
            });
            lights.Add(new Light
            {
                Radius = 30f,
                Color = palette[6],
                Strength = 0.9f,
                Life = 0.08f,
                MaxLife = 0.08f
            });

            for (int i = 0; i < 34; i++)
            {
                float angle = random.Range(0f, Mathf.PI * 2f);
                float speed = random.Range(120f, 330f);
                ParticleKind kind = random.Chance(0.6f) ? ParticleKind.Mote : ParticleKind.Star;
                float lifetime = random.Range(0.2f, 0.45f);
                uint color = Pick(palette[6], palette[5], palette[4]);
                float size = random.Range(0.8f, 1.8f);
                Spawn(
                    kind,
                    0f,
                    0f,
                    Mathf.Cos(angle) * speed,
                    Mathf.Sin(angle) * speed,
                    lifetime,
                    color,
                    size);
            }
        }

        UpdateParticles(deltaTime);
        CullParticles();
        UpdateLights(deltaTime);
    }

    private void SpawnSuctionParticles(float deltaTime)
    {
        float progress = time / suctionDuration;
        int count = 1 + Mathf.FloorToInt(progress * 4f);
        for (int i = 0; i < count; i++)
        {
            if (!random.Chance(0.9f))
                continue;

            float angle = random.Range(0f, Mathf.PI * 2f);
            float distance = random.Range(34f, 82f) * (1f - 0.3f * progress);
            float lifetime = random.Range(0.14f, 0.24f);
            float speed = distance * 3f / (Mathf.Exp(3f * lifetime) - 1f);
            float dx = Mathf.Cos(angle);
            float dy = Mathf.Sin(angle);
            Spawn(
                ParticleKind.Streak,
                dx * distance,
                dy * distance,
                -dx * speed,
                -dy * speed,
                lifetime,
                random.Chance(0.5f) ? palette[5] : palette[4]);
        }

        if (!random.Chance(14f * deltaTime))
            return;

        float vaporAngle = random.Range(0f, Mathf.PI * 2f);
        float vaporDistance = random.Range(50f, 80f);
        float vaporX = Mathf.Cos(vaporAngle) * vaporDistance;
        float vaporY = Mathf.Sin(vaporAngle) * vaporDistance;
        Spawn(
            ParticleKind.Vapour,
            vaporX,
            vaporY,
            -Mathf.Cos(vaporAngle) * 90f,
            -Mathf.Sin(vaporAngle) * 90f,
            random.Range(0.4f, 0.6f),
            palette[3],
            random.Range(3f, 5f));
    }

    private void Spawn(
        ParticleKind kind,
        float x,
        float y,
        float velocityX,
        float velocityY,
        float life,
        uint color,
        float size = 1f)
    {
        particles.Add(new Particle
        {
            Kind = kind,
            X = x,
            Y = y,
            VelocityX = velocityX,
            VelocityY = velocityY,
            Life = life,
            MaxLife = life,
            Color = color,
            Size = size,
            Seed = (float)(random.Next() * 100.0)
        });
    }

    private void UpdateParticles(float deltaTime)
    {
        particleTime += deltaTime;
        for (int i = particles.Count - 1; i >= 0; i--)
        {
            Particle particle = particles[i];
            particle.Life -= deltaTime;
            if (particle.Life <= 0f)
            {
                particles.RemoveAt(i);
                continue;
            }

            if (particle.Kind == ParticleKind.Streak)
            {
                particle.VelocityX += particle.VelocityX * 3f * deltaTime;
                particle.VelocityY += particle.VelocityY * 3f * deltaTime;
            }
            else if (particle.Kind == ParticleKind.Mote)
            {
                particle.VelocityX -= particle.VelocityX * 0.6f * deltaTime;
                particle.VelocityY -= particle.VelocityY * 0.6f * deltaTime;
            }
            else
            {
                float drag = particle.Kind == ParticleKind.Vapour ? 4f : 1.6f;
                particle.VelocityX -= particle.VelocityX * drag * deltaTime;
                particle.VelocityY -= particle.VelocityY * drag * deltaTime + 5f * deltaTime;
            }

            particle.X += particle.VelocityX * deltaTime;
            particle.Y += particle.VelocityY * deltaTime;
        }
    }

    private void CullParticles()
    {
        for (int i = particles.Count - 1; i >= 0; i--)
        {
            Particle particle = particles[i];
            if (particle.X < -101f || particle.X > 101f || particle.Y < -89f || particle.Y > 89f)
                particles.RemoveAt(i);
        }
    }

    private void UpdateLights(float deltaTime)
    {
        for (int i = lights.Count - 1; i >= 0; i--)
        {
            lights[i].Life -= deltaTime;
            if (lights[i].Life <= 0f)
                lights.RemoveAt(i);
        }
    }

    private void DrawGathering(float progress)
    {
        const uint voidColor = 0xff0a0405;
        if (progress < 1f)
        {
            float sphereRadius = 64f * (1f - EaseInCubic(progress)) + 3f;
            DrawDisc(0f, 0f, sphereRadius, voidColor, 0.35f + 0.35f * progress);
            DrawRing(0f, 0f, sphereRadius + 1f, 1f,
                progress < 0.5f ? palette[3] : palette[4], 0.5f + 0.5f * progress);
            DrawGlowRing(0f, 0f, sphereRadius, 5f, palette[4], 0.18f + 0.3f * progress);
        }

        for (int i = 0; i < 4; i++)
        {
            float u = (time - i * 0.17f) / 0.34f;
            if (u <= 0f || u >= 1f)
                continue;

            float ringRadius = (70f - i * 8f) * (1f - EaseInQuad(u)) + 2f;
            DrawRing(0f, 0f, ringRadius, u > 0.7f ? 2f : 1f,
                u > 0.6f ? palette[5] : palette[3], 0.4f + 0.6f * u);
        }

        for (int i = 0; i < grit.Length; i++)
        {
            Grit fleck = grit[i];
            float u = (time - fleck.Start) / fleck.Duration;
            if (u <= 0f || u >= 1f)
                continue;

            float distance = fleck.Distance * (1f - EaseInCubic(u));
            float angle = fleck.Angle + fleck.Spin * EaseInQuad(u) * 2f;
            float x = Mathf.Cos(angle) * distance;
            float y = Mathf.Sin(angle) * distance;
            float x2 = Mathf.Cos(angle - fleck.Spin * 0.1f) * (distance + 4f * u * u + 0.5f);
            float y2 = Mathf.Sin(angle - fleck.Spin * 0.1f) * (distance + 4f * u * u + 0.5f);
            uint darkColor = Mix(fleck.Color, voidColor, 0.4f);
            DrawLine(x2, y2, x, y, amount => amount < 0.5f ? darkColor : fleck.Color);
        }

        bool holding = time > suctionDuration;
        float coreRadius = holding
            ? 1.6f
            : 1f + 3.5f * (1f - progress) * progress * 4f;
        float jitter = holding && Mathf.FloorToInt(time * 40f) % 2 != 0 ? 0.5f : -0.5f;
        DrawDisc(jitter, 0f, coreRadius + 3.5f, voidColor, 0.85f);
        DrawCircle(jitter, 0f, coreRadius + 1.2f, palette[4]);
        DrawCircle(jitter, 0f, coreRadius, palette[6]);
        DrawGlow(0f, 0f, 10f + 26f * progress, palette[4], 0.3f + 0.5f * progress);
        if (holding)
            DrawGlow(0f, 0f, 8f, palette[6], 0.4f + 0.2f * Mathf.Sin(time * 60f));
    }

    private void DrawRelease(float burstAge)
    {
        float q = burstAge / burstDuration;
        float eased = EaseOutCubic(Clamp01(q));

        if (q < 0.08f)
            DrawCircle(0f, 0f, 6f * (1f - q / 0.08f) + 1f, palette[6]);

        if (q < 0.35f)
        {
            float length = (1f - q / 0.35f) * 34f + 3f;
            for (int i = 0; i < 4; i++)
            {
                float angle = i * Mathf.PI / 2f + Mathf.PI / 4f;
                for (float d = 0f; d <= length; d += 0.5f)
                {
                    uint color = d < length * 0.4f ? palette[6] : palette[5];
                    float alpha = d < length * 0.7f
                        ? 1f
                        : 1f - (d / length - 0.7f) / 0.3f;
                    DrawDot(Mathf.Cos(angle) * d, Mathf.Sin(angle) * d, color, alpha);
                }

                for (float d = 0f; d <= length * 0.45f; d += 0.5f)
                {
                    float sideAngle = angle + Mathf.PI / 4f;
                    DrawDot(
                        Mathf.Cos(sideAngle) * d,
                        Mathf.Sin(sideAngle) * d,
                        palette[5],
                        1f - d / (length * 0.45f));
                }
            }
        }

        if (q < 1f)
        {
            DrawRing(0f, 0f, 4f + 74f * eased, Mathf.Max(1f, 2.5f * (1f - q)),
                q < 0.2f ? palette[6] : palette[5], 1.15f - q);
            DrawRing(0f, 0f, 2f + 40f * EaseOutCubic(Clamp01(q * 1.4f)), 1f,
                palette[4], 1f - q);
        }

        if (q < 0.6f)
            DrawSparkle(0f, 0f, 5f * (1f - q / 0.6f), palette[6], palette[5], 0.6f);
    }

    private void DrawParticles()
    {
        for (int i = 0; i < particles.Count; i++)
        {
            Particle particle = particles[i];
            float k = particle.Life / particle.MaxLife;
            float speed = Mathf.Sqrt(
                particle.VelocityX * particle.VelocityX +
                particle.VelocityY * particle.VelocityY);
            if (speed <= 0.0001f)
                speed = 1f;
            float ux = particle.VelocityX / speed;
            float uy = particle.VelocityY / speed;

            switch (particle.Kind)
            {
                case ParticleKind.Streak:
                {
                    float length = Mathf.Clamp(speed / 30f, 1f, 7f);
                    for (float d = length; d >= 0f; d -= 0.5f)
                    {
                        uint color = d < 1f
                            ? palette[6]
                            : d < length * 0.5f ? particle.Color : Scale(particle.Color, 0.6f);
                        float alpha = d < length * 0.5f ? 1f : 1.2f - d / length;
                        DrawDot(particle.X - ux * d, particle.Y - uy * d, color, alpha);
                    }
                    DrawGlow(particle.X, particle.Y, 4f, particle.Color, 0.4f);
                    break;
                }
                case ParticleKind.Vapour:
                {
                    float radius = particle.Size * (0.6f + (1f - k) * 0.9f);
                    DrawDisc(particle.X, particle.Y, radius, particle.Color, Mathf.Pow(k, 1.3f) * 0.45f);
                    break;
                }
                case ParticleKind.Mote:
                {
                    float length = Mathf.Min(16f, 0.5f + speed * 0.026f) * particle.Size;
                    float alpha = k < 0.35f ? k / 0.35f : 1f;
                    DrawLine(
                        particle.X - ux * length,
                        particle.Y - uy * length,
                        particle.X - ux * length * 0.35f,
                        particle.Y - uy * length * 0.35f,
                        Scale(particle.Color, 0.55f),
                        alpha);
                    DrawLine(
                        particle.X - ux * length * 0.4f,
                        particle.Y - uy * length * 0.4f,
                        particle.X,
                        particle.Y,
                        particle.Color,
                        alpha);
                    DrawGlow(particle.X, particle.Y, 2.5f + particle.Size, particle.Color, 0.4f * k);
                    break;
                }
                default:
                {
                    float twinkle = 0.6f + 0.4f * Mathf.Sin(
                        particleTime * (8f + Mathf.Repeat(particle.Seed, 5f)) + particle.Seed);
                    if (particle.Size < 1f)
                    {
                        if (twinkle * k > 0.25f)
                            DrawPixel(particle.X, particle.Y, twinkle > 0.8f ? palette[6] : particle.Color);
                        DrawGlow(particle.X, particle.Y, 3f, particle.Color, 0.4f * k * twinkle);
                        break;
                    }

                    DrawSparkle(
                        particle.X,
                        particle.Y,
                        particle.Size * twinkle * Mathf.Min(1f, k * 3f),
                        particle.Color,
                        Scale(particle.Color, 0.75f),
                        0.5f * k * twinkle);
                    break;
                }
            }
        }
    }

    private void DrawLights()
    {
        for (int i = 0; i < lights.Count; i++)
        {
            Light light = lights[i];
            float k = light.Life / light.MaxLife;
            float radius = light.Radius * (0.55f + 0.45f * k);
            DrawGlow(0f, 0f, radius, light.Color, light.Strength * k * k);
        }
    }

    private void DrawSparkle(float x, float y, float arm, uint color, uint tip, float strength)
    {
        int n = Mathf.RoundToInt(arm);
        if (n < 1)
            return;

        int centerX = Mathf.FloorToInt(x);
        int centerY = Mathf.FloorToInt(y);
        for (int d = 1; d <= n; d++)
        {
            uint rayColor = d > n * 0.6f ? tip : color;
            for (int i = 0; i < Cross.Length; i++)
                DrawPixel(centerX + Cross[i].x * d, centerY + Cross[i].y * d, rayColor);
        }

        if (n >= 3)
        {
            for (int i = 0; i < Diagonal.Length; i++)
                DrawPixel(centerX + Diagonal[i].x, centerY + Diagonal[i].y, color);
        }
        if (n >= 6)
        {
            for (int i = 0; i < Diagonal.Length; i++)
                DrawPixel(centerX + Diagonal[i].x * 2, centerY + Diagonal[i].y * 2, tip);
        }

        DrawPixel(centerX, centerY, palette[6]);
        DrawGlow(x, y, 4f + n * 2f, color, strength);
    }

    private void DrawDisc(float centerX, float centerY, float radius, uint color, float alpha)
    {
        if (radius < 0.5f)
        {
            BlendPixel(Mathf.FloorToInt(centerX), Mathf.FloorToInt(centerY), color, alpha);
            return;
        }

        int x0 = Mathf.Max(-OriginX, Mathf.FloorToInt(centerX - radius));
        int x1 = Mathf.Min(Width - OriginX - 1, Mathf.CeilToInt(centerX + radius));
        int y0 = Mathf.Max(-OriginY, Mathf.FloorToInt(centerY - radius));
        int y1 = Mathf.Min(Height - OriginY - 1, Mathf.CeilToInt(centerY + radius));
        float radiusSquared = radius * radius;
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + 0.5f - centerX;
                float dy = y + 0.5f - centerY;
                if (dx * dx + dy * dy <= radiusSquared)
                    BlendPixel(x, y, color, alpha);
            }
        }
    }

    private void DrawCircle(float centerX, float centerY, float radius, uint color)
    {
        if (radius < 0.6f)
        {
            DrawPixel(centerX, centerY, color);
            return;
        }

        int x0 = Mathf.Max(-OriginX, Mathf.FloorToInt(centerX - radius));
        int x1 = Mathf.Min(Width - OriginX - 1, Mathf.CeilToInt(centerX + radius));
        int y0 = Mathf.Max(-OriginY, Mathf.FloorToInt(centerY - radius));
        int y1 = Mathf.Min(Height - OriginY - 1, Mathf.CeilToInt(centerY + radius));
        float radiusSquared = radius * radius;
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + 0.5f - centerX;
                float dy = y + 0.5f - centerY;
                if (dx * dx + dy * dy <= radiusSquared)
                    PutPixel(x, y, color, 1f);
            }
        }
    }

    private void DrawRing(float centerX, float centerY, float radius, float width, uint color, float alpha)
    {
        float innerRadius = Mathf.Max(0f, radius - width);
        float outerSquared = radius * radius;
        float innerSquared = innerRadius * innerRadius;
        int x0 = Mathf.Max(-OriginX, Mathf.FloorToInt(centerX - radius));
        int x1 = Mathf.Min(Width - OriginX - 1, Mathf.CeilToInt(centerX + radius));
        int y0 = Mathf.Max(-OriginY, Mathf.FloorToInt(centerY - radius));
        int y1 = Mathf.Min(Height - OriginY - 1, Mathf.CeilToInt(centerY + radius));
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + 0.5f - centerX;
                float dy = y + 0.5f - centerY;
                float distanceSquared = dx * dx + dy * dy;
                if (distanceSquared <= outerSquared && distanceSquared >= innerSquared)
                    PutPixel(x, y, color, alpha);
            }
        }
    }

    private void DrawGlow(float centerX, float centerY, float radius, uint color, float strength)
    {
        if (radius < 1f || strength <= 0.004f)
            return;

        int x0 = Mathf.FloorToInt(centerX - radius);
        int x1 = Mathf.CeilToInt(centerX + radius);
        int y0 = Mathf.FloorToInt(centerY - radius);
        int y1 = Mathf.CeilToInt(centerY + radius);
        for (int y = y0; y <= y1; y++)
        {
            float dy = (y + 0.5f - centerY) / radius;
            for (int x = x0; x <= x1; x++)
            {
                float dx = (x + 0.5f - centerX) / radius;
                float distanceSquared = dx * dx + dy * dy;
                if (distanceSquared >= 1f)
                    continue;

                float falloff = 1f - Mathf.Sqrt(distanceSquared);
                AddLight(x, y, color, falloff * falloff * strength);
            }
        }
    }

    private void DrawGlowRing(float centerX, float centerY, float ringRadius, float width, uint color, float strength)
    {
        if (width < 1f || strength <= 0.004f)
            return;

        float extent = ringRadius + width;
        int x0 = Mathf.FloorToInt(centerX - extent);
        int x1 = Mathf.CeilToInt(centerX + extent);
        int y0 = Mathf.FloorToInt(centerY - extent);
        int y1 = Mathf.CeilToInt(centerY + extent);
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                float dx = x + 0.5f - centerX;
                float dy = y + 0.5f - centerY;
                float distance = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - ringRadius) / width;
                if (distance >= 1f)
                    continue;

                float falloff = 1f - distance;
                AddLight(x, y, color, falloff * falloff * strength);
            }
        }
    }

    private void DrawLine(
        float x0,
        float y0,
        float x1,
        float y1,
        Func<float, uint> colorAt,
        float alpha = 1f)
    {
        int x = Mathf.FloorToInt(x0);
        int y = Mathf.FloorToInt(y0);
        int endX = Mathf.FloorToInt(x1);
        int endY = Mathf.FloorToInt(y1);
        int dx = Mathf.Abs(endX - x);
        int dy = -Mathf.Abs(endY - y);
        int stepX = x < endX ? 1 : -1;
        int stepY = y < endY ? 1 : -1;
        int n = Mathf.Max(dx, -dy);
        if (n == 0)
            n = 1;
        int error = dx + dy;
        int i = 0;

        while (true)
        {
            float u = i++ / (float)n;
            PutPixel(x, y, colorAt(u), alpha);
            if (x == endX && y == endY)
                break;

            int doubledError = error * 2;
            if (doubledError >= dy)
            {
                error += dy;
                x += stepX;
            }
            if (doubledError <= dx)
            {
                error += dx;
                y += stepY;
            }
        }
    }

    private void DrawLine(float x0, float y0, float x1, float y1, uint color, float alpha = 1f)
    {
        DrawLine(x0, y0, x1, y1, _ => color, alpha);
    }

    private void DrawDot(float x, float y, uint color, float alpha = 1f)
    {
        PutPixel(Mathf.FloorToInt(x), Mathf.FloorToInt(y), color, alpha);
    }

    private void DrawPixel(float x, float y, uint color)
    {
        PutPixel(Mathf.FloorToInt(x), Mathf.FloorToInt(y), color, 1f);
    }

    private void PutPixel(int screenX, int screenY, uint color, float alpha)
    {
        if (color == 0u)
            return;

        alpha = Mathf.Clamp01(alpha);
        if (alpha < 1f && alpha <= Bayer[((screenY & 3) << 2) | (screenX & 3)])
            return;

        int index = GetBufferIndex(screenX, screenY);
        if (index >= 0)
            colorBuffer[index] = color;
    }

    private void BlendPixel(int screenX, int screenY, uint color, float alpha)
    {
        alpha = Mathf.Clamp01(alpha);
        if (color == 0u || alpha <= 0.004f)
            return;

        int index = GetBufferIndex(screenX, screenY);
        if (index < 0)
            return;

        uint previous = colorBuffer[index];
        float previousAlpha = ((previous >> 24) & 255u) / 255f;
        float outputAlpha = alpha + previousAlpha * (1f - alpha);
        float blend = alpha / outputAlpha;
        uint r = Channel((color & 255u) * blend + (previous & 255u) * (1f - blend));
        uint g = Channel(((color >> 8) & 255u) * blend + ((previous >> 8) & 255u) * (1f - blend));
        uint b = Channel(((color >> 16) & 255u) * blend + ((previous >> 16) & 255u) * (1f - blend));
        uint a = Channel(outputAlpha * 255f);
        colorBuffer[index] = (a << 24) | (b << 16) | (g << 8) | r;
    }

    private void AddLight(int screenX, int screenY, uint color, float strength)
    {
        if (strength <= 0.004f)
            return;

        int index = GetBufferIndex(screenX, screenY);
        if (index < 0)
            return;

        uint previous = lightBuffer[index];
        uint r = (uint)Mathf.Min(255, (int)(previous & 255u) + (int)((color & 255u) * strength));
        uint g = (uint)Mathf.Min(255, (int)((previous >> 8) & 255u) + (int)(((color >> 8) & 255u) * strength));
        uint b = (uint)Mathf.Min(255, (int)((previous >> 16) & 255u) + (int)(((color >> 16) & 255u) * strength));
        lightBuffer[index] = (255u << 24) | (b << 16) | (g << 8) | r;
    }

    private int GetBufferIndex(int screenX, int screenY)
    {
        int x = screenX + OriginX;
        int yFromTop = screenY + OriginY;
        if (x < 0 || yFromTop < 0 || x >= Width || yFromTop >= Height)
            return -1;

        return (Height - 1 - yFromTop) * Width + x;
    }

    private void CompositeToTexture()
    {
        for (int i = 0; i < outputPixels.Length; i++)
        {
            uint color = colorBuffer[i];
            uint light = lightBuffer[i];
            float r = color & 255u;
            float g = (color >> 8) & 255u;
            float b = (color >> 16) & 255u;
            float alpha = ((color >> 24) & 255u) / 255f;
            float lightR = light & 255u;
            float lightG = (light >> 8) & 255u;
            float lightB = (light >> 16) & 255u;

            if (lightR > 0f || lightG > 0f || lightB > 0f)
            {
                if (alpha < 1f)
                {
                    float premultipliedR = r * alpha + lightR;
                    float premultipliedG = g * alpha + lightG;
                    float premultipliedB = b * alpha + lightB;
                    alpha = Mathf.Min(1f, Mathf.Max(alpha, Mathf.Max(lightR, Mathf.Max(lightG, lightB)) / 255f));
                    if (alpha > 0f)
                    {
                        r = Mathf.Min(255f, premultipliedR / alpha);
                        g = Mathf.Min(255f, premultipliedG / alpha);
                        b = Mathf.Min(255f, premultipliedB / alpha);
                    }
                }
                else
                {
                    r = Mathf.Min(255f, r + lightR);
                    g = Mathf.Min(255f, g + lightG);
                    b = Mathf.Min(255f, b + lightB);
                }
            }

            outputPixels[i] = new Color32(
                (byte)Mathf.Clamp(Mathf.RoundToInt(r), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(g), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(b), 0, 255),
                (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255));
        }

        texture.SetPixels32(outputPixels);
        texture.Apply(false, false);
    }

    private uint Pick(params uint[] values)
    {
        int index = Mathf.Min(values.Length - 1, (int)(random.Next() * values.Length));
        return values[index];
    }

    private static uint Hex(int rgb)
    {
        uint r = (uint)((rgb >> 16) & 255);
        uint g = (uint)((rgb >> 8) & 255);
        uint b = (uint)(rgb & 255);
        return (255u << 24) | (b << 16) | (g << 8) | r;
    }

    private static uint Mix(uint first, uint second, float amount)
    {
        uint r = Channel(Mathf.Lerp((float)(first & 255u), (float)(second & 255u), amount));
        uint g = Channel(Mathf.Lerp((float)((first >> 8) & 255u), (float)((second >> 8) & 255u), amount));
        uint b = Channel(Mathf.Lerp((float)((first >> 16) & 255u), (float)((second >> 16) & 255u), amount));
        return (255u << 24) | (b << 16) | (g << 8) | r;
    }

    private static uint Scale(uint color, float amount)
    {
        uint r = Channel((color & 255u) * amount);
        uint g = Channel(((color >> 8) & 255u) * amount);
        uint b = Channel(((color >> 16) & 255u) * amount);
        return (255u << 24) | (b << 16) | (g << 8) | r;
    }

    private static uint Channel(float value)
    {
        return (uint)Mathf.Clamp((int)value, 0, 255);
    }

    private static float Clamp01(float value)
    {
        return Mathf.Clamp01(value);
    }

    private static float EaseInQuad(float value)
    {
        return value * value;
    }

    private static float EaseInCubic(float value)
    {
        return value * value * value;
    }

    private static float EaseOutCubic(float value)
    {
        float inverse = 1f - value;
        return 1f - inverse * inverse * inverse;
    }

    private sealed class PixelFxRandom
    {
        private uint state;

        public PixelFxRandom(uint seed)
        {
            state = seed == 0u ? 1u : seed;
        }

        public double Next()
        {
            unchecked
            {
                uint value = state += 0x6d2b79f5u;
                value = (value ^ (value >> 15)) * (value | 1u);
                value ^= value + ((value ^ (value >> 7)) * (value | 61u));
                value ^= value >> 14;
                return value / 4294967296.0;
            }
        }

        public float Range(float minimum, float maximum)
        {
            return (float)(minimum + (maximum - minimum) * Next());
        }

        public bool Chance(float probability)
        {
            return Next() < probability;
        }

        public int Sign()
        {
            return Next() < 0.5f ? -1 : 1;
        }
    }
}
