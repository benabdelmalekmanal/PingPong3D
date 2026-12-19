using UnityEngine;
using UnityEngine.UI;

// Render directly in the results canvas. No scene camera, lights or physics layers are needed.
[RequireComponent(typeof(CanvasRenderer))]
public sealed class VictoryCelebration : MaskableGraphic
{
    static readonly Color Gold = new Color32(255, 191, 47, 255);
    static readonly Color LightGold = new Color32(255, 245, 174, 255);
    static readonly Color Bronze = new Color32(147, 63, 5, 255);
    static readonly Color[] Paper =
    {
        new Color32(71, 221, 255, 255), Gold, new Color32(255, 108, 77, 255),
        new Color32(122, 245, 167, 255), new Color32(183, 136, 255, 255), Color.white
    };

    // Radius and height of successive rings, from the plinth up to the rolled lip.
    static readonly Vector2[] Profile =
    {
        new(0,-92), new(47,-92), new(50,-88), new(50,-84), new(46,-81),
        new(43,-66), new(39,-63), new(34,-62), new(34,-58), new(23,-55),
        new(14,-48), new(10,-37), new(11,-31), new(17,-28), new(17,-23),
        new(12,-20), new(25,-15), new(38,-6), new(49,7), new(57,24),
        new(62,44), new(64,67), new(68,69), new(68,74), new(65,77)
    };

    MatchScore match;
    ParticleSystem burst;
    readonly ParticleSystem.Particle[] particles = new ParticleSystem.Particle[250];
    bool celebrated, running;
    float elapsed;
    Vector2 center;
    float scale;
    Quaternion rotation, inverseYaw;

    public void Bind(MatchScore score)
    {
        raycastTarget = false;
        match = score;
        match.Changed += Refresh;
        burst = gameObject.AddComponent<ParticleSystem>();
        burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        GetComponent<ParticleSystemRenderer>().enabled = false;
        var main = burst.main;
        main.playOnAwake = false;
        main.loop = false;
        main.useUnscaledTime = true;
        main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
        main.maxParticles = particles.Length;
        var emission = burst.emission;
        emission.enabled = false;
        var shape = burst.shape;
        shape.enabled = false;
        Refresh();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (match) Refresh();
    }

    protected override void OnDisable()
    {
        Clear();
        base.OnDisable();
    }

    protected override void OnDestroy()
    {
        if (match) match.Changed -= Refresh;
        base.OnDestroy();
    }

    void Clear()
    {
        running = false;
        elapsed = 0;
        if (burst) burst.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        SetVerticesDirty();
    }

    void Refresh()
    {
        if (!match.Winner.HasValue)
        {
            if (celebrated) Clear();
            celebrated = false;
            return;
        }
        if (celebrated || !isActiveAndEnabled) return;
        celebrated = running = true;
        burst.Play();
        var random = new System.Random(715);
        float Range(float low, float high) => Mathf.Lerp(low, high, (float)random.NextDouble());
        for (int i = 0; i < particles.Length; i++)
        {
            bool paper = i < 180;
            int side = i % 2 == 0 ? -1 : 1;
            var p = new ParticleSystem.EmitParams
            {
                position = paper ? new Vector3(side * Range(255, 320), Range(-145, 40), 0)
                    : new Vector3(Range(-68, 68), Range(-40, 20), 1),
                velocity = paper ? new Vector3(side * Range(12, 300), Range(360, 840), 0)
                    : new Vector3(side * Range(15, 105), Range(20, 105), 0),
                startColor = paper ? Paper[random.Next(Paper.Length)] : LightGold,
                startSize = paper ? Range(8, 16) : Range(1.5f, 4),
                startLifetime = paper ? Range(1.6f, 3.4f) : Range(1, 3),
                rotation = Range(0, 360)
            };
            burst.Emit(p, 1);
        }
        SetVerticesDirty();
    }

    void Update()
    {
        if (!running) return;
        elapsed += Time.unscaledDeltaTime;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (!running) return;

        // Reserve the central results card and the top 90 units for the scoreboard.
        float top = canvas.rootCanvas.GetComponent<RectTransform>().rect.height * .5f - 90;
        float space = Mathf.Max(0, top - 145);
        center = new Vector2(0, 145 + space * .5f);
        float t = Mathf.Clamp01(elapsed / .85f);
        float settle = 1 - Mathf.Pow(1 - t, 3);
        scale = Mathf.Min(1.22f, space / 240) * (settle + .09f * Mathf.Sin(t * Mathf.PI));
        center.y += scale * 6 * Mathf.Sin(elapsed * 2.5f);
        float yaw = (1 - settle) * 340 + 24 * Mathf.Sin(elapsed * 1.55f);
        rotation = Quaternion.AngleAxis(-9, Vector3.right) * Quaternion.AngleAxis(yaw, Vector3.up);
        inverseYaw = Quaternion.AngleAxis(-yaw, Vector3.up);

        DrawParticles(vh, top);
        if (scale < .01f) return;
        Halo(vh, center, 148 * scale, .24f);
        Handles(vh);
        Cup(vh);
        for (int i = 0; i < 14; i++)
        {
            float angle = i * 2.4f + elapsed * .16f;
            float pulse = Mathf.Pow(.5f + .5f * Mathf.Sin(elapsed * 3 + i * 7.1f), 3);
            Vector2 pos = center + scale * new Vector2(Mathf.Cos(angle) * (119 + i % 4 * 11),
                Mathf.Sin(angle) * 99);
            Halo(vh, pos, scale * 19 * pulse, .45f);
            Star(vh, pos, scale * (2 + 9 * pulse), 4, LightGold);
        }
    }

    void DrawParticles(VertexHelper vh, float top)
    {
        // The particle renderer cannot draw over Screen Space Overlay. Project the live
        // Unity particles into the same canvas mesh as the cup instead.
        int count = burst.GetParticles(particles);
        for (int i = 0; i < count; i++)
        {
            var p = particles[i];
            float age = p.startLifetime - p.remainingLifetime;
            bool paper = p.position.z < .5f;
            Vector2 pos = p.position;
            if (paper)
            {
                pos.y -= 285 * age * age;
                pos.x += 11 * Mathf.Sin(age * 6 + p.rotation);
            }
            else pos = center + pos * scale;
            if (pos.y > top - 10 || (Mathf.Abs(pos.x) < 243 && Mathf.Abs(pos.y) < 157)) continue;
            Color color = p.startColor;
            color.a *= Mathf.Clamp01(p.remainingLifetime * 2);
            float a = p.rotation * Mathf.Deg2Rad + age * 5;
            Vector2 u = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (.5f * p.startSize);
            Vector2 v = Vector2.Perpendicular(u) * (paper ? .48f * Mathf.Cos(a * 2) : 1);
            Quad(vh, pos-u-v, pos+u-v, pos+u+v, pos-u+v, color, color);
        }
    }

    Vector3 Project(Vector3 point)
    {
        var p = rotation * point;
        return new Vector3(center.x + p.x * scale, center.y + p.y * scale, p.z * scale);
    }

    static Color Metal(float x, float y)
    {
        float band = .54f + .26f * Mathf.Cos(x * 7 + y) - .2f * x;
        float shine = Mathf.Pow(Mathf.Max(0, Mathf.Cos(x * 9 + 3.4f + y)), 12);
        return Color.Lerp(Color.Lerp(Bronze, Gold, band + y * .28f), LightGold, shine);
    }

    void Cup(VertexHelper vh)
    {
        // Revolve the profile. The visible half faces the viewer along negative Z.
        const int slices = 48;
        for (int j = 1; j < Profile.Length; j++)
        {
            var low = Profile[j - 1];
            var high = Profile[j];
            float slope = (low.x - high.x) / (high - low).magnitude;
            int start = vh.currentVertCount;
            for (int i = 0; i <= slices; i++)
            {
                float angle = Mathf.PI * i / slices;
                var dir = inverseYaw * new Vector3(-Mathf.Cos(angle), 0, -Mathf.Sin(angle));
                Color c = Metal(-Mathf.Cos(angle), slope);
                if (j == 5) c = Color.Lerp(new Color32(12, 23, 41, 255), c, .12f);
                vh.AddVert(Project(dir * low.x + Vector3.up * low.y), c, Vector2.zero);
                vh.AddVert(Project(dir * high.x + Vector3.up * high.y), c, Vector2.zero);
                if (i == 0) continue;
                int k = start + i * 2;
                vh.AddTriangle(k-2, k-1, k);
                vh.AddTriangle(k, k-1, k+1);
            }
        }
        // Recessed mouth and polished rim.
        for (int i = 0; i < slices; i++)
        {
            Vector3 Rim(int index, float radius)
            {
                float a = 2 * Mathf.PI * index / slices;
                return Project(new Vector3(radius * Mathf.Cos(a), 77, radius * Mathf.Sin(a)));
            }
            Quad(vh, Rim(i, 65), Rim(i+1, 65), Rim(i+1, 59), Rim(i, 59), LightGold, Gold);
            Quad(vh, Rim(i, 59), Rim(i+1, 59), Rim(i+1, 0), Rim(i, 0), Bronze, Gold);
        }
        if ((rotation * Vector3.back).z < -.72f)
        {
            Vector2 badge = Project(new Vector3(0, 32, -60));
            Star(vh, badge, 23 * scale, 5, Bronze);
            Star(vh, badge + Vector2.up * scale, 20 * scale, 5, LightGold);
        }
    }

    void Handles(VertexHelper vh)
    {
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector3 Point(float t, float r)
            {
                float a = Mathf.PI * t;
                return Project(new Vector3(sign * (55 - 14*t + (44+r)*Mathf.Sin(a)),
                    32 + (31+r)*Mathf.Cos(a), 0));
            }
            for (int i = 0; i < 32; i++)
            {
                float a = i / 32f, b = (i + 1) / 32f;
                Quad(vh, Point(a,-6), Point(b,-6), Point(b,6), Point(a,6), Bronze, Gold);
                Quad(vh, Point(a,0), Point(b,0), Point(b,4), Point(a,4), Gold, LightGold);
            }
        }
    }

    static void Quad(VertexHelper vh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color inner, Color outer)
    {
        int i = vh.currentVertCount;
        vh.AddVert(a, inner, Vector2.zero);
        vh.AddVert(b, inner, Vector2.zero);
        vh.AddVert(c, outer, Vector2.zero);
        vh.AddVert(d, outer, Vector2.zero);
        vh.AddTriangle(i, i+1, i+2);
        vh.AddTriangle(i, i+2, i+3);
    }

    static void Halo(VertexHelper vh, Vector2 pos, float radius, float alpha)
    {
        var color = Gold;
        color.a = alpha;
        Fan(vh, pos, radius, 40, 1, color, new Color(1, .64f, .12f, 0));
    }

    static void Star(VertexHelper vh, Vector2 pos, float radius, int points, Color color)
        => Fan(vh, pos, radius, points * 2, points == 4 ? .23f : .47f, color, color);

    static void Fan(VertexHelper vh, Vector2 pos, float radius, int sides, float ratio, Color core, Color edge)
    {
        int start = vh.currentVertCount;
        vh.AddVert(pos, core, Vector2.zero);
        for (int i = 0; i <= sides; i++)
        {
            float angle = i * 2 * Mathf.PI / sides;
            Vector2 dir = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
            vh.AddVert(pos + dir * radius * (i % 2 == 0 ? 1 : ratio), edge, Vector2.zero);
            if (i > 0) vh.AddTriangle(start, start+i, start+i+1);
        }
    }
}
