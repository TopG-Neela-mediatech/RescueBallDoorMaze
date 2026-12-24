"""The few scipy.ndimage functions make_game_art.py needs, written with numpy + Pillow only (scipy is not installed here)."""
import numpy as np
from PIL import Image, ImageFilter

def _shift_or(m):
    o = m.copy(); o[1:] |= m[:-1]; o[:-1] |= m[1:]; o[:, 1:] |= m[:, :-1]; o[:, :-1] |= m[:, 1:]; return o
def binary_dilation(m, iterations=1):
    m = m.astype(bool)
    for _ in range(iterations): m = _shift_or(m)
    return m
def binary_erosion(m, iterations=1):
    p = np.pad(~m.astype(bool), 1, constant_values=True)
    return ~binary_dilation(p, iterations)[1:-1, 1:-1]
def binary_opening(m, iterations=1): return binary_dilation(binary_erosion(m, iterations), iterations)
def binary_closing(m, iterations=1):
    p = np.pad(m.astype(bool), iterations + 1)
    q = binary_dilation(p, iterations)
    return binary_erosion(q, iterations)[iterations + 1:-iterations - 1, iterations + 1:-iterations - 1]
def label(m):
    """4-connected labels (two-pass on horizontal runs)."""
    m = m.astype(bool); h, w = m.shape; out = np.zeros((h, w), int); parent = [0]
    def find(a):
        while parent[a] != a: parent[a] = parent[parent[a]]; a = parent[a]
        return a
    prev = []
    for y in range(h):
        r = np.diff(np.concatenate([[0], m[y].astype(int), [0]])); st, en = np.where(r == 1)[0], np.where(r == -1)[0]; cur = []
        for s, e in zip(st, en):
            l = 0
            for ps, pe, pl in prev:
                if ps < e and pe > s:
                    q = find(pl)
                    if l == 0: l = q
                    elif q != l: parent[max(q, l)] = min(q, l); l = min(q, l)
            if l == 0: parent.append(len(parent)); l = len(parent) - 1
            cur.append((s, e, l)); out[y, s:e] = l
        prev = cur
    roots = np.array([find(i) for i in range(len(parent))]); ids = np.unique(roots[1:]) if len(parent) > 1 else []
    remap = np.zeros(len(parent), int)
    for k, r in enumerate(ids): remap[roots == r] = k + 1
    remap[0] = 0
    return remap[out], len(ids)
def sum(m, lab, idx): c = np.bincount(lab.ravel(), weights=m.ravel().astype(float)); return np.array([c[i] for i in idx])
def binary_fill_holes(m):
    lab, n = label(~m.astype(bool)); edge = set(lab[0]) | set(lab[-1]) | set(lab[:, 0]) | set(lab[:, -1]); edge.discard(0)
    return ~np.isin(lab, list(edge))
def gaussian_filter(a, sigma):
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype("uint8")); return np.array(im.filter(ImageFilter.GaussianBlur(sigma))).astype(np.float32) / 255
def spread_rgb(rgb, known, steps=6):
    """Pixels outside `known` take the average colour of their known neighbours, a few pixels outwards."""
    c = np.where(known[..., None], rgb, 0).astype(float); k = known.astype(bool).copy()
    for _ in range(steps):
        acc = np.zeros_like(c); n = np.zeros(k.shape)
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            sk = np.roll(k, (dy, dx), (0, 1)); acc += np.roll(c, (dy, dx), (0, 1)) * sk[..., None]; n += sk
        new = ~k & (n > 0); c[new] = acc[new] / n[new][:, None]; k |= new
    return np.where(k[..., None], c, rgb)
