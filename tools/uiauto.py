"""界面自动化小工具（纯标准库，ctypes 调用 Win32）。用于验证 WPF 客户端的交互流程。

用法示例:
    python uiauto.py click 500 300
    python uiauto.py keys ctrl+f
"""
import ctypes
from ctypes import wintypes
import sys
import time

user32 = ctypes.windll.user32
dwmapi = ctypes.windll.dwmapi

# 使用物理像素坐标，避免高 DPI 下点击位置偏移。
user32.SetProcessDPIAware()

MOUSEEVENTF_MOVE = 0x0001
MOUSEEVENTF_LEFTDOWN = 0x0002
MOUSEEVENTF_LEFTUP = 0x0004
MOUSEEVENTF_ABSOLUTE = 0x8000
KEYEVENTF_KEYUP = 0x0002

ULONG_PTR = ctypes.c_ulonglong if ctypes.sizeof(ctypes.c_void_p) == 8 else ctypes.c_ulong


class MOUSEINPUT(ctypes.Structure):
    _fields_ = [("dx", wintypes.LONG), ("dy", wintypes.LONG), ("mouseData", wintypes.DWORD),
                ("dwFlags", wintypes.DWORD), ("time", wintypes.DWORD), ("dwExtraInfo", ULONG_PTR)]


class INPUT(ctypes.Structure):
    _fields_ = [("type", wintypes.DWORD), ("mi", MOUSEINPUT)]


def _send(flags, dx=0, dy=0):
    entry = INPUT()
    entry.type = 0  # INPUT_MOUSE
    entry.mi.dx = dx
    entry.mi.dy = dy
    entry.mi.mouseData = 0
    entry.mi.dwFlags = flags
    entry.mi.time = 0
    entry.mi.dwExtraInfo = 0
    user32.SendInput(1, ctypes.byref(entry), ctypes.sizeof(INPUT))

VK = {
    "ctrl": 0x11, "alt": 0x12, "shift": 0x10, "enter": 0x0D, "esc": 0x1B,
    "tab": 0x09, "space": 0x20, "back": 0x08, "delete": 0x2E,
    "left": 0x25, "up": 0x26, "right": 0x27, "down": 0x28,
    "f5": 0x74, "home": 0x24, "end": 0x23,
}


def find_window(title_keyword):
    """按标题查找窗口；优先精确匹配，避免命中其他包含该关键字的窗口。"""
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
                    if dwmapi.DwmGetWindowAttribute(hwnd, 9, ctypes.byref(rect), ctypes.sizeof(rect)) != 0:
                        user32.GetWindowRect(hwnd, ctypes.byref(rect))
                    entry = (hwnd, rect.left, rect.top, rect.right, rect.bottom)
                    (exact if title == title_keyword else partial).append(entry)
        return True

    user32.EnumWindows(callback, 0)
    if exact:
        return exact[0]
    return partial[0] if partial else None


def focus(hwnd):
    user32.ShowWindow(hwnd, 9)   # SW_RESTORE
    user32.SetForegroundWindow(hwnd)
    time.sleep(0.35)


def click_abs(x, y, use_send_input=False):
    """发送真实的移动与点击事件，保证 WPF 命中测试位置正确。"""
    if use_send_input:
        screen_w = user32.GetSystemMetrics(0)
        screen_h = user32.GetSystemMetrics(1)
        nx = int(x * 65535 / (screen_w - 1))
        ny = int(y * 65535 / (screen_h - 1))
        flags = MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE
        _send(flags, nx, ny)
        time.sleep(0.15)
        _send(MOUSEEVENTF_LEFTDOWN)
        time.sleep(0.08)
        _send(MOUSEEVENTF_LEFTUP)
    else:
        # 先移到相邻位置再回到目标点，产生真实的 WM_MOUSEMOVE，
        # 否则 WPF 可能仍按旧的光标位置做命中测试。
        user32.SetCursorPos(int(x) - 3, int(y) - 3)
        time.sleep(0.15)
        user32.SetCursorPos(int(x), int(y))
        time.sleep(0.2)
        user32.mouse_event(MOUSEEVENTF_LEFTDOWN, 0, 0, 0, 0)
        time.sleep(0.1)
        user32.mouse_event(MOUSEEVENTF_LEFTUP, 0, 0, 0, 0)
    time.sleep(0.45)


def click_rel(hwnd, rect, x, y, use_send_input=False):
    focus(hwnd)
    click_abs(rect[1] + x, rect[2] + y, use_send_input)


def move_abs(x, y):
    user32.SetCursorPos(int(x), int(y))


def send_keys(combo):
    """发送组合键，例如 ctrl+f、enter、esc。"""
    parts = [p.strip().lower() for p in combo.split("+")]
    codes = [VK[p] if p in VK else (ord(p.upper()) if len(p) == 1 else 0) for p in parts]
    for code in codes:
        if code:
            user32.keybd_event(code, 0, 0, 0)
            time.sleep(0.03)
    for code in reversed(codes):
        if code:
            user32.keybd_event(code, 0, KEYEVENTF_KEYUP, 0)
            time.sleep(0.03)
    time.sleep(0.2)


def main():
    command = sys.argv[1]
    if command == "click":
        # click <title_keyword> <x> <y> [send]  —— 相对窗口左上角的坐标
        hwnd, left, top, right, bottom = find_window(sys.argv[2])
        use_send = len(sys.argv) > 5 and sys.argv[5] == "send"
        click_rel(hwnd, (None, left, top, right, bottom), int(sys.argv[3]), int(sys.argv[4]), use_send)
        print(f"clicked rel({sys.argv[3]},{sys.argv[4]}) -> abs({left + int(sys.argv[3])},{top + int(sys.argv[4])}) sendinput={use_send}")
    elif command == "keys":
        send_keys(sys.argv[2])
        print(f"keys {sys.argv[2]}")
    elif command == "rect":
        print(find_window(sys.argv[2]))
    elif command == "resize":
        hwnd = find_window(sys.argv[2])[0]
        user32.SetWindowPos(hwnd, 0, int(sys.argv[3]), int(sys.argv[4]), int(sys.argv[5]), int(sys.argv[6]), 0x0040)
        print("resized")
    elif command == "move":
        hwnd, left, top, right, bottom = find_window(sys.argv[2])
        focus(hwnd)
        move_abs(left + int(sys.argv[3]), top + int(sys.argv[4]))
        print("moved")


if __name__ == "__main__":
    main()
