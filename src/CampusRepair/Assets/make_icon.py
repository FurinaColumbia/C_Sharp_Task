"""生成应用图标 CampusRepair.ico（纯标准库，无第三方依赖）。

图标为强调色圆角方块 + 白色扳手（圆环 + 手柄），输出多个尺寸的 PNG 条目，
以保证任务栏、标题栏与文件资源管理器在不同 DPI 下都清晰。
"""
import math
import os
import struct
import zlib

ACCENT = (15, 108, 189)   # #0F6CBD
WHITE = (255, 255, 255)
SS = 4                    # 超采样倍数，用于抗锯齿


def rounded_rect_sdf(x, y, cx, cy, half, r):
    """圆角矩形有向距离：内部为负。"""
    dx = abs(x - cx) - (half - r)
    dy = abs(y - cy) - (half - r)
    ox, oy = max(dx, 0.0), max(dy, 0.0)
    return math.hypot(ox, oy) + min(max(dx, dy), 0.0) - r


def segment_distance(x, y, ax, ay, bx, by):
    """点到线段的距离。"""
    px, py = x - ax, y - ay
    vx, vy = bx - ax, by - ay
    length_sq = vx * vx + vy * vy
    t = 0.0 if length_sq == 0 else max(0.0, min(1.0, (px * vx + py * vy) / length_sq))
    return math.hypot(px - vx * t, py - vy * t)


def sample(u, v):
    """返回 (r, g, b, a)，u/v 为 0~1 的归一化坐标。"""
    # 圆角方块
    pad = 0.06
    half = 0.5 - pad
    if rounded_rect_sdf(u, v, 0.5, 0.5, half, 0.22) > 0:
        return (0, 0, 0, 0)

    # 扳手：圆环 + 手柄
    ring_cx, ring_cy, ring_r = 0.40, 0.40, 0.20
    thickness = 0.055
    ring = abs(math.hypot(u - ring_cx, v - ring_cy) - ring_r) <= thickness
    handle = segment_distance(u, v, 0.48, 0.48, 0.72, 0.72) <= thickness
    if ring or handle:
        return WHITE + (255,)
    return ACCENT + (255,)


def render(size):
    """按 size 渲染，返回 RGBA 字节串。"""
    rows = []
    for py in range(size):
        row = bytearray()
        for px in range(size):
            acc = [0, 0, 0, 0]
            for sy in range(SS):
                for sx in range(SS):
                    u = (px + (sx + 0.5) / SS) / size
                    v = (py + (sy + 0.5) / SS) / size
                    r, g, b, a = sample(u, v)
                    acc[0] += r * a
                    acc[1] += g * a
                    acc[2] += b * a
                    acc[3] += a
            n = SS * SS
            alpha = acc[3] / n
            if alpha == 0:
                row += bytes((0, 0, 0, 0))
            else:
                row += bytes((
                    int(round(acc[0] / acc[3])),
                    int(round(acc[1] / acc[3])),
                    int(round(acc[2] / acc[3])),
                    int(round(alpha)),
                ))
        rows.append(bytes(row))
    return b"".join(b"\x00" + r for r in rows)


def png(width, height, raw):
    def chunk(tag, data):
        body = tag + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)
    return (b"\x89PNG\r\n\x1a\n"
            + chunk(b"IHDR", ihdr)
            + chunk(b"IDAT", zlib.compress(raw, 9))
            + chunk(b"IEND", b""))


def build_ico(sizes):
    images = [(s, png(s, s, render(s))) for s in sizes]
    header = struct.pack("<HHH", 0, 1, len(images))
    offset = 6 + 16 * len(images)
    directory = b""
    for size, data in images:
        directory += struct.pack(
            "<BBBBHHII",
            size if size < 256 else 0,
            size if size < 256 else 0,
            0, 0, 1, 32, len(data), offset,
        )
        offset += len(data)
    return header + directory + b"".join(data for _, data in images)


def main():
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "CampusRepair.ico")
    data = build_ico([16, 32, 48, 64, 256])
    with open(out, "wb") as handle:
        handle.write(data)
    print(f"wrote {out} ({len(data)} bytes)")


if __name__ == "__main__":
    main()
