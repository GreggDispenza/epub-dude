"""Draws the EPUB Dude icon (red rounded square with an open white book) and writes a multi-size .ico."""
import struct, sys, zlib

def inside_quad(px, py, q):
    sign = None
    for i in range(4):
        x1, y1 = q[i]; x2, y2 = q[(i + 1) % 4]
        c = (x2 - x1) * (py - y1) - (y2 - y1) * (px - x1)
        s = c >= 0
        if sign is None: sign = s
        elif s != sign: return False
    return True

def rounded(px, py, r=0.2, m=0.03):
    x = min(max(px, m + r), 1 - m - r); y = min(max(py, m + r), 1 - m - r)
    return (px - x) ** 2 + (py - y) ** 2 <= r * r and m <= px <= 1 - m and m <= py <= 1 - m

LEFT = [(0.17, 0.30), (0.485, 0.37), (0.485, 0.78), (0.17, 0.71)]
RIGHT = [(1 - x, y) for x, y in LEFT]
LEFT2 = [(0.15, 0.33), (0.485, 0.40), (0.485, 0.81), (0.15, 0.74)]
RIGHT2 = [(1 - x, y) for x, y in LEFT2]

def sample(px, py):
    if not rounded(px, py):
        return (0, 0, 0, 0)
    t = py
    r = int(0xE0 + (0xA5 - 0xE0) * t); g = int(0x44 + (0x16 - 0x44) * t); b = int(0x3A + (0x2B - 0x3A) * t)
    for q in (LEFT, RIGHT):
        if inside_quad(px, py, q):
            # faint text lines on the pages
            for k in range(4):
                ly = 0.45 + k * 0.075
                xl, xr = (0.22, 0.44) if q is LEFT else (0.56, 0.78)
                slope = 0.22 if q is LEFT else -0.22
                cy = ly + (px - (0.17 if q is LEFT else 0.83)) * slope
                if xl <= px <= xr and abs(py - cy) < 0.011:
                    return (232, 196, 192, 255)
            return (255, 255, 255, 255)
    for q in (LEFT2, RIGHT2):
        if inside_quad(px, py, q):
            return (250, 222, 218, 255)
    return (r, g, b, 255)

def render(size, ss=4, cw=None, ch=None):
    """PNG of the icon drawn at `size` px, centred on a transparent cw x ch canvas (default: size x size)."""
    cw = cw or size; ch = ch or size
    ox = (cw - size) // 2; oy = (ch - size) // 2
    rows = []
    for cy in range(ch):
        row = bytearray([0])
        for cx in range(cw):
            x = cx - ox; y = cy - oy
            if not (0 <= x < size and 0 <= y < size):
                row += bytes([0, 0, 0, 0]); continue
            acc = [0, 0, 0, 0]
            for sy in range(ss):
                for sx in range(ss):
                    c = sample((x + (sx + .5) / ss) / size, (y + (sy + .5) / ss) / size)
                    a = c[3]
                    acc[0] += c[0] * a; acc[1] += c[1] * a; acc[2] += c[2] * a; acc[3] += a
            n = ss * ss
            a = acc[3] / n
            if acc[3]:
                row += bytes([int(acc[0] / acc[3]), int(acc[1] / acc[3]), int(acc[2] / acc[3]), int(a)])
            else:
                row += bytes([0, 0, 0, 0])
        rows.append(bytes(row))
    raw = b"".join(rows)
    def chunk(t, d): return struct.pack(">I", len(d)) + t + d + struct.pack(">I", zlib.crc32(t + d) & 0xffffffff)
    return b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", cw, ch, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")

def write_ico(path):
    sizes = [256, 64, 48, 32, 24, 16]
    pngs = [render(s, 3 if s > 64 else 6) for s in sizes]
    out = struct.pack("<HHH", 0, 1, len(sizes))
    off = 6 + 16 * len(sizes)
    for s, p in zip(sizes, pngs):
        out += struct.pack("<BBBBHHII", s % 256, s % 256, 0, 0, 1, 32, len(p), off); off += len(p)
    out += b"".join(pngs)
    open(path, "wb").write(out)
    print("wrote", path)

if __name__ == "__main__":
    write_ico(sys.argv[1])
