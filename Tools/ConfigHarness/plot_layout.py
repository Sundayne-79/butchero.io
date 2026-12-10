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
    """Lục địa: tô màu từng vùng biome (Voronoi có trọng số như WorldMap), ranh giới, cổng, biển ở rìa."""
    import numpy as np
    data = json.load(open(src, encoding="utf-8"))
    pad = data[0].get("landPad", 12)
    ids = [i["island"] for i in data]
    byid0 = {i["island"]: i for i in data}
    C = np.array([i["world"] for i in data], dtype=float)
    R = np.array([i.get("weight", i["radius"]) for i in data], dtype=float)
    minx, maxx = C[:, 0].min() - 80, C[:, 0].max() + 80
    minz, maxz = C[:, 1].min() - 80, C[:, 1].max() + 80
    W = 1500
    k = W / (maxx - minx)
    H = int((maxz - minz) * k)
    xs = minx + (np.arange(W) + 0.5) / k
    zs = maxz - (np.arange(H) + 0.5) / k
    X, Z = np.meshgrid(xs, zs)
    D = np.sqrt((X[None] - C[:, 0, None, None]) ** 2 + (Z[None] - C[:, 1, None, None]) ** 2)
    F = D - R[:, None, None]
    reg = F.argmin(0)
    Fs = np.sort(F, 0)
    ang = np.arctan2(Z[None] - C[:, 1, None, None], X[None] - C[:, 0, None, None])
    idv = np.array(ids, dtype=float)[:, None, None]
    coast = R[:, None, None] + pad + 0.6 + 0.9 * np.sin(ang * 3 + idv) + 0.5 * np.sin(ang * 7 + idv * 1.7)
    land = (D - coast).min(0)
    # lõi trong vành ngoài
    ring = data[0].get("ring") or ids
    poly = np.array([byid0[k]["world"] for k in ring], dtype=float)
    inside = np.zeros_like(X, dtype=bool)
    n = len(poly)
    for i in range(n):
        a, b = poly[i], poly[i - 1]
        cond = ((a[1] > Z) != (b[1] > Z)) & (X < (b[0] - a[0]) * (Z - a[1]) / (b[1] - a[1] + 1e-9) + a[0])
        inside ^= cond
    land = np.where(inside, np.minimum(land, -24), land)
    cols = np.array([[int(h[1:3], 16), int(h[3:5], 16), int(h[5:7], 16)] for h in BIOME], dtype=float)
    img = cols[np.array([ids.index(i) for i in ids])][reg]
    border = (Fs[1] - Fs[0]) < 0.9
    img[border] = [40, 30, 25]
    img[land > 0] = [20, 70, 105]
    im = Image.fromarray(img.astype("uint8"), "RGB")
    d = ImageDraw.Draw(im)
    try:
        font = ImageFont.truetype("DejaVuSans.ttf", 15)
    except OSError:
        font = ImageFont.load_default()

    def P(x, z):
        return ((x - minx) * k, (maxz - z) * k)

    byid = {i["island"]: i for i in data}
    for isl in data:
        wx, wz = isl["world"]
        for sp in isl["spurs"] + [isl["path"]]:
            d.line([P(wx + p[0], wz + p[1]) for p in sp], fill=(196, 160, 104), width=max(2, int(isl["pathWidth"] * k)))
        for c in isl["camps"]:
            cx, cy = P(wx + c["center"][0], wz + c["center"][1])
            r = c["radius"] * k
            d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=ROLE_COLOR.get(c["role"], (255, 255, 255)), outline=(0, 0, 0))
        for l in isl["links"]:
            o = byid[l["to"]]
            ax, az = isl["world"]; bx, bz = o["world"]
            Dd = math.hypot(bx - ax, bz - az)
            u = (Dd + isl.get("weight", isl["radius"]) - o.get("weight", o["radius"])) / 2
            gx, gy = P(ax + (bx - ax) / Dd * u, az + (bz - az) / Dd * u)
            col = (255, 120, 220) if l["shortcut"] else (120, 220, 255) if l["loop"] else (255, 230, 80)
            d.rectangle([gx - 7, gy - 7, gx + 7, gy + 7], fill=col, outline=(0, 0, 0))
        x, y = P(wx, wz)
        d.text((x - 40, y - 8), f'{isl["island"]}. {isl["name"]}', fill=(255, 255, 255), font=font, stroke_width=2, stroke_fill=(0, 0, 0))
    d.text((10, 6), "Vùng biome (màu đất), viền nâu = tường ranh giới; vuông vàng = cổng chính, xanh = cổng khép vòng, hồng = đường tắt",
           fill=(255, 255, 255), font=font, stroke_width=2, stroke_fill=(0, 0, 0))
    im.save(dst)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
    if len(sys.argv) > 3:
        world(sys.argv[1], sys.argv[3])
