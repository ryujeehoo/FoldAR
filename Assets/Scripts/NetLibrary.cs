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

    public static readonly string[] ShapeNames = { Cube, Cuboid, TriPrism, SquarePyramid, Tetrahedron };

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

        foreach (NetDef net in list) net.type = QuestionType.Shape;
        return list;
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

    // 섞은 뒤 쉬운 문제(접는 횟수가 적은 것)부터 정렬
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
                if (net.FoldDepth() == d) sorted.Add(net);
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
