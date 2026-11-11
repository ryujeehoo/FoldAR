using UnityEngine;

// 챌린저 단계 전개도 (Sim/challenge_nets.py로 만들고 다시 접어 검사한 좌표)
// 원기둥·원뿔은 둥근 면을 12조각으로 나눠서 근사
public static class ChallengeNets
{
    public static NetDef Cylinder()
    {
        NetDef net = new NetDef { answer = NetLibrary.Cylinder, level = 5 };
        NetBuilder.AddRoot(net, new[] { new Vector2(0.0000f, 0.0000f), new Vector2(1.0000f, 0.0000f), new Vector2(1.8660f, 0.5000f), new Vector2(2.3660f, 1.3660f), new Vector2(2.3660f, 2.3660f), new Vector2(1.8660f, 3.2321f), new Vector2(1.0000f, 3.7321f), new Vector2(-0.0000f, 3.7321f), new Vector2(-0.8660f, 3.2321f), new Vector2(-1.3660f, 2.3660f), new Vector2(-1.3660f, 1.3660f), new Vector2(-0.8660f, 0.5000f) });
        NetBuilder.AddFace(net, 0, new[] { new Vector2(1.0000f, -0.0000f), new Vector2(0.0000f, 0.0000f), new Vector2(-0.0000f, -2.2000f), new Vector2(1.0000f, -2.2000f) }, new Vector2(0.0000f, 0.0000f), new Vector2(1.0000f, -0.0000f), 90.00f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(1.8660f, 0.5000f), new Vector2(1.0000f, 0.0000f), new Vector2(2.1000f, -1.9053f), new Vector2(2.9660f, -1.4053f) }, new Vector2(1.0000f, 0.0000f), new Vector2(1.8660f, 0.5000f), 90.00f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(2.3660f, 1.3660f), new Vector2(1.8660f, 0.5000f), new Vector2(3.7713f, -0.6000f), new Vector2(4.2713f, 0.2660f) }, new Vector2(1.8660f, 0.5000f), new Vector2(2.3660f, 1.3660f), 90.00f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(2.3660f, 2.3660f), new Vector2(2.3660f, 1.3660f), new Vector2(4.5660f, 1.3660f), new Vector2(4.5660f, 2.3660f) }, new Vector2(2.3660f, 1.3660f), new Vector2(2.3660f, 2.3660f), 90.00f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(1.8660f, 3.2321f), new Vector2(2.3660f, 2.3660f), new Vector2(4.2713f, 3.4660f), new Vector2(3.7713f, 4.3321f) }, new Vector2(2.3660f, 2.3660f), new Vector2(1.8660f, 3.2321f), 90.00f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(1.0000f, 3.7321f), new Vector2(1.8660f, 3.2321f), new Vector2(2.9660f, 5.1373f), new Vector2(2.1000f, 5.6373f) }, new Vector2(1.8660f, 3.2321f), new Vector2(1.0000f, 3.7321f), 90.00f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(-0.0000f, 3.7321f), new Vector2(1.0000f, 3.7321f), new Vector2(1.0000f, 5.9321f), new Vector2(0.0000f, 5.9321f) }, new Vector2(1.0000f, 3.7321f), new Vector2(-0.0000f, 3.7321f), 90.00f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(-0.8660f, 3.2321f), new Vector2(-0.0000f, 3.7321f), new Vector2(-1.1000f, 5.6373f), new Vector2(-1.9660f, 5.1373f) }, new Vector2(-0.0000f, 3.7321f), new Vector2(-0.8660f, 3.2321f), 90.00f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(-1.3660f, 2.3660f), new Vector2(-0.8660f, 3.2321f), new Vector2(-2.7713f, 4.3321f), new Vector2(-3.2713f, 3.4660f) }, new Vector2(-0.8660f, 3.2321f), new Vector2(-1.3660f, 2.3660f), 90.00f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(-1.3660f, 1.3660f), new Vector2(-1.3660f, 2.3660f), new Vector2(-3.5660f, 2.3660f), new Vector2(-3.5660f, 1.3660f) }, new Vector2(-1.3660f, 2.3660f), new Vector2(-1.3660f, 1.3660f), 90.00f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(-0.8660f, 0.5000f), new Vector2(-1.3660f, 1.3660f), new Vector2(-3.2713f, 0.2660f), new Vector2(-2.7713f, -0.6000f) }, new Vector2(-1.3660f, 1.3660f), new Vector2(-0.8660f, 0.5000f), 90.00f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(0.0000f, 0.0000f), new Vector2(-0.8660f, 0.5000f), new Vector2(-1.9660f, -1.4053f), new Vector2(-1.1000f, -1.9053f) }, new Vector2(-0.8660f, 0.5000f), new Vector2(0.0000f, 0.0000f), 90.00f);
        NetBuilder.AddFace(net, 1, new[] { new Vector2(-0.8660f, -2.7000f), new Vector2(-1.3660f, -3.5660f), new Vector2(-1.3660f, -4.5660f), new Vector2(-0.8660f, -5.4321f), new Vector2(-0.0000f, -5.9321f), new Vector2(1.0000f, -5.9321f), new Vector2(1.8660f, -5.4321f), new Vector2(2.3660f, -4.5660f), new Vector2(2.3660f, -3.5660f), new Vector2(1.8660f, -2.7000f), new Vector2(1.0000f, -2.2000f), new Vector2(0.0000f, -2.2000f) }, new Vector2(0.0000f, -2.2000f), new Vector2(1.0000f, -2.2000f), 90.00f);
        return net;
    }

    public static NetDef Cone()
    {
        NetDef net = new NetDef { answer = NetLibrary.Cone, level = 5 };
        NetBuilder.AddRoot(net, new[] { new Vector2(0.0000f, 0.0000f), new Vector2(1.0000f, 0.0000f), new Vector2(1.8660f, 0.5000f), new Vector2(2.3660f, 1.3660f), new Vector2(2.3660f, 2.3660f), new Vector2(1.8660f, 3.2321f), new Vector2(1.0000f, 3.7321f), new Vector2(-0.0000f, 3.7321f), new Vector2(-0.8660f, 3.2321f), new Vector2(-1.3660f, 2.3660f), new Vector2(-1.3660f, 1.3660f), new Vector2(-0.8660f, 0.5000f) });
        NetBuilder.AddFace(net, 0, new[] { new Vector2(1.0000f, 0.0000f), new Vector2(0.0000f, 0.0000f), new Vector2(0.5000f, -3.7043f) }, new Vector2(0.0000f, 0.0000f), new Vector2(1.0000f, 0.0000f), 120.25f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(1.8660f, 0.5000f), new Vector2(1.0000f, 0.0000f), new Vector2(3.2852f, -2.9580f) }, new Vector2(1.0000f, 0.0000f), new Vector2(1.8660f, 0.5000f), 120.25f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(2.3660f, 1.3660f), new Vector2(1.8660f, 0.5000f), new Vector2(5.3241f, -0.9192f) }, new Vector2(1.8660f, 0.5000f), new Vector2(2.3660f, 1.3660f), 120.25f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(2.3660f, 2.3660f), new Vector2(2.3660f, 1.3660f), new Vector2(6.0704f, 1.8660f) }, new Vector2(2.3660f, 1.3660f), new Vector2(2.3660f, 2.3660f), 120.25f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(1.8660f, 3.2321f), new Vector2(2.3660f, 2.3660f), new Vector2(5.3241f, 4.6512f) }, new Vector2(2.3660f, 2.3660f), new Vector2(1.8660f, 3.2321f), 120.25f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(1.0000f, 3.7321f), new Vector2(1.8660f, 3.2321f), new Vector2(3.2852f, 6.6901f) }, new Vector2(1.8660f, 3.2321f), new Vector2(1.0000f, 3.7321f), 120.25f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(-0.0000f, 3.7321f), new Vector2(1.0000f, 3.7321f), new Vector2(0.5000f, 7.4364f) }, new Vector2(1.0000f, 3.7321f), new Vector2(-0.0000f, 3.7321f), 120.25f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(-0.8660f, 3.2321f), new Vector2(-0.0000f, 3.7321f), new Vector2(-2.2852f, 6.6901f) }, new Vector2(-0.0000f, 3.7321f), new Vector2(-0.8660f, 3.2321f), 120.25f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(-1.3660f, 2.3660f), new Vector2(-0.8660f, 3.2321f), new Vector2(-4.3241f, 4.6512f) }, new Vector2(-0.8660f, 3.2321f), new Vector2(-1.3660f, 2.3660f), 120.25f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(-1.3660f, 1.3660f), new Vector2(-1.3660f, 2.3660f), new Vector2(-5.0704f, 1.8660f) }, new Vector2(-1.3660f, 2.3660f), new Vector2(-1.3660f, 1.3660f), 120.25f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(-0.8660f, 0.5000f), new Vector2(-1.3660f, 1.3660f), new Vector2(-4.3241f, -0.9192f) }, new Vector2(-1.3660f, 1.3660f), new Vector2(-0.8660f, 0.5000f), 120.25f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(0.0000f, 0.0000f), new Vector2(-0.8660f, 0.5000f), new Vector2(-2.2852f, -2.9580f) }, new Vector2(-0.8660f, 0.5000f), new Vector2(0.0000f, 0.0000f), 120.25f);
        return net;
    }

    public static NetDef TwistedPrism()
    {
        NetDef net = new NetDef { answer = NetLibrary.TwistedPrism, level = 5 };
        NetBuilder.AddRoot(net, new[] { new Vector2(0.0000f, 0.0000f), new Vector2(1.0000f, 0.0000f), new Vector2(1.0000f, 1.0000f), new Vector2(0.0000f, 1.0000f) });
        NetBuilder.AddFace(net, 0, new[] { new Vector2(1.0000f, 0.0000f), new Vector2(0.0000f, -0.0000f), new Vector2(0.5000f, -0.8660f) }, new Vector2(0.0000f, -0.0000f), new Vector2(1.0000f, 0.0000f), 76.16f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(1.0000f, 1.0000f), new Vector2(1.0000f, 0.0000f), new Vector2(1.8660f, 0.5000f) }, new Vector2(1.0000f, 0.0000f), new Vector2(1.0000f, 1.0000f), 76.16f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(0.0000f, 1.0000f), new Vector2(1.0000f, 1.0000f), new Vector2(0.5000f, 1.8660f) }, new Vector2(1.0000f, 1.0000f), new Vector2(0.0000f, 1.0000f), 76.16f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(0.0000f, -0.0000f), new Vector2(0.0000f, 1.0000f), new Vector2(-0.8660f, 0.5000f) }, new Vector2(0.0000f, 1.0000f), new Vector2(0.0000f, -0.0000f), 76.16f);
        NetBuilder.AddFace(net, 1, new[] { new Vector2(-0.0000f, -0.0000f), new Vector2(-0.5000f, -0.8660f), new Vector2(0.5000f, -0.8660f) }, new Vector2(-0.0000f, -0.0000f), new Vector2(0.5000f, -0.8660f), 52.45f);
        NetBuilder.AddFace(net, 1, new[] { new Vector2(1.0000f, -0.0000f), new Vector2(0.5000f, -0.8660f), new Vector2(1.5000f, -0.8660f) }, new Vector2(0.5000f, -0.8660f), new Vector2(1.0000f, -0.0000f), 52.45f);
        NetBuilder.AddFace(net, 2, new[] { new Vector2(1.0000f, 1.0000f), new Vector2(1.8660f, 0.5000f), new Vector2(1.8660f, 1.5000f) }, new Vector2(1.8660f, 0.5000f), new Vector2(1.0000f, 1.0000f), 52.45f);
        NetBuilder.AddFace(net, 3, new[] { new Vector2(0.0000f, 1.0000f), new Vector2(0.5000f, 1.8660f), new Vector2(-0.5000f, 1.8660f) }, new Vector2(0.5000f, 1.8660f), new Vector2(0.0000f, 1.0000f), 52.45f);
        NetBuilder.AddFace(net, 5, new[] { new Vector2(-0.5000f, -1.8660f), new Vector2(0.5000f, -1.8660f), new Vector2(0.5000f, -0.8660f), new Vector2(-0.5000f, -0.8660f) }, new Vector2(-0.5000f, -0.8660f), new Vector2(0.5000f, -0.8660f), 76.16f);
        return net;
    }

    public static NetDef SpikyCube()
    {
        NetDef net = new NetDef { answer = NetLibrary.SpikyCube, level = 5 };
        NetBuilder.AddRoot(net, new[] { new Vector2(0.0000f, 0.0000f), new Vector2(1.0000f, 0.0000f), new Vector2(0.5000f, 0.8602f) });
        NetBuilder.AddFace(net, 0, new[] { new Vector2(1.0000f, 0.0000f), new Vector2(0.0000f, 0.0000f), new Vector2(0.5000f, -0.8602f) }, new Vector2(0.0000f, 0.0000f), new Vector2(1.0000f, 0.0000f), -18.92f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(1.0000f, 0.0000f), new Vector2(1.4949f, 0.8689f), new Vector2(0.5000f, 0.8602f) }, new Vector2(1.0000f, 0.0000f), new Vector2(0.5000f, 0.8602f), 70.25f);
        NetBuilder.AddFace(net, 0, new[] { new Vector2(-0.4949f, 0.8689f), new Vector2(0.0000f, 0.0000f), new Vector2(0.5000f, 0.8602f) }, new Vector2(0.5000f, 0.8602f), new Vector2(0.0000f, 0.0000f), 70.25f);
        NetBuilder.AddFace(net, 2, new[] { new Vector2(1.4949f, 0.8689f), new Vector2(0.9849f, 1.7291f), new Vector2(0.5000f, 0.8602f) }, new Vector2(1.4949f, 0.8689f), new Vector2(0.5000f, 0.8602f), 70.25f);
        NetBuilder.AddFace(net, 2, new[] { new Vector2(1.4949f, 0.8689f), new Vector2(1.0000f, 0.0000f), new Vector2(1.9949f, 0.0087f) }, new Vector2(1.0000f, 0.0000f), new Vector2(1.4949f, 0.8689f), -18.92f);
        NetBuilder.AddFace(net, 4, new[] { new Vector2(0.9849f, 1.7291f), new Vector2(1.4949f, 0.8689f), new Vector2(1.9798f, 1.7378f) }, new Vector2(1.4949f, 0.8689f), new Vector2(0.9849f, 1.7291f), -18.92f);
        NetBuilder.AddFace(net, 3, new[] { new Vector2(0.0000f, 0.0000f), new Vector2(-0.4949f, 0.8689f), new Vector2(-0.9949f, 0.0087f) }, new Vector2(-0.4949f, 0.8689f), new Vector2(0.0000f, 0.0000f), -18.92f);
        NetBuilder.AddFace(net, 6, new[] { new Vector2(1.4798f, 2.5980f), new Vector2(0.9849f, 1.7291f), new Vector2(1.9798f, 1.7378f) }, new Vector2(1.9798f, 1.7378f), new Vector2(0.9849f, 1.7291f), 70.25f);
        NetBuilder.AddFace(net, 6, new[] { new Vector2(1.4949f, 0.8689f), new Vector2(2.4948f, 0.8864f), new Vector2(1.9798f, 1.7378f) }, new Vector2(1.4949f, 0.8689f), new Vector2(1.9798f, 1.7378f), 70.25f);
        NetBuilder.AddFace(net, 1, new[] { new Vector2(1.4949f, -0.8689f), new Vector2(1.0000f, -0.0000f), new Vector2(0.5000f, -0.8602f) }, new Vector2(0.5000f, -0.8602f), new Vector2(1.0000f, -0.0000f), 70.25f);
        NetBuilder.AddFace(net, 1, new[] { new Vector2(0.0000f, 0.0000f), new Vector2(-0.4949f, -0.8689f), new Vector2(0.5000f, -0.8602f) }, new Vector2(0.0000f, 0.0000f), new Vector2(0.5000f, -0.8602f), 70.25f);
        NetBuilder.AddFace(net, 10, new[] { new Vector2(1.0000f, 0.0000f), new Vector2(1.4949f, -0.8689f), new Vector2(1.9949f, -0.0087f) }, new Vector2(1.4949f, -0.8689f), new Vector2(1.0000f, 0.0000f), -18.92f);
        NetBuilder.AddFace(net, 10, new[] { new Vector2(0.9849f, -1.7291f), new Vector2(1.4949f, -0.8689f), new Vector2(0.5000f, -0.8602f) }, new Vector2(0.5000f, -0.8602f), new Vector2(1.4949f, -0.8689f), 70.25f);
        NetBuilder.AddFace(net, 11, new[] { new Vector2(-0.4949f, -0.8689f), new Vector2(0.0000f, 0.0000f), new Vector2(-0.9949f, -0.0087f) }, new Vector2(0.0000f, 0.0000f), new Vector2(-0.4949f, -0.8689f), -18.92f);
        NetBuilder.AddFace(net, 7, new[] { new Vector2(-0.4949f, 0.8689f), new Vector2(-1.4949f, 0.8689f), new Vector2(-0.9949f, 0.0087f) }, new Vector2(-0.4949f, 0.8689f), new Vector2(-0.9949f, 0.0087f), 70.25f);
        NetBuilder.AddFace(net, 14, new[] { new Vector2(-1.4949f, -0.8689f), new Vector2(-0.4949f, -0.8689f), new Vector2(-0.9949f, -0.0087f) }, new Vector2(-0.9949f, -0.0087f), new Vector2(-0.4949f, -0.8689f), 70.25f);
        NetBuilder.AddFace(net, 12, new[] { new Vector2(1.4949f, -0.8689f), new Vector2(2.4949f, -0.8689f), new Vector2(1.9949f, -0.0087f) }, new Vector2(1.4949f, -0.8689f), new Vector2(1.9949f, -0.0087f), 70.25f);
        NetBuilder.AddFace(net, 13, new[] { new Vector2(1.4949f, -0.8689f), new Vector2(0.9849f, -1.7291f), new Vector2(1.9798f, -1.7378f) }, new Vector2(0.9849f, -1.7291f), new Vector2(1.4949f, -0.8689f), -18.92f);
        NetBuilder.AddFace(net, 16, new[] { new Vector2(-0.4949f, -0.8689f), new Vector2(-1.4949f, -0.8689f), new Vector2(-0.9949f, -1.7292f) }, new Vector2(-1.4949f, -0.8689f), new Vector2(-0.4949f, -0.8689f), -18.92f);
        NetBuilder.AddFace(net, 5, new[] { new Vector2(2.4949f, 0.8689f), new Vector2(1.4949f, 0.8689f), new Vector2(1.9949f, 0.0087f) }, new Vector2(1.9949f, 0.0087f), new Vector2(1.4949f, 0.8689f), 70.25f);
        NetBuilder.AddFace(net, 18, new[] { new Vector2(2.4948f, -0.8864f), new Vector2(1.4949f, -0.8689f), new Vector2(1.9798f, -1.7378f) }, new Vector2(1.9798f, -1.7378f), new Vector2(1.4949f, -0.8689f), 70.25f);
        NetBuilder.AddFace(net, 8, new[] { new Vector2(2.4798f, 2.5980f), new Vector2(1.4798f, 2.5980f), new Vector2(1.9798f, 1.7378f) }, new Vector2(1.9798f, 1.7378f), new Vector2(1.4798f, 2.5980f), 70.25f);
        NetBuilder.AddFace(net, 21, new[] { new Vector2(2.9745f, -1.7638f), new Vector2(2.4948f, -0.8864f), new Vector2(1.9798f, -1.7378f) }, new Vector2(1.9798f, -1.7378f), new Vector2(2.4948f, -0.8864f), 70.25f);
        return net;
    }
}
