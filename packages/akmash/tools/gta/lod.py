"""Lower-detail copies of skinned parts, for build_thugs.py. usage: lod.py <in.npz> <out.npz>
Edge collapse by quadric error (Garland and Heckbert 1997). A point only ever moves onto one of its neighbours, so what is left are points of the original, each with its own normal, picture place and weights.
Points that share a place move together; along a seam of the picture they stay on the seam, as long as the wanted size can be reached that way."""
import heapq, sys
import numpy as np

def simplify(P, UV, T, counts):
    """P places, UV picture places, T triangles -> for every count in counts, large to small, the triangles that are left, as numbers of the same points"""
    at, weld = np.unique(P.round(5), axis=0, return_inverse=True); weld = weld.ravel(); F = weld[T]
    ok = (F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2]); _, one = np.unique(np.sort(F, 1), axis=0, return_index=True); ok &= np.isin(np.arange(len(F)), one); T = T[ok]; F = F[ok]
    X = at[F].astype(float); n = np.cross(X[:, 1] - X[:, 0], X[:, 2] - X[:, 0]); area = np.linalg.norm(n, axis=1); n /= np.maximum(area, 1e-20)[:, None]
    Q = np.zeros((len(at), 4, 4)); pl = np.column_stack([n, -(n * X[:, 0]).sum(1)]); K = pl[:, :, None] * pl[:, None, :] * area[:, None, None] / 2
    for i in range(3): np.add.at(Q, F[:, i], K)
    seen = {}
    for f in range(len(F)):
        for i in range(3): seen.setdefault(tuple(sorted((F[f, i], F[f, (i + 1) % 3]))), []).append(f)
    rim = np.zeros(len(at), bool)
    for (a, b), fs in seen.items():
        if len(fs) == 1:  # an open edge: a wall on it keeps it in place
            e = at[b] - at[a]; w = np.cross(e, n[fs[0]]); l = np.linalg.norm(w)
            if l > 1e-12: w = np.append(w / l, -(w / l) @ at[a]); k = np.outer(w, w) * (e @ e) * 5; Q[a] += k; Q[b] += k
            rim[a] = rim[b] = True
    pos = [tuple(p) for p in at.tolist()]; iu = np.triu_indices(4); Q = [q[iu].tolist() for q in Q]; T = T.tolist(); weld = weld.tolist(); uv = UV.tolist()
    faces = [set() for _ in pos]; live = len(T); stamp = [0] * len(pos)
    for i, t in enumerate(T):
        for v in t: faces[weld[v]].add(i)
    def cost(a, b):
        q, r = Q[a], Q[b]; x, y, z = pos[b]; c = [i + j for i, j in zip(q, r)]
        return c[0]*x*x + 2*c[1]*x*y + 2*c[2]*x*z + 2*c[3]*x + c[4]*y*y + 2*c[5]*y*z + 2*c[6]*y + c[7]*z*z + 2*c[8]*z + c[9]
    def cross(p, q, r): u = [q[i] - p[i] for i in range(3)]; v = [r[i] - p[i] for i in range(3)]; return u[1]*v[2] - u[2]*v[1], u[2]*v[0] - u[0]*v[2], u[0]*v[1] - u[1]*v[0]
    around = lambda a: {weld[v] for f in faces[a] for v in T[f]} - {a}
    heap = []
    def push(a, b): heapq.heappush(heap, (cost(a, b), a, b, stamp[a], stamp[b]))
    def fill():
        heap.clear()
        for a in range(len(pos)):
            for b in around(a): push(a, b)
    def collapse(a, b, strict):
        both = faces[a] & faces[b]
        if not both or len(around(a) & around(b)) != len(both) or len(both) > 2 or rim[a] and len(both) != 1: return False
        to = {}
        for f in both: t = T[f]; to[next(v for v in t if weld[v] == a)] = next(v for v in t if weld[v] == b)
        new = {}; there = {v for f in faces[b] for v in T[f] if weld[v] == b}
        for f in faces[a] - both:
            t = list(T[f]); i = next(i for i in range(3) if weld[t[i]] == a); v = t[i]
            if v not in to:
                same = [w for w in to if uv[w] == uv[v]]
                if same: to[v] = to[same[0]]
                elif strict: return False
                else: to[v] = min(there, key=lambda w: (uv[w][0] - uv[v][0]) ** 2 + (uv[w][1] - uv[v][1]) ** 2)
            p = [pos[weld[x]] for x in t]; o = cross(*p); p[i] = pos[b]; m = cross(*p); d = sum(x * y for x, y in zip(o, m)); lo, lm = sum(x * x for x in o), sum(x * x for x in m)
            if lm < 1e-18 or d <= 0 or d * d < .04 * lo * lm: return False  # it would turn over, or shrink to a line
            t[i] = to[v]; new[f] = t
        for f in both:
            for v in T[f]: faces[weld[v]].discard(f)
            T[f] = None
        for f, t in new.items(): T[f] = t; faces[b].add(f)
        faces[a] = set(); Q[b] = [i + j for i, j in zip(Q[a], Q[b])]; stamp[a] += 1; stamp[b] += 1
        for c in around(b): push(b, c); push(c, b)
        return len(both)
    out = []; strict = True; fill()
    for want in counts:
        while live > want:
            if not heap:
                if not strict: break
                strict = False; fill(); continue
            _, a, b, sa, sb = heapq.heappop(heap)
            if stamp[a] == sa and stamp[b] == sb: live -= collapse(a, b, strict)
        out.append(np.array([t for t in T if t], dtype=np.int64))
    return out

def main(src, dst):
    Z = np.load(src); out = {}
    for k in Z['names']:
        d = {f: Z[f'{k}_{f}'] for f in ('P', 'N', 'UV', 'bones', 'wts')}; T = Z[f'{k}_tris']
        for i, t in enumerate(simplify(d['P'], d['UV'], T, [round(len(T) * r) for r in Z['ratios']])):
            use, t = np.unique(t, return_inverse=True); out.update({f'{k}_{i}_{f}': v[use] for f, v in d.items()}); out[f'{k}_{i}_tris'] = t.reshape(-1, 3)
    np.savez(dst, **out)

def selftest():
    g = np.linspace(0, 1, 21); x, y = np.meshgrid(g, g); P = np.column_stack([x.ravel(), y.ravel(), np.zeros(441)]); i = np.arange(441).reshape(21, 21); a, b, c, d = (q.ravel() for q in (i[:-1, :-1], i[:-1, 1:], i[1:, 1:], i[1:, :-1]))
    T = np.concatenate([np.column_stack([a, b, c]), np.column_stack([a, c, d])]); t, = simplify(P, P[:, :2], T, [40]); X = P[t]; s = np.cross(X[:, 1] - X[:, 0], X[:, 2] - X[:, 0])[:, 2] / 2
    assert len(t) <= 40 and (s > 0).all() and abs(s.sum() - 1) < 1e-9, (len(t), s.sum()); print('lod.py: ok')  # a flat sheet keeps its outline, its area and its side
if __name__ == '__main__': selftest() if sys.argv[1:] == ['selftest'] else main(*sys.argv[1:])
