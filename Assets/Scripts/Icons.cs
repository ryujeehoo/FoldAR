using UnityEngine;

// 화면에 쓰는 귀여운 아이콘(이모티콘)을 코드로 그려서 스프라이트로 만듦
// (기본 폰트는 컬러 이모지를 못 그려서 직접 그림)
public static class Icons
{
    public enum Kind { Star, Heart, Happy, Oops, CubeBuddy, Sun, Book, Arrows, Net, Tangram, Bulb, House, Replay }

    static readonly Color ink = new Color(0.16f, 0.2f, 0.32f);
    static readonly Color yellow = new Color(1f, 0.83f, 0.35f);
    static readonly Color pink = new Color(1f, 0.62f, 0.68f);
    static readonly Color cheek = new Color(1f, 0.55f, 0.6f, 0.8f);
    static readonly Color mint = new Color(0.56f, 0.86f, 0.76f);
    static readonly Color sky = new Color(0.62f, 0.8f, 0.98f);
    static readonly Color lilac = new Color(0.76f, 0.73f, 0.98f);
    static readonly Color orange = new Color(1f, 0.66f, 0.3f);

    static readonly System.Collections.Generic.Dictionary<Kind, Sprite> cache = new System.Collections.Generic.Dictionary<Kind, Sprite>();

    public static Sprite Get(Kind kind)
    {
        if (!cache.TryGetValue(kind, out Sprite sprite))
        {
            sprite = Draw(128, p => Paint(kind, p));
            cache[kind] = sprite;
        }
        return sprite;
    }

    // p: 아이콘 안의 좌표 (-1 ~ 1, 위쪽이 +y)
    static Color Paint(Kind kind, Vector2 p)
    {
        Color c = Color.clear;
        switch (kind)
        {
            case Kind.Star:
                Outlined(ref c, InStar(p * 1.05f), InStar(p * 1.2f), yellow);
                Face(ref c, p + new Vector2(0f, 0.05f), 0.5f, true);
                break;
            case Kind.Heart:
                Outlined(ref c, InHeart(p * 1.05f), InHeart(p * 1.2f), pink);
                break;
            case Kind.Happy:
                Outlined(ref c, p.magnitude < 0.88f, p.magnitude < 0.78f, yellow);
                Face(ref c, p, 1f, true);
                break;
            case Kind.Oops:
                Outlined(ref c, p.magnitude < 0.88f, p.magnitude < 0.78f, sky);
                Face(ref c, p, 1f, false);
                // 땀방울
                Vector2 d = p - new Vector2(0.55f, 0.4f);
                if (d.magnitude < 0.12f || (d.y > 0f && Mathf.Abs(d.x) < 0.12f - d.y * 0.5f && d.y < 0.24f)) c = new Color(0.45f, 0.7f, 1f);
                break;
            case Kind.CubeBuddy:
                // 정육면체 친구: 윗면(노랑) · 옆면(민트) · 앞면(분홍)에 얼굴
                Vector2[] top = { new Vector2(-0.75f, 0.35f), new Vector2(-0.35f, 0.75f), new Vector2(0.75f, 0.75f), new Vector2(0.35f, 0.35f) };
                Vector2[] side = { new Vector2(0.35f, 0.35f), new Vector2(0.75f, 0.75f), new Vector2(0.75f, -0.45f), new Vector2(0.35f, -0.85f) };
                Vector2[] front = { new Vector2(-0.75f, -0.85f), new Vector2(0.35f, -0.85f), new Vector2(0.35f, 0.35f), new Vector2(-0.75f, 0.35f) };
                Outlined(ref c, InPolygon(p, top, 0.06f), InPolygon(p, top, 0f), yellow);
                Outlined(ref c, InPolygon(p, side, 0.06f), InPolygon(p, side, 0f), mint);
                Outlined(ref c, InPolygon(p, front, 0.06f), InPolygon(p, front, 0f), pink);
                Face(ref c, (p - new Vector2(-0.2f, -0.25f)) / 0.55f, 1f, true);
                break;
            case Kind.Sun:
                float r = p.magnitude;
                float ray = Mathf.Abs(Mathf.Sin(Mathf.Atan2(p.y, p.x) * 4f));
                if (r < 0.95f && r > 0.62f && ray < 0.3f) c = orange;
                Outlined(ref c, r < 0.55f, r < 0.46f, yellow);
                break;
            case Kind.Book:
                Vector2[] left = { new Vector2(-0.9f, -0.6f), new Vector2(-0.05f, -0.75f), new Vector2(-0.05f, 0.65f), new Vector2(-0.9f, 0.75f) };
                Vector2[] right = { new Vector2(0.05f, -0.75f), new Vector2(0.9f, -0.6f), new Vector2(0.9f, 0.75f), new Vector2(0.05f, 0.65f) };
                Outlined(ref c, InPolygon(p, left, 0.06f), InPolygon(p, left, 0f), lilac);
                Outlined(ref c, InPolygon(p, right, 0.06f), InPolygon(p, right, 0f), sky);
                break;
            case Kind.Arrows:
                // 좌우로 천천히 움직이기
                Vector2 q = new Vector2(Mathf.Abs(p.x), p.y);
                bool shaft = q.x < 0.6f && Mathf.Abs(q.y) < 0.14f;
                bool head = q.x >= 0.45f && q.x < 0.95f && Mathf.Abs(q.y) < (0.95f - q.x) * 0.9f;
                bool shaftO = q.x < 0.62f && Mathf.Abs(q.y) < 0.22f;
                bool headO = q.x >= 0.38f && q.x < 1f && Mathf.Abs(q.y) < (1f - q.x) * 0.9f + 0.06f;
                Outlined(ref c, shaftO || headO, shaft || head, mint);
                break;
            case Kind.Net:
                // 정육면체 십자 전개도 (전개도 퀴즈)
                {
                    float cell = 0.45f;
                    int cx = Mathf.FloorToInt((p.x + 0.9f) / cell), cy = Mathf.FloorToInt((p.y + 0.675f) / cell);
                    bool on = cy == 1 ? cx >= 0 && cx <= 3 : (cy == 0 || cy == 2) && cx == 1;
                    if (on)
                    {
                        Vector2 local = new Vector2((p.x + 0.9f) / cell - cx, (p.y + 0.675f) / cell - cy);
                        bool edge = local.x < 0.12f || local.x > 0.88f || local.y < 0.12f || local.y > 0.88f;
                        Color[] fills = { pink, mint, yellow, lilac, sky, orange };
                        c = edge ? ink : fills[(cx + cy * 2) % fills.Length];
                    }
                }
                break;
            case Kind.Tangram:
                // 칠교판 정사각형 (칠교 놀이)
                {
                    Vector2[][] pieces =
                    {
                        Tan(0, 0, 4, 0, 2, 2), Tan(0, 0, 2, 2, 0, 4), Tan(4, 4, 2, 4, 4, 2), Tan(4, 0, 4, 2, 3, 1),
                        Tan(3, 1, 4, 2, 3, 3, 2, 2), Tan(2, 2, 3, 3, 1, 3), Tan(0, 4, 1, 3, 3, 3, 2, 4),
                    };
                    Color[] fills = { pink, sky, lilac, mint, yellow, orange, mint };
                    for (int i = 0; i < pieces.Length; i++)
                    {
                        if (InPolygon(p, pieces[i], -0.04f)) c = fills[i];
                        else if (InPolygon(p, pieces[i], 0.04f) && c.a == 0f) c = ink;
                    }
                }
                break;
            case Kind.Bulb:
                // 전구 (힌트)
                {
                    Vector2 g = p - new Vector2(0f, 0.18f);
                    bool glass = g.magnitude < 0.58f || (Mathf.Abs(p.x) < 0.3f && p.y > -0.42f && p.y < 0.2f);
                    bool glassO = g.magnitude < 0.7f || (Mathf.Abs(p.x) < 0.42f && p.y > -0.5f && p.y < 0.2f);
                    bool cap = Mathf.Abs(p.x) < 0.3f && p.y <= -0.42f && p.y > -0.8f;
                    bool capO = Mathf.Abs(p.x) < 0.42f && p.y <= -0.4f && p.y > -0.92f;
                    Outlined(ref c, glassO || capO, glass, yellow);
                    if (cap && Mathf.Repeat((p.y + 0.8f) / 0.13f, 1f) < 0.6f) c = lilac;
                    if ((p - new Vector2(-0.2f, 0.38f)).magnitude < 0.11f) c = Color.white;
                }
                break;
            case Kind.House:
                // 집 (처음 화면으로)
                {
                    Vector2[] roof = { new Vector2(-0.85f, 0.1f), new Vector2(0f, 0.85f), new Vector2(0.85f, 0.1f) };
                    Vector2[] body = { new Vector2(-0.6f, -0.8f), new Vector2(0.6f, -0.8f), new Vector2(0.6f, 0.15f), new Vector2(-0.6f, 0.15f) };
                    Outlined(ref c, InPolygon(p, body, 0.1f), InPolygon(p, body, 0f), sky);
                    Outlined(ref c, InPolygon(p, roof, 0.1f), InPolygon(p, roof, 0f), pink);
                    if (Mathf.Abs(p.x) < 0.17f && p.y > -0.8f && p.y < -0.25f) c = ink;
                }
                break;
            case Kind.Replay:
                // 빙글 화살표 (다시 보기)
                {
                    float rr = p.magnitude;
                    float ang = Mathf.Atan2(p.y, p.x) * Mathf.Rad2Deg;
                    bool ring = rr > 0.42f && rr < 0.7f && !(ang > 45f && ang < 100f);
                    bool ringO = rr > 0.32f && rr < 0.8f && !(ang > 50f && ang < 95f);
                    Vector2[] tip = { new Vector2(0.15f, 0.42f), new Vector2(0.15f, 1.0f), new Vector2(0.62f, 0.62f) };
                    Outlined(ref c, ringO || InPolygon(p, tip, 0.1f), ring || InPolygon(p, tip, 0f), mint);
                }
                break;
        }
        return c;
    }

    // 칠교 아이콘용: 0~4 칸 좌표를 -0.8~0.8로
    static Vector2[] Tan(params float[] xy)
    {
        Vector2[] pts = new Vector2[xy.Length / 2];
        for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(xy[i * 2] / 4f * 1.6f - 0.8f, xy[i * 2 + 1] / 4f * 1.6f - 0.8f);
        return pts;
    }

    // 바깥 모양은 잉크색 테두리, 안쪽 모양은 fill 색
    static void Outlined(ref Color c, bool outer, bool inner, Color fill)
    {
        if (inner) c = fill;
        else if (outer) c = ink;
    }

    // 눈 두 개 + 웃는 입(happy) 또는 동그란 입 + 볼터치
    static void Face(ref Color c, Vector2 p, float s, bool happy)
    {
        p /= s;
        if ((p - new Vector2(-0.3f, 0.12f)).magnitude < 0.1f || (p - new Vector2(0.3f, 0.12f)).magnitude < 0.1f) c = ink;
        if ((p - new Vector2(-0.52f, -0.12f)).magnitude < 0.12f || (p - new Vector2(0.52f, -0.12f)).magnitude < 0.12f) c = cheek;
        if (happy)
        {
            Vector2 m = p - new Vector2(0f, -0.08f);
            if (m.y < 0f && Mathf.Abs(m.magnitude - 0.3f) < 0.06f) c = ink;
        }
        else if (Mathf.Abs((p - new Vector2(0f, -0.3f)).magnitude - 0.1f) < 0.05f) c = ink;
    }

    static bool InStar(Vector2 p)
    {
        // 뾰족한 꼭짓점 5개 (둥글게 보정)
        float a = Mathf.Atan2(p.y, p.x) - Mathf.PI / 2f;
        float k = Mathf.Repeat(a, 2f * Mathf.PI / 5f) / (2f * Mathf.PI / 5f);
        float edge = Mathf.Lerp(0.95f, 0.5f, 1f - Mathf.Abs(k - 0.5f) * 2f);
        return p.magnitude < edge;
    }

    static bool InHeart(Vector2 p)
    {
        float x = p.x * 1.15f, y = p.y * 1.15f + 0.15f;
        float v = x * x + y * y - 1f;
        return v * v * v - x * x * y * y * y <= 0f;
    }

    // 볼록 다각형 안인지 (margin만큼 바깥까지 포함)
    static bool InPolygon(Vector2 p, Vector2[] poly, float margin)
    {
        int n = poly.Length;
        float sign = 0f;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = poly[i], b = poly[(i + 1) % n];
            Vector2 e = (b - a).normalized;
            float cross = e.x * (p.y - a.y) - e.y * (p.x - a.x);
            if (sign == 0f) sign = Mathf.Sign(SignedArea(poly));
            if (cross * sign < -margin) return false;
        }
        return true;
    }

    static float SignedArea(Vector2[] poly)
    {
        float s = 0f;
        for (int i = 0; i < poly.Length; i++)
        {
            Vector2 a = poly[i], b = poly[(i + 1) % poly.Length];
            s += a.x * b.y - b.x * a.y;
        }
        return s;
    }

    // 3x3 슈퍼샘플링으로 가장자리를 부드럽게
    static Sprite Draw(int size, System.Func<Vector2, Color> paint)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        Color[] pixels = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Color sum = Color.clear;
                for (int sy = 0; sy < 3; sy++)
                {
                    for (int sx = 0; sx < 3; sx++)
                    {
                        Vector2 p = new Vector2((x + (sx + 0.5f) / 3f) / size * 2f - 1f, (y + (sy + 0.5f) / 3f) / size * 2f - 1f);
                        Color c = paint(p);
                        sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                    }
                }
                sum /= 9f;
                pixels[y * size + x] = sum.a > 0f ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a) : Color.clear;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }
}
