using System.Collections.Generic;
using UnityEngine;

// 퀴즈에 나오는 전개도 모음
public static class NetLibrary
{
    public const string Cube = "정육면체";
    public const string Cuboid = "직육면체";
    public const string TriPrism = "삼각기둥";
    public const string SquarePyramid = "사각뿔";
    public const string Tetrahedron = "삼각뿔";
    public const string PentaPyramid = "오각뿔";
    public const string Octahedron = "정팔면체";
    public const string Donut = "네모 도넛";

    public static readonly string[] ShapeNames = { Cube, Cuboid, TriPrism, SquarePyramid, Tetrahedron, PentaPyramid, Octahedron, Donut };

    // 챌린저 단계: 둥근 모양, 꼬인 모양, 뾰족한 모양
    public const string Cylinder = "원기둥";
    public const string Cone = "원뿔";
    public const string TwistedPrism = "꼬인 기둥";
    public const string SpikyCube = "뾰족 큐브";
    public static readonly string[] ChallengeNames = { Cylinder, Cone, TwistedPrism, SpikyCube };

    // 마주 보는 면 문제에 쓰는 색 이름
    public static readonly string[] ColorNames = { "빨강", "노랑", "초록", "파랑", "보라", "주황" };
    public static readonly Color[] NamedColors =
    {
        new Color(0.89f, 0.29f, 0.29f),
        new Color(0.98f, 0.82f, 0.30f),
        new Color(0.39f, 0.70f, 0.36f),
        new Color(0.27f, 0.54f, 0.87f),
        new Color(0.58f, 0.44f, 0.85f),
        new Color(0.95f, 0.56f, 0.22f),
    };

    // 접는 각도 = 180도 - 두 면 사이의 각(이면각)
    const float PrismSideFold = 120f;   // 정삼각기둥 옆면끼리 60도
    const float PyramidFold = 125.26f;  // 정사각뿔 밑면과 옆면 54.74도
    const float TetraFold = 109.47f;    // 정사면체 면끼리 70.53도
    const float PentaFold = 142.62f;    // 오각뿔 밑면과 옆면 37.38도 (시뮬레이션으로 계산)
    const float OctaFold = 70.53f;      // 정팔면체 면끼리 109.47도

    // 모드 1: 접으면 어떤 입체가 될까요?
    public static List<NetDef> ShapeQuestions()
    {
        List<NetDef> list = new List<NetDef>();

        // 정육면체 (십자 모양)
        list.Add(NetBuilder.FromGrid(Cube, null, null,
            ".X..",
            "XXXX",
            ".X.."));

        // 정육면체 (계단 모양)
        list.Add(NetBuilder.FromGrid(Cube, null, null,
            "XX..",
            ".XX.",
            "..XX"));

        // 직육면체: 가로 1, 세로 1.5, 높이 0.6
        list.Add(NetBuilder.FromGrid(Cuboid,
            new float[] { 0.6f, 1f, 0.6f, 1f },
            new float[] { 0.6f, 1.5f, 0.6f },
            ".X..",
            "XXXX",
            ".X.."));

        // 삼각기둥: 직사각형 3개 + 정삼각형 2개
        NetDef prism = new NetDef { answer = TriPrism };
        int mid = NetBuilder.AddRoot(prism, NetBuilder.Rect(1f, 1.6f));
        NetBuilder.AddRect(prism, mid, 1, 1f, PrismSideFold);
        NetBuilder.AddRect(prism, mid, 3, 1f, PrismSideFold);
        NetBuilder.AddTriangle(prism, mid, 0, 90f);
        NetBuilder.AddTriangle(prism, mid, 2, 90f);
        list.Add(prism);

        // 사각뿔: 정사각형 1개 + 정삼각형 4개
        NetDef pyramid = new NetDef { answer = SquarePyramid };
        int square = NetBuilder.AddRoot(pyramid, NetBuilder.Rect(1f, 1f));
        for (int edge = 0; edge < 4; edge++) NetBuilder.AddTriangle(pyramid, square, edge, PyramidFold);
        list.Add(pyramid);

        // 삼각뿔(정사면체): 정삼각형 4개
        NetDef tetra = new NetDef { answer = Tetrahedron };
        int center = NetBuilder.AddRoot(tetra, NetBuilder.Triangle());
        for (int edge = 0; edge < 3; edge++) NetBuilder.AddTriangle(tetra, center, edge, TetraFold);
        list.Add(tetra);

        // 고난도 ★★★★: 별 모양 전개도 -> 오각뿔
        NetDef penta = new NetDef { answer = PentaPyramid, level = 3 };
        int pentagon = NetBuilder.AddRoot(penta, NetBuilder.RegularPolygon(5));
        for (int edge = 0; edge < 5; edge++) NetBuilder.AddTriangle(penta, pentagon, edge, PentaFold);
        list.Add(penta);

        list.Add(OctahedronNets()[0]);
        list.Add(DonutNet());

        foreach (NetDef net in list) net.type = QuestionType.Shape;
        return list;
    }

    // 챌린저 단계 (전개도 좌표는 ChallengeNets.cs)
    public static List<NetDef> ChallengeQuestions()
    {
        List<NetDef> list = new List<NetDef>
        {
            ChallengeNets.Cylinder(), ChallengeNets.Cone(), ChallengeNets.TwistedPrism(), ChallengeNets.SpikyCube(),
        };
        foreach (NetDef net in list) net.type = QuestionType.Shape;
        return list;
    }

    public static bool IsChallenge(NetDef net)
    {
        return System.Array.IndexOf(ChallengeNames, net.answer) >= 0;
    }

    // 책상 위에 처음 놓이는 시작 큐브 (누르면 펼쳐지면서 게임 시작)
    public static NetDef StartCube()
    {
        return NetBuilder.FromGrid(Cube, null, null,
            ".X..",
            "XXXX",
            ".X..");
    }

    // 정팔면체: 정삼각형 8개. (부모 면, 모서리) 순서는 시뮬레이션으로 겹치지 않는 것을 찾음
    static List<NetDef> OctahedronNets()
    {
        int[][] steps =
        {
            new[] { 0, 2, 0, 1, 0, 0, 3, 1, 3, 2, 2, 2, 5, 1 },
            new[] { 0, 0, 1, 1, 2, 2, 0, 1, 3, 2, 3, 1, 0, 2 },
        };
        List<NetDef> list = new List<NetDef>();
        foreach (int[] s in steps)
        {
            NetDef octa = new NetDef { answer = Octahedron, level = 4 };
            NetBuilder.AddRoot(octa, NetBuilder.Triangle());
            for (int k = 0; k < s.Length; k += 2) NetBuilder.AddTriangle(octa, s[k], s[k + 1], OctaFold);
            list.Add(octa);
        }
        return list;
    }

    // 네모 도넛: 가운데가 뚫린 액자 모양 (바깥 벽 4 + 윗면 4 + 아랫면 4 + 안쪽 벽 4 = 16면)
    static NetDef DonutNet()
    {
        NetDef donut = new NetDef { answer = Donut, level = 5 };
        Vector2[] trapezoid = { new Vector2(0, 0), new Vector2(1, 0), new Vector2(2f / 3f, 1f / 3f), new Vector2(1f / 3f, 1f / 3f) };

        // 바깥 벽 4개를 한 줄로 잇고, 각 벽의 위·아래 모서리 번호를 기억
        List<int> walls = new List<int>();
        List<int> topEdges = new List<int>();
        List<int> bottomEdges = new List<int>();
        int root = NetBuilder.AddRoot(donut, NetBuilder.Rect(3f, 1f));
        walls.Add(root); topEdges.Add(2); bottomEdges.Add(0);
        int right = NetBuilder.AddRect(donut, root, 1, 3f, 90f);
        walls.Add(right); topEdges.Add(3); bottomEdges.Add(1);
        int right2 = NetBuilder.AddRect(donut, right, 2, 3f, 90f);
        walls.Add(right2); topEdges.Add(3); bottomEdges.Add(1);
        int left = NetBuilder.AddRect(donut, root, 3, 3f, 90f);
        walls.Add(left); topEdges.Add(1); bottomEdges.Add(3);

        for (int i = 0; i < walls.Count; i++)
        {
            int top = NetBuilder.AddPolygon(donut, walls[i], topEdges[i], trapezoid, 90f);
            NetBuilder.AddRect(donut, top, 2, 1f, 90f);   // 안쪽 벽
            NetBuilder.AddPolygon(donut, walls[i], bottomEdges[i], trapezoid, 90f);
        }
        return donut;
    }

    // 정육면체 전개도 11가지 전부
    public static List<NetDef> CubeNets()
    {
        string[][] grids =
        {
            new[] { ".X..", "XXXX", ".X.." }, new[] { "X...", "XXXX", "X..." }, new[] { "X...", "XXXX", ".X.." },
            new[] { "X...", "XXXX", "..X." }, new[] { "X...", "XXXX", "...X" }, new[] { ".X..", "XXXX", "..X." },
            new[] { "XX..", ".XXX", ".X.." }, new[] { "XX..", ".XXX", "..X." }, new[] { "XX..", ".XXX", "...X" },
            new[] { "XX..", ".XX.", "..XX" }, new[] { "XXX..", "..XXX" },
        };
        List<NetDef> list = new List<NetDef>();
        foreach (string[] rows in grids) list.Add(NetBuilder.FromGrid(Cube, null, null, rows));
        return list;
    }

    // 같은 입체를 다르게 펼친 전개도 (정답 뒤 "다른 전개도" 보기용)
    public static List<NetDef> Alternatives(string answer)
    {
        if (answer == Cube) return CubeNets();
        if (answer == Octahedron) return OctahedronNets();
        return new List<NetDef>();
    }

    // 모드 2: 빨간 면과 마주 보는 면은 무슨 색일까요?
    // 접은 뒤 입체 반대편으로 직접 돌아가서 확인하게 함 (체화 학습)
    public static List<NetDef> OppositeQuestions()
    {
        List<NetDef> list = new List<NetDef>();
        list.Add(NetBuilder.FromGrid(null, null, null,
            ".X..",
            "XXXX",
            ".X.."));
        list.Add(NetBuilder.FromGrid(null, null, null,
            "X...",
            "XXXX",
            "...X"));
        list.Add(NetBuilder.FromGrid(null, null, null,
            "XXX..",
            "..XXX"));
        list.Add(NetBuilder.FromGrid(null, null, null,
            "XX..",
            ".XX.",
            "..XX"));

        foreach (NetDef net in list)
        {
            net.type = QuestionType.Opposite;
            net.faceNames = new string[net.faces.Count];
            for (int i = 0; i < net.faces.Count; i++)
            {
                net.faces[i].color = NamedColors[i];
                net.faceNames[i] = ColorNames[i];
            }
        }
        return list;
    }

    // 모드 3: 이 전개도로 정육면체를 만들 수 있을까요? (O/X)
    // 정답은 QuizManager가 실제로 접어 보고 면이 겹치는지로 판단
    public static List<NetDef> OXQuestions()
    {
        List<NetDef> list = new List<NetDef>();
        list.Add(NetBuilder.FromGrid(null, null, null,
            "X...",
            "XXXX",
            "...X"));
        list.Add(NetBuilder.FromGrid(null, null, null,
            "XXXXX",
            "..X.."));
        list.Add(NetBuilder.FromGrid(null, null, null,
            "XXX..",
            "..XXX"));
        list.Add(NetBuilder.FromGrid(null, null, null,
            ".X.X",
            "XXXX"));
        list.Add(NetBuilder.FromGrid(null, null, null,
            "XXX",
            ".X.",
            ".X.",
            ".X."));
        list.Add(NetBuilder.FromGrid(null, null, null,
            "X..X",
            "XXXX"));

        foreach (NetDef net in list) net.type = QuestionType.OX;
        return list;
    }

    // 섞은 뒤 쉬운 문제(별이 적은 것)부터 정렬
    public static List<NetDef> EasyToHard(List<NetDef> list, int count)
    {
        Shuffle(list);
        list = list.GetRange(0, Mathf.Min(count, list.Count));
        // 정렬이 섞은 순서를 유지하도록 안정 정렬 사용
        List<NetDef> sorted = new List<NetDef>();
        for (int d = 0; d <= 10; d++)
        {
            foreach (NetDef net in list)
            {
                if (net.Stars() == d) sorted.Add(net);
            }
        }
        return sorted;
    }

    // 정답 1개 + 다른 보기 3개를 섞어서 반환
    public static string[] MakeOptions(string answer, string[] candidates)
    {
        List<string> others = new List<string>(candidates);
        others.Remove(answer);
        Shuffle(others);

        List<string> options = new List<string> { answer, others[0], others[1], others[2] };
        Shuffle(options);
        return options.ToArray();
    }

    public static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
