using UnityEngine;
using UnityEngine.UI;

// Camera-independent first-person presentation. No colliders or damage logic.
public sealed class KnifeView : MaskableGraphic
{
    public const float Duration = .48f;
    float started = -100;
    bool visible;
    public void SetVisible(bool value)
    {
        if (visible == value) return;
        visible = value;
        started = -100;
        SetVerticesDirty();
    }
    public void Swing() { if (visible) { started = Time.unscaledTime; SetVerticesDirty(); } }
    void Update() { if (visible) SetVerticesDirty(); }

    public static void Sample(float age, out Vector2 position, out float angle)
    {
        var idle = new Vector2(260, -245);
        var windup = new Vector2(335, -165);
        var strike = new Vector2(-160, -260);
        if (age < 0 || age >= Duration) { position = idle; angle = -22; return; }
        if (age < .09f)
        {
            float t = Mathf.SmoothStep(0, 1, age / .09f);
            position = Vector2.Lerp(idle, windup, t); angle = Mathf.Lerp(-22, -62, t);
        }
        else if (age < .22f)
        {
            float t = Mathf.SmoothStep(0, 1, (age - .09f) / .13f);
            position = Vector2.Lerp(windup, strike, t); angle = Mathf.Lerp(-62, 62, t);
        }
        else
        {
            float t = Mathf.SmoothStep(0, 1, (age - .22f) / (Duration - .22f));
            position = Vector2.Lerp(strike, idle, t); angle = Mathf.Lerp(62, -22, t);
        }
    }

    static Vector2 Rotate(Vector2 p, float angle)
    {
        float a = angle * Mathf.Deg2Rad;
        return new Vector2(p.x * Mathf.Cos(a) - p.y * Mathf.Sin(a), p.x * Mathf.Sin(a) + p.y * Mathf.Cos(a));
    }
    static Vector2 Tip(float age)
    {
        Sample(age, out var p, out var a);
        return p + Rotate(new Vector2(0, 240), a);
    }
    void Triangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color color)
    {
        int n = vh.currentVertCount;
        vh.AddVert(a, color, Vector2.zero); vh.AddVert(b, color, Vector2.zero); vh.AddVert(c, color, Vector2.zero);
        vh.AddTriangle(n, n + 1, n + 2);
    }
    void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
    {
        Triangle(vh, a, b, c, color); Triangle(vh, a, c, d, color);
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (!visible) return;
        float age = Time.unscaledTime - started;
        // The trail follows the blade tip during the cutting phase, then fades.
        if (age > .09f && age < .36f)
        {
            float end = Mathf.Min(age, .22f);
            float start = Mathf.Max(.09f, end - .105f);
            float fade = 1 - Mathf.InverseLerp(.22f, .36f, age);
            for (int i = 0; i < 24; i++)
            {
                float u = i / 24f, v = (i + 1) / 24f;
                float t = Mathf.Lerp(start, end, u), t2 = Mathf.Lerp(start, end, v);
                Vector2 a = Tip(t), b = Tip(t2);
                Vector2 normal = new Vector2(-(b - a).y, (b - a).x).normalized;
                float width = 3 + 17 * Mathf.Sin(v * Mathf.PI);
                Quad(vh, a, b, b + normal * width, a + normal * width,
                    new Color(.55f, .84f, 1, .23f * v * fade));
                Quad(vh, a, b, b + normal * 2, a + normal * 2,
                    new Color(.9f, .97f, 1, .65f * v * fade));
            }
        }
        Sample(age, out var position, out var angle);
        if (age >= Duration) position.y += Mathf.Sin(Time.unscaledTime * 2) * 2;
        Vector2 P(float x, float y) => position + Rotate(new Vector2(x, y), angle);
        // Bevelled steel blade, dark grip, guard and a restrained edge highlight.
        Quad(vh, P(-13, -72), P(13, -72), P(16, 24), P(-16, 24), new Color(.075f, .085f, .1f));
        for (int i = 0; i < 6; i++)
        {
            float y = -61 + i * 13;
            Quad(vh, P(-13, y), P(13, y), P(13, y + 3), P(-13, y + 3), new Color(.22f, .24f, .27f));
        }
        Quad(vh, P(-31, 20), P(31, 20), P(31, 31), P(-31, 31), new Color(.28f, .32f, .38f));
        Quad(vh, P(-16, 31), P(17, 31), P(17, 180), P(-16, 205), new Color(.43f, .53f, .62f));
        Triangle(vh, P(-16, 205), P(17, 180), P(0, 240), new Color(.73f, .83f, .9f));
        Quad(vh, P(-16, 31), P(-3, 31), P(0, 227), P(-16, 205), new Color(.85f, .91f, .96f));
        Triangle(vh, P(-16, 205), P(0, 227), P(0, 240), Color.white);
        Quad(vh, P(8, 48), P(11, 48), P(11, 171), P(8, 174), new Color(.27f, .34f, .41f));
    }
}
