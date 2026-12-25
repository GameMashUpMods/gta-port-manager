"""raster() of scalp_shade.py, all triangles at once instead of one after another"""
import numpy as np

def raster(X, Y, Z, U, T, zb, hit, mask):
    """mask None: nearest surface and its uv; else hit = True where a card that stops light lies before zb"""
    H, W = zb.shape
    d = (X[T[:, 1]] - X[T[:, 0]]) * (Y[T[:, 2]] - Y[T[:, 0]]) - (X[T[:, 2]] - X[T[:, 0]]) * (Y[T[:, 1]] - Y[T[:, 0]]); T, d = T[abs(d) >= 1e-9], d[abs(d) >= 1e-9]
    lo = lambda v: np.maximum(np.ceil(v[T].min(1) - .5), 0).astype(int); hi = lambda v, n: np.minimum(np.floor(v[T].max(1) - .5), n - 1).astype(int)
    x0, y0 = lo(X), lo(Y); w, h = np.maximum(hi(X, W) - x0 + 1, 0), np.maximum(hi(Y, H) - y0 + 1, 0); n = w * h
    k = np.repeat(np.arange(len(T)), n); o = np.arange(n.sum()) - np.repeat(np.cumsum(n) - n, n); x, y = x0[k] + o % np.maximum(w[k], 1), y0[k] + o // np.maximum(w[k], 1); a, b, c = T[k].T; d = d[k]
    p, r = x + .5 - X[a], y + .5 - Y[a]; i = (p * (Y[c] - Y[a]) - (X[c] - X[a]) * r) / d; j = ((X[b] - X[a]) * r - p * (Y[b] - Y[a])) / d
    s = (i >= 0) & (j >= 0) & (i + j <= 1); a, b, c, i, j, x, y = (v[s] for v in (a, b, c, i, j, x, y))
    z = Z[a] + (Z[b] - Z[a]) * i + (Z[c] - Z[a]) * j; s = z < zb[y, x]; a, b, c, i, j, x, y, z = (v[s] for v in (a, b, c, i, j, x, y, z))
    u = U[a] + (U[b] - U[a]) * i[:, None] + (U[c] - U[a]) * j[:, None]
    if mask is None:
        s = np.lexsort((-np.arange(len(z)), -z)); y, x = y[s], x[s]; zb[y, x] = z[s]; hit[y, x, :2] = u[s]   # the nearest is written last
    else:
        s = mask[(u[:, 1] % 1 * mask.shape[0]).astype(int) % mask.shape[0], (u[:, 0] % 1 * mask.shape[1]).astype(int) % mask.shape[1]]; hit[y[s], x[s], 2] = 1
