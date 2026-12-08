# 칠교 퍼즐 정답 좌표 만들기 + 검증
# 단위: 칸(1칸 = 0.05m, 큰 정사각형 한 변 = 4칸 = 0.2m)
# 각 퍼즐은 "조각 종류, 중심 x, 중심 y, 회전(45도 단위, 반시계)" 목록으로 정의하고,
# 1) 조각끼리 겹치지 않는지  2) 조각들을 합친 모양이 의도한 실루엣과 정확히 같은지 확인한다.
# 마지막에 TangramPuzzle.cs에 붙여 넣을 C# 데이터를 출력한다.
import math

R2 = math.sqrt(2)

# 기본 조각 모양 (꼭짓점 평균이 원점이 되도록 나중에 옮김)
SHAPES = {
    "Large":  [(0, 0), (4, 0), (2, 2)],
    "Medium": [(0, 0), (2 * R2, 0), (R2, R2)],
    "Small":  [(0, 0), (2, 0), (1, 1)],
    "Square": [(0, -1), (1, 0), (0, 1), (-1, 0)],
    "Para":   [(0, 0), (2, 0), (1, 1), (-1, 1)],   # 뒤집기 없이 쓰는 방향
}


def centered(pts):
    cx = sum(p[0] for p in pts) / len(pts)
    cy = sum(p[1] for p in pts) / len(pts)
    return [(x - cx, y - cy) for x, y in pts]


LOCAL = {k: centered(v) for k, v in SHAPES.items()}


def place(kind, cx, cy, rot):
    a = math.radians(45 * rot)
    c, s = math.cos(a), math.sin(a)
    return [(cx + x * c - y * s, cy + x * s + y * c) for x, y in LOCAL[kind]]


def same_poly(a, b, eps=1e-6):
    if len(a) != len(b):
        return False
    return all(any(math.dist(p, q) < eps for q in b) for p in a)


def fit(kind, poly):
    """목표 다각형에 맞는 (중심, 회전)을 찾음"""
    cx = sum(p[0] for p in poly) / len(poly)
    cy = sum(p[1] for p in poly) / len(poly)
    for rot in range(8):
        if same_poly(place(kind, cx, cy, rot), poly):
            return (kind, cx, cy, rot)
    raise ValueError(f"{kind} 조각이 {poly} 모양에 안 맞음 (뒤집기가 필요할 수도)")


def inside(pt, poly):
    """볼록/오목 다각형 안의 점 (경계 제외용 짝수-홀수 규칙)"""
    x, y = pt
    res = False
    n = len(poly)
    for i in range(n):
        x1, y1 = poly[i]
        x2, y2 = poly[(i + 1) % n]
        if (y1 > y) != (y2 > y):
            xi = x1 + (y - y1) * (x2 - x1) / (y2 - y1)
            if x < xi:
                res = not res
    return res


def area(poly):
    return abs(sum(poly[i][0] * poly[(i + 1) % len(poly)][1] - poly[(i + 1) % len(poly)][0] * poly[i][1] for i in range(len(poly)))) / 2


def rot_pts(pts, deg, about=(0, 0)):
    a = math.radians(deg)
    c, s = math.cos(a), math.sin(a)
    ox, oy = about
    return [(ox + (x - ox) * c - (y - oy) * s, oy + (x - ox) * s + (y - oy) * c) for x, y in pts]


# 목표 다각형들 (조각별) + 실루엣 외곽선
def standard_square():
    return [
        ("Large", [(0, 0), (4, 0), (2, 2)]),
        ("Large", [(0, 0), (2, 2), (0, 4)]),
        ("Medium", [(4, 4), (2, 4), (4, 2)]),
        ("Small", [(4, 0), (4, 2), (3, 1)]),
        ("Square", [(3, 1), (4, 2), (3, 3), (2, 2)]),
        ("Small", [(2, 2), (3, 3), (1, 3)]),
        ("Para", [(0, 4), (1, 3), (3, 3), (2, 4)]),
    ]


def big_triangle5():
    return [p for p in standard_square() if p[0] != "Large"]


PUZZLES = []

# 1. 네모 (3조각): 중간 삼각형 + 작은 삼각형 2
PUZZLES.append(("네모", [
    ("Medium", [(0, 0), (0, 2), (2, 2)]),
    ("Small", [(0, 0), (2, 0), (1, 1)]),
    ("Small", [(2, 0), (2, 2), (1, 1)]),
], [(0, 0), (2, 0), (2, 2), (0, 2)]))

# 2. 긴 네모 (4조각): 큰 삼각형 + 중간 + 작은 2
PUZZLES.append(("긴 네모", [
    ("Large", [(0, 0), (4, 0), (2, 2)]),
    ("Medium", [(0, 0), (2, 2), (0, 2)]),
    ("Small", [(4, 0), (4, 2), (3, 1)]),
    ("Small", [(4, 2), (2, 2), (3, 1)]),
], [(0, 0), (4, 0), (4, 2), (0, 2)]))

# 3. 큰 세모 (5조각): 표준 정사각형에서 큰 삼각형 2개를 뺀 나머지 (빗변이 아래로 오게 돌림)
tri = big_triangle5()
tri_rot = [(k, rot_pts(p, 45, (2, 2))) for k, p in tri]
PUZZLES.append(("큰 세모", tri_rot, rot_pts([(0, 4), (4, 0), (4, 4)], 45, (2, 2))))

# 4. 큰 네모 (7조각): 표준 칠교 정사각형
PUZZLES.append(("큰 네모", standard_square(), [(0, 0), (4, 0), (4, 4), (0, 4)]))

# 5. 집 (7조각): 몸통 = 큰 삼각형 2개(한 변 2√2 정사각형), 지붕 = 3번 큰 세모를 몸통 위에
s = 2 * R2
body = [("Large", [(0, 0), (s, 0), (s, s)]), ("Large", [(0, 0), (s, s), (0, s)])]
# 3번 큰 세모: 빗변이 아래(가로)로 놓인 직각이등변삼각형, 빗변 길이 4√2 → 지붕 밑변
tri_outline = rot_pts([(0, 4), (4, 0), (4, 4)], 45, (2, 2))
minx = min(p[0] for p in tri_outline)
miny = min(p[1] for p in tri_outline)
dx = (s / 2) - (minx + 2 * R2)   # 지붕 가운데를 몸통 가운데에 맞춤
dy = s - miny
roof = [(k, [(x + dx, y + dy) for x, y in p]) for k, p in tri_rot]
house_outline = [(0, 0), (s, 0), (s, s), (s + R2, s), (s / 2, s + 2 * R2), (-R2, s), (0, s)]
PUZZLES.append(("집", body + roof, house_outline))


def verify(name, slots, outline):
    pieces = [fit(k, p) for k, p in slots]
    polys = [place(*pc) for pc in pieces]
    total = sum(area(p) for p in polys)
    assert abs(total - area(outline)) < 1e-6, f"{name}: 넓이 다름 {total} vs {area(outline)}"
    # 촘촘한 점으로 겹침과 빈틈 검사
    xs = [p[0] for p in outline]
    ys = [p[1] for p in outline]
    n = 300
    bad = 0
    for i in range(n):
        for j in range(n):
            pt = (min(xs) - 0.3 + (max(xs) - min(xs) + 0.6) * (i + 0.37) / n,
                  min(ys) - 0.3 + (max(ys) - min(ys) + 0.6) * (j + 0.61) / n)
            cover = sum(inside(pt, p) for p in polys)
            want = 1 if inside(pt, outline) else 0
            if cover != want:
                bad += 1
    assert bad == 0, f"{name}: 겹침/빈틈 점 {bad}개"
    kinds = sorted(k for k, _, _, _ in pieces)
    return pieces, kinds


def main():
    full = sorted(["Large", "Large", "Medium", "Small", "Small", "Square", "Para"])
    out = []
    for name, slots, outline in PUZZLES:
        pieces, kinds = verify(name, slots, outline)
        # 같은 종류 조각이 정해진 개수를 넘지 않는지
        for k in set(kinds):
            assert kinds.count(k) <= full.count(k), f"{name}: {k} 너무 많음"
        # 실루엣 가운데를 원점으로
        xs = [p[0] for _, ps in slots for p in ps]
        ys = [p[1] for _, ps in slots for p in ps]
        ox, oy = (min(xs) + max(xs)) / 2, (min(ys) + max(ys)) / 2
        print(f"OK {name}: {len(pieces)}조각, 크기 {max(xs)-min(xs):.2f} x {max(ys)-min(ys):.2f}칸")
        out.append((name, [(k, cx - ox, cy - oy, r) for k, cx, cy, r in pieces]))

    print("\n// ---- C# (TangramPuzzle.cs) ----")
    for name, pieces in out:
        items = ", ".join(f"new Slot(Kind.{k}, {cx:.4f}f, {cy:.4f}f, {r})" for k, cx, cy, r in pieces)
        print(f'        new Level("{name}", new[] {{ {items} }}),')


if __name__ == "__main__":
    main()
