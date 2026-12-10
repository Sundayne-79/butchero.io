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




def world(src, dst):
    """Bản đồ thế giới: tâm đảo, cầu chính, cầu khép vòng, đường tắt (vẽ cả đường mòn/bãi trong từng đảo)."""
    data = json.load(open(src, encoding="utf-8"))
    xs = [i["world"][0] for i in data]
    zs = [i["world"][1] for i in data]
    pad = 60
    minx, maxx, minz, maxz = min(xs) - pad, max(xs) + pad, min(zs) - pad, max(zs) + pad
    k = 1500 / (maxx - minx)
    W, H = int((maxx - minx) * k), int((maxz - minz) * k) + 30
    img = Image.new("RGB", (W, H), (20, 60, 90))
    d = ImageDraw.Draw(img)
    try:
        font = ImageFont.truetype("DejaVuSans.ttf", 15)
    except OSError:
        font = ImageFont.load_default()

    def P(x, z):
        return ((x - minx) * k, (maxz - z) * k + 30)

    byid = {i["island"]: i for i in data}
    for isl in data:
        for l in isl["links"]:
            o = byid[l["to"]]
            col = (255, 120, 220) if l["shortcut"] else (120, 220, 255) if l["loop"] else (170, 120, 70)
            d.line([P(*isl["world"]), P(*o["world"])], fill=col, width=max(3, int(4.8 * k)))
    for isl in data:
        wx, wz = isl["world"]
        R = isl["radius"]
        x, y = P(wx, wz)
        d.ellipse([x - (R + 2.2) * k, y - (R + 2.2) * k, x + (R + 2.2) * k, y + (R + 2.2) * k], fill=(64, 120, 70))
        for sp in isl["spurs"] + [isl["path"]]:
            d.line([P(wx + p[0], wz + p[1]) for p in sp], fill=(196, 160, 104), width=max(2, int(isl["pathWidth"] * k)))
        for c in isl["camps"]:
            cx, cy = P(wx + c["center"][0], wz + c["center"][1])
            r = c["radius"] * k
            d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=ROLE_COLOR.get(c["role"], (255, 255, 255)))
        sx, sy = P(wx + isl["start"][0], wz + isl["start"][1])
        d.ellipse([sx - 4, sy - 4, sx + 4, sy + 4], fill=(90, 255, 140))
        gx, gy = P(wx + isl["gate"][0], wz + isl["gate"][1])
        d.rectangle([gx - 5, gy - 5, gx + 5, gy + 5], fill=(230, 50, 50))
        d.text((x - 30, y - 8), f'{isl["island"]}. {isl["name"]}', fill=(255, 255, 255), font=font)
    d.text((10, 6), "Nâu = cầu chính (mở khi hạ Gate Boss), xanh = cầu khép vòng, hồng = đường tắt; xanh lá = hồi máu, đỏ = Cổng Boss", fill=(255, 255, 255), font=font)
    img.save(dst)


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
    if len(sys.argv) > 3:
        world(sys.argv[1], sys.argv[3])
