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

        return list;
    }

    // 모드 2: 이 전개도로 정육면체를 만들 수 있을까요? (O/X)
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
        return list;
    }

    // 정답 1개 + 다른 보기 3개를 섞어서 반환
    public static string[] MakeOptions(string answer)
    {
        List<string> others = new List<string>(ShapeNames);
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
