using System.Collections.Generic;
using UnityEngine;

// 큐브 맞추기 단계 그림: 초급 해법 그림처럼 이번 단계 목표 조각만 색, 나머지는 회색인 작은 큐브를 그림
// 위·앞·오른쪽 세 면이 보이는 등각 투영. 흰 면 단계(whiteUp)는 큐브를 뒤집은 모습으로 그림
public static class CubeStageArt
{
    const int Size = 256;
    static readonly Color body = new Color(0.2f, 0.22f, 0.3f);
    static readonly Color grey = new Color(0.62f, 0.64f, 0.68f);
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    // 화면 좌표: a = x, b = -z (카메라 쪽), u = (a - b) * cos30, v = y - (a + b) / 2
    static Vector2 Project(Vector3 p)
    {
        float a = p.x, b = -p.z;
        return new Vector2((a - b) * 0.866f, p.y - (a + b) * 0.5f);
    }

    public static Sprite Make(string key, System.Func<Vector3Int, Vector3Int, bool> show, bool whiteUp)
    {
        if (cache.TryGetValue(key, out Sprite cached)) return cached;
        Color[] px = new Color[Size * Size];
        for (int i = 0; i < px.Length; i++) px[i] = Color.clear;

        Vector3Int[] normals = { Vector3Int.up, Vector3Int.back, Vector3Int.right };   // 보이는 면: 위, 앞(카메라 쪽), 오른쪽
        foreach (Vector3Int n in normals)
        {
            // 면 바탕 (진한 몸통색)
            FillFace(px, n, 1.5f, body);
            for (int i = -1; i <= 1; i++)
            {
                for (int j = -1; j <= 1; j++)
                {
                    Vector3Int cell = CellOn(n, i, j);
                    Vector3Int homeCell = whiteUp ? new Vector3Int(-cell.x, -cell.y, cell.z) : cell;
                    Vector3Int homeNormal = whiteUp ? new Vector3Int(-n.x, -n.y, n.z) : n;
                    bool center = Mathf.Abs(homeCell.x) + Mathf.Abs(homeCell.y) + Mathf.Abs(homeCell.z) == 1;
                    Color c = center || show(homeCell, homeNormal) ? CubePuzzle.FaceColor(homeNormal) : grey;
                    FillSticker(px, n, cell, c);
                }
            }
        }

        Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
        tex.SetPixels(px);
        tex.Apply();
        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f));
        cache[key] = sprite;
        return sprite;
    }

    // 면 n 위의 (i, j)번째 칸
    static Vector3Int CellOn(Vector3Int n, int i, int j)
    {
        if (n == Vector3Int.up) return new Vector3Int(i, 1, j);
        if (n == Vector3Int.back) return new Vector3Int(i, j, -1);
        return new Vector3Int(1, j, i);
    }

    static void Axes(Vector3Int n, out Vector3 u, out Vector3 v)
    {
        if (n == Vector3Int.up) { u = Vector3.right; v = Vector3.forward; }
        else if (n == Vector3Int.back) { u = Vector3.right; v = Vector3.up; }
        else { u = Vector3.forward; v = Vector3.up; }
    }

    static void FillFace(Color[] px, Vector3Int n, float half, Color c)
    {
        Axes(n, out Vector3 u, out Vector3 v);
        Vector3 o = (Vector3)n * 1.5f;
        FillQuad(px, o - u * half - v * half, o + u * half - v * half, o + u * half + v * half, o - u * half + v * half, c);
    }

    static void FillSticker(Color[] px, Vector3Int n, Vector3Int cell, Color c)
    {
        Axes(n, out Vector3 u, out Vector3 v);
        Vector3 o = (Vector3)cell + (Vector3)n * 0.5f;
        const float h = 0.42f;
        FillQuad(px, o - u * h - v * h, o + u * h - v * h, o + u * h + v * h, o - u * h + v * h, c);
    }

    static void FillQuad(Color[] px, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color col)
    {
        const float scale = Size / 6.6f;
        Vector2[] q = { Project(a), Project(b), Project(c), Project(d) };
        for (int k = 0; k < 4; k++) q[k] = q[k] * scale + new Vector2(Size * 0.5f, Size * 0.5f);
        int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(q[0].x, q[1].x, q[2].x, q[3].x)));
        int x1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(q[0].x, q[1].x, q[2].x, q[3].x)));
        int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(q[0].y, q[1].y, q[2].y, q[3].y)));
        int y1 = Mathf.Min(Size - 1, Mathf.CeilToInt(Mathf.Max(q[0].y, q[1].y, q[2].y, q[3].y)));
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                if (Inside(new Vector2(x + 0.5f, y + 0.5f), q)) px[y * Size + x] = col;
            }
        }
    }

    // 볼록 사각형 안쪽인지 (네 변의 외적 부호가 모두 같음)
    static bool Inside(Vector2 p, Vector2[] q)
    {
        bool? sign = null;
        for (int i = 0; i < 4; i++)
        {
            Vector2 a = q[i], b = q[(i + 1) % 4];
            float cross = (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
            if (Mathf.Abs(cross) < 1e-4f) continue;
            bool s = cross > 0f;
            if (sign == null) sign = s;
            else if (sign != s) return false;
        }
        return true;
    }
}
