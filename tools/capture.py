"""屏幕截图工具（纯标准库，ctypes 调用 GDI）。用于验证 WPF 界面实际渲染效果。

用法: python capture.py <输出.png> [窗口标题关键字] [宽] [高]
"""
import ctypes
from ctypes import wintypes
import struct
import time
import sys
import zlib

user32 = ctypes.windll.user32
gdi32 = ctypes.windll.gdi32
dwmapi = ctypes.windll.dwmapi

# 使用物理像素坐标，避免高 DPI 下截图区域错位。
user32.SetProcessDPIAware()

SRCCOPY = 0x00CC0020
DIB_RGB_COLORS = 0


class BITMAPINFOHEADER(ctypes.Structure):
    _fields_ = [
        ("biSize", wintypes.DWORD),
        ("biWidth", wintypes.LONG),
        ("biHeight", wintypes.LONG),
        ("biPlanes", wintypes.WORD),
        ("biBitCount", wintypes.WORD),
        ("biCompression", wintypes.DWORD),
        ("biSizeImage", wintypes.DWORD),
        ("biXPelsPerMeter", wintypes.LONG),
        ("biYPelsPerMeter", wintypes.LONG),
        ("biClrUsed", wintypes.DWORD),
        ("biClrImportant", wintypes.DWORD),
    ]


class BITMAPINFO(ctypes.Structure):
    _fields_ = [("bmiHeader", BITMAPINFOHEADER), ("bmiColors", wintypes.DWORD * 3)]


def find_window(title_keyword):
    """按标题查找窗口；优先精确匹配，避免命中其他包含该关键字的窗口。
    返回 (hwnd, left, top, right, bottom)。"""
    exact = []
    partial = []

    @ctypes.WINFUNCTYPE(wintypes.BOOL, wintypes.HWND, wintypes.LPARAM)
    def callback(hwnd, _):
        if user32.IsWindowVisible(hwnd):
            length = user32.GetWindowTextLengthW(hwnd)
            if length > 0:
                buffer = ctypes.create_unicode_buffer(length + 1)
                user32.GetWindowTextW(hwnd, buffer, length + 1)
                title = buffer.value
                if title == title_keyword or title_keyword in title:
                    rect = wintypes.RECT()
                    # DWM 扩展边框给出真实可见边界
                    if dwmapi.DwmGetWindowAttribute(
                        hwnd, 9, ctypes.byref(rect), ctypes.sizeof(rect)
                    ) == 0:
                        box = (hwnd, rect.left, rect.top, rect.right, rect.bottom)
                    else:
                        user32.GetWindowRect(hwnd, ctypes.byref(rect))
                        box = (hwnd, rect.left, rect.top, rect.right, rect.bottom)
                    (exact if title == title_keyword else partial).append(box)
        return True

    user32.EnumWindows(callback, 0)
    if exact:
        return exact[0]
    return partial[0] if partial else None


def capture(left, top, width, height):
    hdc = user32.GetDC(0)
    mem_dc = gdi32.CreateCompatibleDC(hdc)
    bitmap = gdi32.CreateCompatibleBitmap(hdc, width, height)
    gdi32.SelectObject(mem_dc, bitmap)
    gdi32.BitBlt(mem_dc, 0, 0, width, height, hdc, left, top, SRCCOPY)

    info = BITMAPINFO()
    info.bmiHeader.biSize = ctypes.sizeof(BITMAPINFOHEADER)
    info.bmiHeader.biWidth = width
    info.bmiHeader.biHeight = -height  # 自上而下
    info.bmiHeader.biPlanes = 1
    info.bmiHeader.biBitCount = 32
    info.bmiHeader.biCompression = 0

    buffer = ctypes.create_string_buffer(width * height * 4)
    gdi32.GetDIBits(mem_dc, bitmap, 0, height, buffer, ctypes.byref(info), DIB_RGB_COLORS)

    gdi32.DeleteObject(bitmap)
    gdi32.DeleteDC(mem_dc)
    user32.ReleaseDC(0, hdc)
    return buffer.raw


DIGITS = {
    "0": ["111", "101", "101", "101", "111"],
    "1": ["010", "110", "010", "010", "111"],
    "2": ["111", "001", "111", "100", "111"],
    "3": ["111", "001", "111", "001", "111"],
    "4": ["101", "101", "111", "001", "001"],
    "5": ["111", "100", "111", "001", "111"],
    "6": ["111", "100", "111", "101", "111"],
    "7": ["111", "001", "001", "001", "001"],
    "8": ["111", "101", "111", "101", "111"],
    "9": ["111", "101", "111", "001", "111"],
}


def draw_grid(width, height, raw, step=100):
    """在像素数据上叠加带刻度数字的网格，便于读取控件的精确坐标。"""
    stride = width * 4
    data = bytearray(raw)

    def put(x, y, color):
        if 0 <= x < width and 0 <= y < height:
            index = (y * width + x) * 4
            data[index] = color[2]
            data[index + 1] = color[1]
            data[index + 2] = color[0]
            data[index + 3] = 255

    def text(x, y, value, color):
        cursor = x
        for char in str(value):
            glyph = DIGITS.get(char)
            if glyph:
                for gy, row in enumerate(glyph):
                    for gx, bit in enumerate(row):
                        if bit == "1":
                            for sy in range(2):
                                for sx in range(2):
                                    put(cursor + gx * 2 + sx, y + gy * 2 + sy, color)
            cursor += 8

    for x in range(0, width, step):
        major = x % 500 == 0
        for y in range(height):
            if major or y % 4 < 2:
                put(x, y, (255, 0, 255) if major else (0, 200, 255))
        text(x + 3, 3, x, (255, 255, 0))
    for y in range(0, height, step):
        major = y % 500 == 0
        for x in range(width):
            if major or x % 4 < 2:
                put(x, y, (255, 0, 255) if major else (0, 200, 255))
        text(3, y + 3, y, (255, 255, 0))

    return bytes(data)


def to_png(width, height, raw):
    rows = bytearray()
    stride = width * 4
    for y in range(height):
        row = raw[y * stride:(y + 1) * stride]
        rgba = bytearray(stride)
        rgba[0::4] = row[2::4]  # B -> R
        rgba[1::4] = row[1::4]
        rgba[2::4] = row[0::4]  # R -> B
        rgba[3::4] = b"\xff" * width
        rows += b"\x00" + bytes(rgba)

    def chunk(tag, data):
        body = tag + data
        return struct.pack(">I", len(data)) + body + struct.pack(">I", zlib.crc32(body) & 0xFFFFFFFF)

    ihdr = struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)
    return (b"\x89PNG\r\n\x1a\n"
            + chunk(b"IHDR", ihdr)
            + chunk(b"IDAT", zlib.compress(bytes(rows), 6))
            + chunk(b"IEND", b""))


def main():
    out = sys.argv[1]
    keyword = sys.argv[2] if len(sys.argv) > 2 else None
    window = find_window(keyword) if keyword else None
    if window is None:
        left, top = 0, 0
        width = user32.GetSystemMetrics(0)
        height = user32.GetSystemMetrics(1)
    else:
        hwnd, left, top, right, bottom = window
        # 置前后再截图，避免被其他窗口遮挡。
        user32.ShowWindow(hwnd, 9)
        user32.SetForegroundWindow(hwnd)
        time.sleep(0.6)
        width, height = right - left, bottom - top

    if len(sys.argv) > 4:
        width, height = int(sys.argv[3]), int(sys.argv[4])

    raw = capture(left, top, width, height)
    if "--grid" in sys.argv:
        raw = draw_grid(width, height, raw)
    with open(out, "wb") as handle:
        handle.write(to_png(width, height, raw))
    print(f"captured {width}x{height} at ({left},{top}) -> {out}")


if __name__ == "__main__":
    main()
