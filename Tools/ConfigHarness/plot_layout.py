"""Vẽ preview bố cục 17 đảo (đường mòn, bãi quái, vòng hồi máu, cổng, rương ẩn) từ JSON do harness xuất.

    BH_LAYOUT_JSON=layout.json dotnet run --project Tools/ConfigHarness -c Release -- <jsonDir> 0.1
    python3 Tools/ConfigHarness/plot_layout.py layout.json Tools/ConfigHarness/layout_preview.png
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


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
