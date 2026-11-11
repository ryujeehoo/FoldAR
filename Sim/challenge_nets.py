"""챌린저 도형(원기둥, 원뿔, 꼬인 기둥, 뾰족 큐브)의 전개도를 만들고 검사한다.

1. 입체(꼭짓점, 면)를 만든다.
2. 면 인접 그래프에서 신장 트리를 골라 바닥 면 평면으로 펼친다.
3. 펼친 면끼리 겹치지 않는지 검사한다.
4. NetFolder.cs와 같은 방식(경첩 회전)으로 다시 접어서 원래 입체가 되는지 확인한다.
5. 통과한 전개도를 C# 코드(ChallengeNets.cs)로 출력한다.

실행: python Sim/challenge_nets.py Assets/Scripts/ChallengeNets.cs
"""
import math
import random
import sys

import numpy as np


# ---------- 입체 만들기 (면은 바깥에서 볼 때 반시계 방향) ----------

def prism(n, height):
    r = 0.5 / math.sin(math.pi / n)   # 한 변 길이 1
    bottom = [(r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), 0) for i in range(n)]
    top = [(x, y, height) for x, y, _ in bottom]
    verts = bottom + top
    faces = [list(reversed(range(n))), list(range(n, 2 * n))]
    for i in range(n):
        j = (i + 1) % n
        faces.append([i, j, n + j, n + i])
    return np.array(verts, float), faces


def pyramid(n, height):
    r = 0.5 / math.sin(math.pi / n)
    verts = [(r * math.cos(2 * math.pi * i / n), r * math.sin(2 * math.pi * i / n), 0) for i in range(n)] + [(0, 0, height)]
    faces = [list(reversed(range(n)))]
    for i in range(n):
        faces.append([i, (i + 1) % n, n])
    return np.array(verts, float), faces


def antiprism(n):
    r = 0.5 / math.sin(math.pi / n)
    # 정삼각형 옆면이 되는 높이
    a = 2 * math.pi / n
    d2 = (r * math.cos(a / 2) - r) ** 2 + (r * math.sin(a / 2)) ** 2
    h = math.sqrt(1 - d2)
    bottom = [(r * math.cos(a * i), r * math.sin(a * i), 0) for i in range(n)]
    top = [(r * math.cos(a * i + a / 2), r * math.sin(a * i + a / 2), h) for i in range(n)]
    verts = bottom + top
    faces = [list(reversed(range(n))), list(range(n, 2 * n))]
    for i in range(n):
        j = (i + 1) % n
        faces.append([i, j, n + i])
        faces.append([j, n + j, n + i])
    return np.array(verts, float), faces


def spiky_cube(spike):
    # 한 변 1인 정육면체의 각 면 가운데에 높이 spike인 사각뿔을 붙인 입체 (삼각형 24개)
    corners = [(x, y, z) for x in (0, 1) for y in (0, 1) for z in (0, 1)]
    verts = list(corners)
    faces = []
    cube_faces = [
        ([0, 2, 6, 4], (0.5, 0.5, -spike)),          # z=0
        ([1, 5, 7, 3], (0.5, 0.5, 1 + spike)),       # z=1
        ([0, 4, 5, 1], (0.5, -spike, 0.5)),          # y=0
        ([2, 3, 7, 6], (0.5, 1 + spike, 0.5)),       # y=1
        ([0, 1, 3, 2], (-spike, 0.5, 0.5)),          # x=0
        ([4, 6, 7, 5], (1 + spike, 0.5, 0.5)),       # x=1
    ]
    for quad, apex in cube_faces:
        verts.append(apex)
        k = len(verts) - 1
        for i in range(4):
            faces.append([quad[i], quad[(i + 1) % 4], k])
    verts = np.array(verts, float)
    # 바깥에서 볼 때 반시계가 되도록 방향 맞추기
    center = verts[:8].mean(axis=0)
    for f in faces:
        p = verts[f]
        nrm = np.cross(p[1] - p[0], p[2] - p[0])
        if np.dot(nrm, p.mean(axis=0) - center) < 0:
            f.reverse()
    return verts, faces


# ---------- 기하 도우미 ----------

def normal(verts, face):
    p = verts[face]
    n = np.cross(p[1] - p[0], p[2] - p[0])
    return n / np.linalg.norm(n)


def edges_of(face):
    return [(face[i], face[(i + 1) % len(face)]) for i in range(len(face))]


def adjacency(faces):
    owner = {}
    for fi, f in enumerate(faces):
        for a, b in edges_of(f):
            owner[(a, b)] = fi
    adj = {i: [] for i in range(len(faces))}
    for fi, f in enumerate(faces):
        for a, b in edges_of(f):
            fj = owner[(b, a)]
            adj[fi].append((fj, (a, b)))
    return adj


def fold_angle(verts, faces, fi, fj, edge):
    """접는 각도 = 180 - 이면각. 오목한 모서리는 음수(아래로 접힘)."""
    n1, n2 = normal(verts, faces[fi]), normal(verts, faces[fj])
    theta = math.degrees(math.acos(max(-1.0, min(1.0, float(np.dot(n1, n2))))))
    other = [v for v in faces[fj] if v not in edge][0]
    convex = np.dot(verts[other] - verts[edge[0]], n1) < 0
    return theta if convex else -theta


# ---------- 펼치기 ----------

def unfold_tree(verts, faces, root, children):
    """신장 트리를 바닥 면 평면에 펼친다. 반환: 면 -> [(x, y)] (면 꼭짓점 순서)."""
    n_root = normal(verts, faces[root])
    origin = verts[faces[root][0]]
    e1 = verts[faces[root][1]] - origin
    e1 /= np.linalg.norm(e1)
    e2 = np.cross(n_root, e1)

    # 각 면의 강체 변환(3D 원래 위치 -> 펼친 위치)을 4x4로 누적
    transforms = {root: np.eye(4)}

    def rot_matrix(a, axis, deg):
        axis = axis / np.linalg.norm(axis)
        t = math.radians(deg)
        k = np.array([[0, -axis[2], axis[1]], [axis[2], 0, -axis[0]], [-axis[1], axis[0], 0]])
        r = np.eye(3) + math.sin(t) * k + (1 - math.cos(t)) * k @ k
        m = np.eye(4)
        m[:3, :3] = r
        m[:3, 3] = a - r @ a
        return m

    stack = [root]
    while stack:
        p = stack.pop()
        for c, edge in children.get(p, []):
            a, b = verts[edge[0]], verts[edge[1]]
            n_c, n_p = normal(verts, faces[c]), normal(verts, faces[p])
            axis = (b - a) / np.linalg.norm(b - a)
            ang = math.degrees(math.atan2(np.dot(np.cross(n_c, n_p), axis), np.dot(n_c, n_p)))
            transforms[c] = transforms[p] @ rot_matrix(a, axis, ang)
            stack.append(c)

    flat = {}
    for fi, m in transforms.items():
        pts = []
        for v in faces[fi]:
            q = (m @ np.append(verts[v], 1))[:3] - origin
            pts.append((float(np.dot(q, e1)), float(np.dot(q, e2))))
        flat[fi] = pts
    return flat


# ---------- 겹침 검사 ----------

def shrink(poly, k=0.02):
    c = np.mean(poly, axis=0)
    return [tuple(np.array(p) + (c - np.array(p)) * k) for p in poly]


def convex_overlap(p, q):
    for poly in (p, q):
        for i in range(len(poly)):
            a, b = np.array(poly[i]), np.array(poly[(i + 1) % len(poly)])
            n = np.array([b[1] - a[1], a[0] - b[0]])
            pa = [np.dot(n, x) for x in p]
            qa = [np.dot(n, x) for x in q]
            if max(pa) <= min(qa) + 1e-9 or max(qa) <= min(pa) + 1e-9:
                return False
    return True


def flat_ok(flat):
    keys = list(flat)
    polys = {k: shrink(flat[k]) for k in keys}
    for i in range(len(keys)):
        for j in range(i + 1, len(keys)):
            if convex_overlap(polys[keys[i]], polys[keys[j]]):
                return False
    return True


# ---------- NetFolder.cs와 같은 방식으로 다시 접어 보기 ----------

def to3(p):
    return np.array([p[0], 0.0, p[1]])


def angle_axis(deg, axis):
    axis = axis / np.linalg.norm(axis)
    t = math.radians(deg)
    k = np.array([[0, -axis[2], axis[1]], [axis[2], 0, -axis[0]], [-axis[1], axis[0], 0]])
    return np.eye(3) + math.sin(t) * k + (1 - math.cos(t)) * k @ k


def refold(net):
    """net: [(verts2d, parent, hingeA, hingeB, fold)] -> 접은 뒤 각 면 꼭짓점의 3D 위치."""
    world = []
    for verts2d, parent, ha, hb, fold in net:
        if parent < 0:
            world.append((np.eye(3), np.zeros(3)))
            continue
        axis = to3(hb) - to3(ha)
        axis /= np.linalg.norm(axis)
        center = np.mean([to3(v) for v in verts2d], axis=0)
        if (angle_axis(90, axis) @ (center - to3(ha)))[1] < 0:
            axis = -axis
        r = angle_axis(fold, axis)
        pr, pt = world[parent]
        # x_parent = r @ (x - ha) + ha
        local_r = r
        local_t = to3(ha) - r @ to3(ha)
        world.append((pr @ local_r, pr @ local_t + pt))
    out = []
    for (verts2d, *_), (r, t) in zip(net, world):
        out.append([r @ to3(v) + t for v in verts2d])
    return out


def check_refold(net, n_verts):
    pts = [p for face in refold(net) for p in face]
    unique = []
    for p in pts:
        if not any(np.linalg.norm(p - u) < 1e-4 for u in unique):
            unique.append(p)
    lowest = min(p[1] for p in pts)
    return len(unique) == n_verts, lowest


# ---------- 전개도 찾기 ----------

def build_net(verts, faces, root, children, order):
    flat = unfold_tree(verts, faces, root, children)
    index = {f: i for i, f in enumerate(order)}
    parent = {}
    for p, cs in children.items():
        for c, edge in cs:
            parent[c] = (p, edge)
    net = []
    for f in order:
        pts = flat[f]
        if f == root:
            net.append((pts, -1, None, None, 0.0))
            continue
        p, edge = parent[f]
        fa = faces[f]
        ha = pts[fa.index(edge[0])]
        hb = pts[fa.index(edge[1])]
        net.append((pts, index[p], ha, hb, fold_angle(verts, faces, p, f, edge)))
    return net, flat


def bfs_tree(faces, adj, root, rng=None):
    children, order, seen, queue = {}, [root], {root}, [root]
    while queue:
        p = queue.pop(0) if rng is None else queue.pop(rng.randrange(len(queue)))
        nbrs = list(adj[p])
        if rng is not None:
            rng.shuffle(nbrs)
        for c, edge in nbrs:
            if c in seen:
                continue
            seen.add(c)
            order.append(c)
            children.setdefault(p, []).append((c, edge))
            queue.append(c)
    return children, order


def extent(flat):
    xs = [x for pts in flat.values() for x, _ in pts]
    ys = [y for pts in flat.values() for _, y in pts]
    return max(max(xs) - min(xs), max(ys) - min(ys))


def find_net(verts, faces, root, tries=0, seed=1):
    adj = adjacency(faces)
    if tries == 0:
        children, order = bfs_tree(faces, adj, root)
        net, flat = build_net(verts, faces, root, children, order)
        assert flat_ok(flat), 'BFS net overlaps'
        return net, flat
    rng = random.Random(seed)
    best = None
    for _ in range(tries):
        children, order = bfs_tree(faces, adj, root, rng)
        net, flat = build_net(verts, faces, root, children, order)
        if not flat_ok(flat):
            continue
        ok, lowest = check_refold(net, len(verts))
        if not ok:
            continue
        score = extent(flat) - 0.5 * lowest  # 작고, 책상 아래로 덜 내려가는 것
        if best is None or score < best[0]:
            best = (score, net, flat)
    assert best is not None, 'no net found'
    return best[1], best[2]


# ---------- C# 출력 ----------

def cs_vec(p):
    return f'new Vector2({p[0]:.4f}f, {p[1]:.4f}f)'


def emit(name, answer, net):
    lines = [f'    public static NetDef {name}()', '    {',
             f'        NetDef net = new NetDef {{ answer = {answer}, level = 5 }};']
    for i, (pts, parent, ha, hb, fold) in enumerate(net):
        arr = ', '.join(cs_vec(p) for p in pts)
        if parent < 0:
            lines.append(f'        NetBuilder.AddRoot(net, new[] {{ {arr} }});')
        else:
            lines.append(f'        NetBuilder.AddFace(net, {parent}, new[] {{ {arr} }}, {cs_vec(ha)}, {cs_vec(hb)}, {fold:.2f}f);')
    lines += ['        return net;', '    }', '']
    return lines


def main():
    shapes = []
    v, f = prism(12, 2.2)
    shapes.append(('Cylinder', 'NetLibrary.Cylinder', v, f, 0, 0))
    v, f = pyramid(12, 3.2)
    shapes.append(('Cone', 'NetLibrary.Cone', v, f, 0, 0))
    v, f = antiprism(4)
    shapes.append(('TwistedPrism', 'NetLibrary.TwistedPrism', v, f, 0, 0))
    v, f = spiky_cube(0.7)
    shapes.append(('SpikyCube', 'NetLibrary.SpikyCube', v, f, 0, 3000))

    out = ['using UnityEngine;', '',
           '// 챌린저 단계 전개도 (Sim/challenge_nets.py로 만들고 다시 접어 검사한 좌표)',
           '// 원기둥·원뿔은 둥근 면을 12조각으로 나눠서 근사', 'public static class ChallengeNets', '{']
    for name, answer, v, f, root, tries in shapes:
        net, flat = find_net(v, f, root, tries)
        ok, lowest = check_refold(net, len(v))
        assert ok, name + ' does not refold'
        print(f'{name}: faces {len(net)}, extent {extent(flat):.2f}, lowest {lowest:.2f}', file=sys.stderr)
        out += emit(name, answer, net)
    out[-1:] = ['}']
    with open(sys.argv[1], 'w', encoding='utf-8') as f:
        f.write('\n'.join(out) + '\n')


if __name__ == '__main__':
    main()
