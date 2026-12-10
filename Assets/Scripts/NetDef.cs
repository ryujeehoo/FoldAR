using System.Collections.Generic;
using UnityEngine;

// 전개도의 면 하나
public class FaceDef
{
    public Vector2[] verts;          // 펼쳐진 상태의 꼭짓점 (반시계 방향, 전개도 좌표)
    public int parent = -1;          // 붙어 있는 부모 면 번호 (-1이면 바닥 면)
    public Vector2 hingeA, hingeB;   // 부모 면과 맞닿은 모서리 = 경첩
    public float foldAngle;          // 다 접혔을 때 경첩이 회전하는 각도
    public Color color;
}

public enum QuestionType
{
    Shape,      // 접으면 어떤 입체가 될까?
    Opposite,   // 마주 보는 면은 무슨 색?
    OX,         // 정육면체가 될까?
}

// 전개도 하나 = 퀴즈 문제 하나
public class NetDef
{
    public QuestionType type;
    public string answer;            // 정답 입체 이름 (모양 맞히기 문제만)
    public string[] faceNames;       // 면 색 이름 (마주 보는 면 문제만)
    public List<FaceDef> faces = new List<FaceDef>();
    public int level;                // 0이면 접는 횟수로 자동 계산, 낯선 입체는 직접 지정

    // 난이도 = 바닥 면에서 가장 먼 면까지 연속으로 접히는 횟수
    // (머릿속으로 접는 횟수가 많을수록 어렵다: Shepard & Feng, 1972)
    public int FoldDepth()
    {
        int[] depth = new int[faces.Count];
        int max = 0;
        for (int i = 0; i < faces.Count; i++)
        {
            if (faces[i].parent >= 0) depth[i] = depth[faces[i].parent] + 1;
            max = Mathf.Max(max, depth[i]);
        }
        return max;
    }

    // 별 1~5개 (평범한 전개도는 1~3, 별·팔면체·도넛 같은 낯선 입체는 4~5)
    public int Stars()
    {
        return level > 0 ? level : Mathf.Clamp(FoldDepth() - 1, 1, 3);
    }
}

// 전개도를 쉽게 만들기 위한 도우미
public static class NetBuilder
{
    static readonly Color[] palette =
    {
        // 흐린 파스텔은 카메라 화면 위에서 회색 그림자처럼 보여서, 밝고 또렷한 사탕색으로
        new Color(1f, 0.76f, 0.28f),
        new Color(0.30f, 0.80f, 0.66f),
        new Color(0.60f, 0.54f, 0.96f),
        new Color(1f, 0.52f, 0.44f),
        new Color(0.34f, 0.66f, 0.98f),
        new Color(0.60f, 0.84f, 0.32f),
        new Color(0.98f, 0.52f, 0.72f),
    };

    public static Vector2[] Rect(float width, float height)
    {
        return new Vector2[] { new Vector2(0, 0), new Vector2(width, 0), new Vector2(width, height), new Vector2(0, height) };
    }

    public static Vector2[] Triangle()
    {
        return new Vector2[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, Mathf.Sqrt(3f) / 2f) };
    }

    // 바닥 면 추가
    public static int AddRoot(NetDef net, Vector2[] verts)
    {
        net.faces.Add(new FaceDef { verts = verts, color = palette[0] });
        return net.faces.Count - 1;
    }

    // 부모 면의 edge번째 모서리(꼭짓점 edge -> edge+1) 바깥쪽에 직사각형을 붙임
    public static int AddRect(NetDef net, int parent, int edge, float height, float foldAngle)
    {
        GetEdge(net, parent, edge, out Vector2 a, out Vector2 b, out Vector2 n);
        Vector2[] verts = { b, a, a + n * height, b + n * height };
        return AddChild(net, parent, verts, a, b, foldAngle);
    }

    // 부모 면의 edge번째 모서리 바깥쪽에 정삼각형을 붙임
    public static int AddTriangle(NetDef net, int parent, int edge, float foldAngle)
    {
        GetEdge(net, parent, edge, out Vector2 a, out Vector2 b, out Vector2 n);
        Vector2 apex = (a + b) * 0.5f + n * (Vector2.Distance(a, b) * Mathf.Sqrt(3f) / 2f);
        Vector2[] verts = { b, a, apex };
        return AddChild(net, parent, verts, a, b, foldAngle);
    }

    // 한 변의 길이가 1인 정다각형 (반시계 방향, 첫 변은 x축 위)
    public static Vector2[] RegularPolygon(int sides)
    {
        Vector2[] verts = new Vector2[sides];
        float angle = 0f;
        for (int i = 1; i < sides; i++)
        {
            verts[i] = verts[i - 1] + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            angle += 2f * Mathf.PI / sides;
        }
        return verts;
    }

    // 부모 면의 edge번째 모서리 바깥쪽에 임의의 다각형을 붙임
    // shape: 첫 변이 (0,0)->(1,0)이고 위쪽(+y)으로 펼쳐진 반시계 방향 다각형, 모서리 길이에 맞춰 늘어남
    public static int AddPolygon(NetDef net, int parent, int edge, Vector2[] shape, float foldAngle)
    {
        GetEdge(net, parent, edge, out Vector2 a, out Vector2 b, out Vector2 n);
        float length = Vector2.Distance(a, b);
        Vector2 u = (a - b) / length;
        Vector2[] verts = new Vector2[shape.Length];
        for (int i = 0; i < shape.Length; i++) verts[i] = b + (u * shape[i].x + n * shape[i].y) * length;
        return AddChild(net, parent, verts, a, b, foldAngle);
    }

    // 좌표를 직접 준 면을 붙임 (시뮬레이션으로 만든 챌린저 전개도용)
    public static int AddFace(NetDef net, int parent, Vector2[] verts, Vector2 hingeA, Vector2 hingeB, float foldAngle)
    {
        return AddChild(net, parent, verts, hingeA, hingeB, foldAngle);
    }

    // 격자 모양 전개도 (정육면체, 직육면체)
    // rows: 위에서부터 한 줄씩, 'X' = 면이 있는 칸
    // colWidths, rowHeights: 칸마다 다른 크기를 주면 직육면체가 됨 (null이면 모두 1)
    public static NetDef FromGrid(string answer, float[] colWidths, float[] rowHeights, params string[] rows)
    {
        NetDef net = new NetDef { answer = answer };
        int rowCount = rows.Length;
        int colCount = 0;
        foreach (string row in rows) colCount = Mathf.Max(colCount, row.Length);

        float[] xs = new float[colCount + 1];
        for (int c = 0; c < colCount; c++) xs[c + 1] = xs[c] + (colWidths != null ? colWidths[c] : 1f);
        float[] ys = new float[rowCount + 1];
        for (int r = 0; r < rowCount; r++) ys[r + 1] = ys[r] - (rowHeights != null ? rowHeights[r] : 1f);

        int[,] faceIndex = new int[rowCount, colCount];
        for (int r = 0; r < rowCount; r++)
            for (int c = 0; c < colCount; c++)
                faceIndex[r, c] = -1;

        // 첫 번째 칸부터 너비 우선 탐색으로 이웃 칸을 하나씩 붙임
        Queue<Vector2Int> queue = new Queue<Vector2Int>();
        for (int r = 0; r < rowCount && queue.Count == 0; r++)
        {
            for (int c = 0; c < rows[r].Length; c++)
            {
                if (rows[r][c] == 'X')
                {
                    faceIndex[r, c] = AddRoot(net, CellVerts(xs, ys, r, c));
                    queue.Enqueue(new Vector2Int(c, r));
                    break;
                }
            }
        }

        Vector2Int[] dirs = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
        while (queue.Count > 0)
        {
            Vector2Int cell = queue.Dequeue();
            foreach (Vector2Int d in dirs)
            {
                int c = cell.x + d.x;
                int r = cell.y + d.y;
                if (r < 0 || r >= rowCount || c < 0 || c >= rows[r].Length) continue;
                if (rows[r][c] != 'X' || faceIndex[r, c] >= 0) continue;

                // 두 칸이 맞닿은 모서리 계산
                Vector2 a, b;
                if (d.x != 0)
                {
                    float x = d.x > 0 ? xs[cell.x + 1] : xs[cell.x];
                    a = new Vector2(x, ys[r + 1]);
                    b = new Vector2(x, ys[r]);
                }
                else
                {
                    float y = d.y > 0 ? ys[cell.y + 1] : ys[cell.y];
                    a = new Vector2(xs[c], y);
                    b = new Vector2(xs[c + 1], y);
                }

                faceIndex[r, c] = AddChild(net, faceIndex[cell.y, cell.x], CellVerts(xs, ys, r, c), a, b, 90f);
                queue.Enqueue(new Vector2Int(c, r));
            }
        }
        return net;
    }

    static Vector2[] CellVerts(float[] xs, float[] ys, int r, int c)
    {
        return new Vector2[]
        {
            new Vector2(xs[c], ys[r + 1]), new Vector2(xs[c + 1], ys[r + 1]),
            new Vector2(xs[c + 1], ys[r]), new Vector2(xs[c], ys[r]),
        };
    }

    static void GetEdge(NetDef net, int parent, int edge, out Vector2 a, out Vector2 b, out Vector2 outward)
    {
        Vector2[] p = net.faces[parent].verts;
        a = p[edge];
        b = p[(edge + 1) % p.Length];
        Vector2 d = (b - a).normalized;
        // 반시계 방향 다각형에서 모서리의 오른쪽이 바깥쪽
        outward = new Vector2(d.y, -d.x);
    }

    static int AddChild(NetDef net, int parent, Vector2[] verts, Vector2 a, Vector2 b, float foldAngle)
    {
        FaceDef face = new FaceDef
        {
            verts = verts,
            parent = parent,
            hingeA = a,
            hingeB = b,
            foldAngle = foldAngle,
            color = palette[net.faces.Count % palette.Length],
        };
        net.faces.Add(face);
        return net.faces.Count - 1;
    }
}
