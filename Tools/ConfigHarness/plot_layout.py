"""Vẽ preview bố cục 17 đảo (đường mòn, bãi quái, vòng hồi máu, cổng, rương ẩn) từ JSON do harness xuất.

    BH_LAYOUT_JSON=layout.json dotnet run --project Tools/ConfigHarness -c Release -- <jsonDir> 0.1
    python3 Tools/ConfigHarness/plot_layout.py layout.json Tools/ConfigHarness/layout_preview.png [Tools/ConfigHarness/world_preview.png]
"""
import json
import math
import sys

from PIL import Image, ImageDraw, ImageFont

ROLE_COLOR = {
    "Resource": (120, 200, 90), "Swarm": (240, 200, 70), "Bruiser": (240, 140, 60),
    "Ranged": (110, 170, 255), "Tank": (170, 140, 120), "Elite": (220, 80, 220),
}


def main(src, dst):
    data = json.load(open(src, encoding="utf-8"))
    cols, cell = 6, 300
    rows = math.ceil(len(data) / cols)
    img = Image.new("RGB", (cols * cell, rows * cell + 40), (14, 34, 44))
    d = ImageDraw.Draw(img)
    try:
        font = ImageFont.truetype("DejaVuSans.ttf", 13)
    except OSError:
        font = ImageFont.load_default()
    for idx, isl in enumerate(data):
        ox, oy = (idx % cols) * cell, (idx // cols) * cell + 40
        R = isl["radius"]
        k = (cell * 0.45) / (R + 2)
        cx, cy = ox + cell / 2, oy + cell / 2

        def P(p):
            return (cx + p[0] * k, cy - p[1] * k)

        d.ellipse([cx - (R + 1.5) * k, cy - (R + 1.5) * k, cx + (R + 1.5) * k, cy + (R + 1.5) * k], fill=(64, 120, 70))
        d.line([P(p) for p in isl["path"]], fill=(196, 160, 104), width=max(2, int(isl["pathWidth"] * k)))
        for c in isl["camps"]:
            x, y = P(c["center"])
            r = c["radius"] * k
            d.ellipse([x - r, y - r, x + r, y + r], fill=ROLE_COLOR.get(c["role"], (255, 255, 255)), outline=(30, 30, 30))
            d.text((x - 10, y - 6), f'{c["quota"]}', fill=(0, 0, 0), font=font)
        x, y = P(isl["start"])
        r = isl["regenRadius"] * k
        d.ellipse([x - r, y - r, x + r, y + r], fill=(90, 255, 140), outline=(255, 255, 255))
        x, y = P(isl["gate"])
        d.rectangle([x - 6, y - 6, x + 6, y + 6], fill=(230, 50, 50))
        for g in isl.get("guides", []):
            x, y = P(g)
            d.ellipse([x - 2.5, y - 2.5, x + 2.5, y + 2.5], fill=(60, 50, 40))
        for ch in isl["chests"]:
            x, y = P(ch)
            d.rectangle([x - 3, y - 3, x + 3, y + 3], fill=(255, 215, 70))
        d.text((ox + 8, oy + 6), f'{isl["island"]}. {isl["name"]}  R{R:.1f}', fill=(255, 255, 255), font=font)
    d.text((10, 12), "Bãi quái (số = chỉ tiêu):", fill=(255, 255, 255), font=font)
    x = 190
    for name, col in ROLE_COLOR.items():
        d.ellipse([x, 12, x + 14, 26], fill=col)
        d.text((x + 18, 12), name, fill=(255, 255, 255), font=font)
        x += 100
    d.text((x + 10, 12), "xanh lá = Vòng Hồi Máu (xuất phát), đỏ = Cổng Boss, vàng = rương ẩn", fill=(255, 255, 255), font=font)
    img.save(dst)
    print("saved", dst)




BIOME = ["#6DBE45", "#C9955B", "#E8F3FA", "#E3C27A", "#9ED36A", "#F6B6D2", "#E9D59A", "#6E5A8A", "#3B2F2F",
         "#5E6B6E", "#4F5B4A", "#5FA89A", "#7C8590", "#D9C27A", "#4A2A2A", "#1F3A33", "#3A1F2A"]


def world(src, dst):
    """Lục địa: vùng biome (Voronoi có trọng số như WorldMap), quảng trường giữa, kênh nước ở ranh giới, eo đất ở cổng."""
    import numpy as np
    data = json.load(open(src, encoding="utf-8"))
    pad = data[0].get("landPad", 12)
    plaza = data[0].get("plaza")
    ids = [i["island"] for i in data]
    byid = {i["island"]: i for i in data}
    cen = {i["island"]: i["world"] for i in data}
    wt = {i["island"]: i.get("weight", i["radius"]) for i in data}
    if plaza:
        cen[0] = plaza[:2]; wt[0] = plaza[2]
    keys = sorted(cen)
    C = np.array([cen[k] for k in keys], dtype=float)
    Wt = np.array([wt[k] for k in keys], dtype=float)
    minx, maxx = C[:, 0].min() - 90, C[:, 0].max() + 90
    minz, maxz = C[:, 1].min() - 90, C[:, 1].max() + 90
    W = 1500
    k = W / (maxx - minx)
    H = int((maxz - minz) * k)
    xs = minx + (np.arange(W) + 0.5) / k
    zs = maxz - (np.arange(H) + 0.5) / k
    X, Z = np.meshgrid(xs, zs)
    D = np.sqrt((X[None] - C[:, 0, None, None]) ** 2 + (Z[None] - C[:, 1, None, None]) ** 2)
    F = D - Wt[:, None, None]
    order = np.argsort(F, 0)
    r1, r2 = order[0], order[1]
    Fs = np.take_along_axis(F, order[:2], 0)
    ang = np.arctan2(Z[None] - C[:, 1, None, None], X[None] - C[:, 0, None, None])
    kv = np.array(keys, dtype=float)[:, None, None]
    coast = Wt[:, None, None] + pad + 0.6 + 0.9 * np.sin(ang * 3 + kv) + 0.5 * np.sin(ang * 7 + kv * 1.7)
    land = (D - coast).min(0)
    ring = data[0].get("ring") or ids
    poly = np.array([cen[r] for r in ring], dtype=float)
    inside = np.zeros_like(X, dtype=bool)
    for i in range(len(poly)):
        a, b = poly[i], poly[i - 1]
        inside ^= ((a[1] > Z) != (b[1] > Z)) & (X < (b[0] - a[0]) * (Z - a[1]) / (b[1] - a[1] + 1e-9) + a[0])
    land = np.where(inside, np.minimum(land, -24), land)
    # kênh nước ở ranh giới, trừ eo đất ở cổng
    links = set()
    for isl in data:
        for l in isl["links"]:
            links.add((min(isl["island"], l["to"]), max(isl["island"], l["to"])))
    chan = (Fs[1] - Fs[0]) * 0.5 < 2.6
    neck = np.zeros_like(chan)
    for (a, b) in links:
        ia, ib = keys.index(a), keys.index(b)
        A, B = C[ia], C[ib]
        d = (B - A) / np.linalg.norm(B - A)
        lat = np.abs((X - A[0]) * d[1] - (Z - A[1]) * d[0])
        pair = ((r1 == ia) & (r2 == ib)) | ((r1 == ib) & (r2 == ia))
        neck |= pair & (lat < 4.8)
    water = (land > 0) | (chan & ~neck)
    cols = {k2: [int(BIOME[(k2 - 1) % len(BIOME)][j:j + 2], 16) for j in (1, 3, 5)] for k2 in keys if k2 > 0}
    cols[0] = [190, 182, 160]
    pal = np.array([cols[k2] for k2 in keys], dtype=float)
    img = pal[r1]
    img[water] = [20, 70, 105]
    im = Image.fromarray(img.astype("uint8"), "RGB")
    d = ImageDraw.Draw(im)
    try:
        font = ImageFont.truetype("DejaVuSans.ttf", 15)
    except OSError:
        font = ImageFont.load_default()

    def P(x, z):
        return ((x - minx) * k, (maxz - z) * k)

    for isl in data:
        wx, wz = isl["world"]
        for sp in isl["spurs"] + [isl["path"]]:
            d.line([P(wx + p[0], wz + p[1]) for p in sp], fill=(196, 160, 104), width=max(2, int(isl["pathWidth"] * k)))
        for c in isl["camps"]:
            cx, cy = P(wx + c["center"][0], wz + c["center"][1])
            r = c["radius"] * k
            d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=ROLE_COLOR.get(c["role"], (255, 255, 255)), outline=(0, 0, 0))
        for g in isl.get("guides", []):
            bx, by = P(wx + g[0], wz + g[1])
            r = 1.4 * k
            d.ellipse([bx - r, by - r, bx + r, by + r], fill=(70, 60, 50))
        gx, gy = P(wx + isl["gate"][0], wz + isl["gate"][1])
        d.rectangle([gx - 5, gy - 5, gx + 5, gy + 5], fill=(230, 50, 50))
    for (a, b) in links:
        A, B = np.array(cen[a]), np.array(cen[b])
        Dd = np.linalg.norm(B - A)
        u = (Dd + wt[a] - wt[b]) / 2
        g = A + (B - A) / Dd * u
        main = b == a + 1 or (a == 0)
        col = (255, 230, 80) if main else (255, 120, 220)
        x, y = P(*g)
        d.rectangle([x - 7, y - 7, x + 7, y + 7], fill=col, outline=(0, 0, 0))
    for k2 in keys:
        x, y = P(*cen[k2])
        name = "Quảng trường" if k2 == 0 else f'{k2}. {byid[k2]["name"]}'
        d.text((x - 40, y - 8), name, fill=(255, 255, 255), font=font, stroke_width=2, stroke_fill=(0, 0, 0))
    d.text((10, 6), "Vùng biome to dần ra ngoài; nước = biển + kênh ranh giới; vuông vàng = cổng mở khóa chính, hồng = cổng tắt; đỏ = Cổng Boss",
           fill=(255, 255, 255), font=font, stroke_width=2, stroke_fill=(0, 0, 0))
    im.save(dst)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
    if len(sys.argv) > 3:
        world(sys.argv[1], sys.argv[3])
