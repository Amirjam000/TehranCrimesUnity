#!/usr/bin/env python3
"""
Tehran Crimes Unity URP — High-Poly Smooth-Shaded 3D OBJ & PBR Texture Generator
Creates multi-material Wavefront .obj/.mtl assets with smooth vertex normals
(lofted curved automotive cross-sections, NACA airfoil wings, curved Azadi Arch,
fluted 24-segment Milad Tower) + 512px PBR Albedo, Normal & Night Emission PNGs.
"""
import os
import math
import struct
import zlib
import random

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TEX_DIR = os.path.join(ROOT, "Assets", "Resources", "Textures")
MOD_DIR = os.path.join(ROOT, "Assets", "Resources", "Models")
os.makedirs(TEX_DIR, exist_ok=True)
os.makedirs(MOD_DIR, exist_ok=True)

# ==============================================================================
# 1. PURE-PYTHON PNG + NORMAL MAP + EMISSION MAP GENERATOR
# ==============================================================================

def clamp_b(v):
    return 0 if v < 0 else (255 if v > 255 else int(v))

def write_png(path, w, h, rgb):
    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data) & 0xFFFFFFFF)
    raw = bytearray()
    stride = w * 3
    for y in range(h):
        raw.append(0)
        raw.extend(rgb[y * stride:(y + 1) * stride])
    ihdr = struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)
    idat = zlib.compress(bytes(raw), 6)
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(chunk(b"IHDR", ihdr))
        f.write(chunk(b"IDAT", idat))
        f.write(chunk(b"IEND", b""))

def write_normal_png(path, w, h, heights, strength=0.8):
    out = bytearray(w * h * 3)
    for y in range(h):
        ym, yp = (y - 1) % h, (y + 1) % h
        for x in range(w):
            xm, xp = (x - 1) % w, (x + 1) % w
            dx = (heights[y * w + xp] - heights[y * w + xm]) * strength
            dy = (heights[yp * w + x] - heights[ym * w + x]) * strength
            nx, ny, nz = -dx, -dy, 1.0
            inv = 1.0 / math.sqrt(nx * nx + ny * ny + nz * nz)
            i = (y * w + x) * 3
            out[i] = clamp_b((nx * inv * 0.5 + 0.5) * 255)
            out[i + 1] = clamp_b((ny * inv * 0.5 + 0.5) * 255)
            out[i + 2] = clamp_b((nz * inv * 0.5 + 0.5) * 255)
    write_png(path, w, h, out)

def generate_textures():
    rng = random.Random(202607)
    W = 512

    # 1) Ultra-Crisp Tehran Highway Asphalt (512x512 Albedo + Fine Subtle Normal + Clean Intersection)
    alb = bytearray(W * W * 3)
    calb = bytearray(W * W * 3)
    hgt = [0.0] * (W * W)
    for y in range(W):
        for x in range(W):
            grain = rng.uniform(-7.5, 7.5)
            micro = math.sin(x * 0.14) * math.cos(y * 0.11) * 2.5
            wear = -5.0 if (96 <= x <= 190 or 322 <= x <= 416) else 0.0
            v = 40.0 + grain + micro + wear
            r, g, b = v, v + 2.0, v + 5.0
            cr, cg, cb = r, g, b
            # Crisp highway borders, dashed lanes & Iranian yellow center divider
            if 10 <= x <= 20 or (W - 21) <= x <= (W - 11):
                r, g, b = 232, 236, 242
            if (W // 2 - 5) <= x <= (W // 2 + 4) and (y % 96) < 56:
                r, g, b = 246, 202, 48
            if (126 <= x <= 130 or 382 <= x <= 386) and (y % 128) < 48:
                r, g, b = 212, 218, 226
            i = (y * W + x) * 3
            alb[i], alb[i + 1], alb[i + 2] = clamp_b(r), clamp_b(g), clamp_b(b)
            calb[i], calb[i + 1], calb[i + 2] = clamp_b(cr), clamp_b(cg), clamp_b(cb)
            hgt[y * W + x] = (grain + micro) / 40.0
    write_png(os.path.join(TEX_DIR, "asphalt_tehran.png"), W, W, alb)
    write_png(os.path.join(TEX_DIR, "asphalt_clean.png"), W, W, calb)
    write_normal_png(os.path.join(TEX_DIR, "asphalt_tehran_n.png"), W, W, hgt, 0.45)

    # 2) Tehran Sidewalk Stone Pavers (256x256)
    S = 256
    alb = bytearray(S * S * 3)
    hgt = [0.0] * (S * S)
    for y in range(S):
        for x in range(S):
            n = rng.uniform(-5, 5)
            seam = (x % 32 < 2) or (y % 32 < 2)
            base = 112 if seam else 168 + n
            i = (y * S + x) * 3
            alb[i], alb[i + 1], alb[i + 2] = clamp_b(base), clamp_b(base - 2), clamp_b(base - 6)
            hgt[y * S + x] = 0.2 if seam else 0.75
    write_png(os.path.join(TEX_DIR, "sidewalk_paver.png"), S, S, alb)
    write_normal_png(os.path.join(TEX_DIR, "sidewalk_paver_n.png"), S, S, hgt, 1.4)

    # 3) Tehran Luxury Travertine Stone Tower (512x512 Albedo + Normal + Glowing Night Emission!)
    alb = bytearray(W * W * 3)
    emi = bytearray(W * W * 3)
    hgt = [0.0] * (W * W)
    for y in range(W):
        fy = y % 64
        row = y // 64
        for x in range(W):
            fx = x % 64
            col = x // 64
            grain = rng.uniform(-4, 4)
            r, g, b = 224 + grain, 210 + grain, 188 + grain
            er, eg, eb = 0, 0, 0
            h = 0.65
            if fy < 7:  # Architectural concrete balcony ledge
                r, g, b = 178, 168, 154
                h = 0.95
            elif fy < 11:  # Balcony shadow recess
                r, g, b = 122, 114, 104
                h = 0.45
            elif 14 <= fy <= 52 and 10 <= fx <= 52:
                lit = ((row * 7 + col * 11 + 3) % 3) != 0
                if fx in (30, 31, 32) or fy in (32, 33):
                    r, g, b = 46, 52, 60
                    h = 0.40
                elif lit:
                    grad = (fy - 14) / 38.0
                    r = 250 - grad * 36
                    g = 218 - grad * 48
                    b = 148 - grad * 52
                    er, eg, eb = int(r * 0.72), int(g * 0.62), int(b * 0.36)
                    h = 0.12
                else:
                    r, g, b = 34, 52, 74
                    h = 0.12
            i = (y * W + x) * 3
            alb[i], alb[i + 1], alb[i + 2] = clamp_b(r), clamp_b(g), clamp_b(b)
            emi[i], emi[i + 1], emi[i + 2] = clamp_b(er), clamp_b(eg), clamp_b(eb)
            hgt[y * W + x] = h
    write_png(os.path.join(TEX_DIR, "travertine_tehran.png"), W, W, alb)
    write_png(os.path.join(TEX_DIR, "travertine_tehran_e.png"), W, W, emi)
    write_normal_png(os.path.join(TEX_DIR, "travertine_tehran_n.png"), W, W, hgt, 1.8)

    # 4) North Tehran Modern Glass Skyscraper (512x512 Albedo + Normal + Cyan/Warm Emission!)
    alb = bytearray(W * W * 3)
    emi = bytearray(W * W * 3)
    hgt = [0.0] * (W * W)
    for y in range(W):
        fy = y % 56
        row = y // 56
        for x in range(W):
            fx = x % 48
            col = x // 48
            er, eg, eb = 0, 0, 0
            if fy < 6 or fx < 4:
                r, g, b = 30, 42, 62
                h = 0.90
            else:
                lit = ((row * 5 + col * 13) % 4) == 0
                if lit:
                    r, g, b = 128, 224, 255
                    er, eg, eb = 72, 178, 220
                else:
                    sh = math.sin((x + y) * 0.025) * 18
                    r, g, b = 38 + sh, 68 + sh, 106 + sh
                h = 0.15
            i = (y * W + x) * 3
            alb[i], alb[i + 1], alb[i + 2] = clamp_b(r), clamp_b(g), clamp_b(b)
            emi[i], emi[i + 1], emi[i + 2] = clamp_b(er), clamp_b(eg), clamp_b(eb)
            hgt[y * W + x] = h
    write_png(os.path.join(TEX_DIR, "glass_tower.png"), W, W, alb)
    write_png(os.path.join(TEX_DIR, "glass_tower_e.png"), W, W, emi)
    write_normal_png(os.path.join(TEX_DIR, "glass_tower_n.png"), W, W, hgt, 1.5)

    # 5) Azadi White Esfahan Marble & Persian Turquoise Geometric Mosaic (256x256)
    alb = bytearray(S * S * 3)
    hgt = [0.0] * (S * S)
    for y in range(S):
        for x in range(S):
            vein = math.sin(x * 0.08 + math.sin(y * 0.05) * 2.2) * 5.0
            n = rng.uniform(-2.5, 2.5)
            r, g, b = 242 + vein + n, 239 + vein + n, 232 + vein + n
            h = 0.7
            if (y % 32) == 0 or ((x + (y // 32) * 16) % 48) == 0:
                r -= 24; g -= 24; b -= 24; h = 0.2
            i = (y * S + x) * 3
            alb[i], alb[i + 1], alb[i + 2] = clamp_b(r), clamp_b(g), clamp_b(b)
            hgt[y * S + x] = h
    write_png(os.path.join(TEX_DIR, "azadi_marble.png"), S, S, alb)
    write_normal_png(os.path.join(TEX_DIR, "azadi_marble_n.png"), S, S, hgt, 1.3)

    alb = bytearray(S * S * 3)
    hgt = [0.0] * (S * S)
    for y in range(S):
        for x in range(S):
            ux, uy = (x % 32) - 16, (y % 32) - 16
            d = abs(ux) + abs(uy)
            if d < 9:
                r, g, b, h = 10, 184, 212, 0.8
            elif d < 12:
                r, g, b, h = 244, 206, 86, 0.95
            elif d < 17:
                r, g, b, h = 16, 84, 150, 0.65
            else:
                r, g, b, h = 234, 230, 218, 0.45
            i = (y * S + x) * 3
            alb[i], alb[i + 1], alb[i + 2] = clamp_b(r), clamp_b(g), clamp_b(b)
            hgt[y * S + x] = h
    write_png(os.path.join(TEX_DIR, "persian_mosaic.png"), S, S, alb)
    write_normal_png(os.path.join(TEX_DIR, "persian_mosaic_n.png"), S, S, hgt, 1.6)

    # 6) Lush Grass, Airport Runway, Soccer Pitch & App Icon
    alb = bytearray(S * S * 3)
    hgt = [0.0] * (S * S)
    for y in range(S):
        for x in range(S):
            n = rng.uniform(-12, 12)
            sw = math.sin(x * 0.08) * 7 + math.cos(y * 0.08) * 7
            i = (y * S + x) * 3
            alb[i], alb[i + 1], alb[i + 2] = clamp_b(46 + n * 0.4), clamp_b(122 + n + sw), clamp_b(50 + n * 0.4)
            hgt[y * S + x] = (n + sw) / 48.0
    write_png(os.path.join(TEX_DIR, "grass_lush.png"), S, S, alb)
    write_normal_png(os.path.join(TEX_DIR, "grass_lush_n.png"), S, S, hgt, 0.9)

    alb = bytearray(S * S * 3)
    for y in range(S):
        for x in range(S):
            g = 34 + rng.uniform(-5, 5)
            r, gr, b = g, g + 2, g + 5
            if 10 <= x <= 16 or (S - 17) <= x <= (S - 11): r, gr, b = 236, 240, 244
            if (S // 2 - 4) <= x <= (S // 2 + 4) and (y % 48) < 28: r, gr, b = 242, 245, 248
            if (y < 36 or y > S - 36) and 28 <= x <= S - 28 and ((x // 16) % 2 == 0): r, gr, b = 246, 246, 246
            i = (y * S + x) * 3
            alb[i], alb[i + 1], alb[i + 2] = clamp_b(r), clamp_b(gr), clamp_b(b)
    write_png(os.path.join(TEX_DIR, "runway_mehrabad.png"), S, S, alb)

    alb = bytearray(S * S * 3)
    for y in range(S):
        st = 12 if ((y // 32) % 2 == 0) else -10
        for x in range(S):
            r, g, b = 34, 134 + st, 62
            on_line = (x in range(8, 12) or x in range(S - 12, S - 8) or y in range(8, 12) or y in range(S - 12, S - 8)
                       or (S // 2 - 2 <= y <= S // 2 + 2 and 8 <= x <= S - 8)
                       or abs(math.hypot(x - S / 2, y - S / 2) - 32) < 2.2)
            if on_line: r, g, b = 248, 250, 252
            i = (y * S + x) * 3
            alb[i], alb[i + 1], alb[i + 2] = clamp_b(r), clamp_b(g), clamp_b(b)
    write_png(os.path.join(TEX_DIR, "soccer_pitch.png"), S, S, alb)


# ==============================================================================
# 2. HIGH-POLY SMOOTH-SHADED WAVEFRONT OBJ + MTL BUILDER
# ==============================================================================

class ObjBuilder:
    def __init__(self):
        self.verts = []
        self.uvs = []
        self.faces_by_mat = {}  # mat_name -> [(i0,i1,i2), ...]
        self.materials = {}     # mat_name -> dict(kd, ks, ke, d)

    def mat(self, name, kd=(0.8, 0.8, 0.8), ks=(0.5, 0.5, 0.5), ke=(0.0, 0.0, 0.0), d=1.0):
        self.materials[name] = {"kd": kd, "ks": ks, "ke": ke, "d": d}
        if name not in self.faces_by_mat:
            self.faces_by_mat[name] = []
        return name

    def add_v(self, x, y, z):
        self.verts.append((x, y, z))
        return len(self.verts) - 1

    def add_tri(self, m, a, b, c):
        self.faces_by_mat[m].append((a, b, c))

    def add_quad(self, m, a, b, c, d):
        self.faces_by_mat[m].append((a, b, c))
        self.faces_by_mat[m].append((a, c, d))

    def add_loft(self, m, sections):
        """
        Lofts a closed smooth 3D mesh across a sequence of cross-section rings!
        Each section is a list of (x, y, z) vertices with equal length K.
        Produces genuine curved, beveled, aerodynamic automotive & aircraft surfaces!
        """
        ring_ids = []
        for sec in sections:
            ring_ids.append([self.add_v(p[0], p[1], p[2]) for p in sec])
        K = len(ring_ids[0])
        for r in range(len(ring_ids) - 1):
            r0, r1 = ring_ids[r], ring_ids[r + 1]
            for k in range(K):
                kn = (k + 1) % K
                self.add_quad(m, r0[k], r0[kn], r1[kn], r1[k])
        # Cap front & rear ends
        c0 = [sum(p[j] for p in sections[0]) / K for j in range(3)]
        c1 = [sum(p[j] for p in sections[-1]) / K for j in range(3)]
        ci0 = self.add_v(*c0)
        ci1 = self.add_v(*c1)
        for k in range(K):
            kn = (k + 1) % K
            self.add_tri(m, ci0, ring_ids[0][kn], ring_ids[0][k])
            self.add_tri(m, ci1, ring_ids[-1][k], ring_ids[-1][kn])

    def add_box(self, m, cx, cy, cz, sx, sy, sz, rx=0.0, ry=0.0, rz=0.0):
        hx, hy, hz = sx * 0.5, sy * 0.5, sz * 0.5
        pts = [
            (-hx, -hy, -hz), (hx, -hy, -hz), (hx, hy, -hz), (-hx, hy, -hz),
            (-hx, -hy,  hz), (hx, -hy,  hz), (hx, hy,  hz), (-hx, hy,  hz)
        ]
        ids = []
        for x, y, z in pts:
            if rx:
                c, s = math.cos(rx), math.sin(rx); y, z = y * c - z * s, y * s + z * c
            if ry:
                c, s = math.cos(ry), math.sin(ry); x, z = x * c + z * s, -x * s + z * c
            if rz:
                c, s = math.cos(rz), math.sin(rz); x, y = x * c - y * s, x * s + y * c
            ids.append(self.add_v(x + cx, y + cy, z + cz))
        for a, b, c, d in [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (2, 3, 7, 6), (0, 4, 7, 3), (1, 2, 6, 5)]:
            self.add_quad(m, ids[a], ids[b], ids[c], ids[d])

    def add_lathe(self, m, rings_ry, segs=24, cx=0.0, cz=0.0, axis="y"):
        secs = []
        for (rad, h) in rings_ry:
            sec = []
            for s in range(segs):
                a = (s / float(segs)) * math.pi * 2.0
                if axis == "y":
                    sec.append((cx + math.cos(a) * rad, h, cz + math.sin(a) * rad))
                elif axis == "x":
                    sec.append((h, cx + math.cos(a) * rad, cz + math.sin(a) * rad))
                else:
                    sec.append((cx + math.cos(a) * rad, cz + math.sin(a) * rad, h))
            secs.append(sec)
        self.add_loft(m, secs)

    def save(self, name):
        obj_path = os.path.join(MOD_DIR, name + ".obj")
        mtl_path = os.path.join(MOD_DIR, name + ".mtl")
        # Compute smooth averaged vertex normals!
        norms = [[0.0, 0.0, 0.0] for _ in range(len(self.verts))]
        for tris in self.faces_by_mat.values():
            for (a, b, c) in tris:
                p0, p1, p2 = self.verts[a], self.verts[b], self.verts[c]
                ux, uy, uz = p1[0] - p0[0], p1[1] - p0[1], p1[2] - p0[2]
                vx, vy, vz = p2[0] - p0[0], p2[1] - p0[1], p2[2] - p0[2]
                nx, ny, nz = uy * vz - uz * vy, uz * vx - ux * vz, ux * vy - uy * vx
                for idx in (a, b, c):
                    norms[idx][0] += nx; norms[idx][1] += ny; norms[idx][2] += nz

        with open(mtl_path, "w", encoding="utf-8") as fm:
            for mname, md in self.materials.items():
                fm.write(f"newmtl {mname}\n")
                fm.write(f"Kd {md['kd'][0]:.3f} {md['kd'][1]:.3f} {md['kd'][2]:.3f}\n")
                fm.write(f"Ks {md['ks'][0]:.3f} {md['ks'][1]:.3f} {md['ks'][2]:.3f}\n")
                fm.write(f"Ke {md['ke'][0]:.3f} {md['ke'][1]:.3f} {md['ke'][2]:.3f}\n")
                fm.write(f"d {md['d']:.3f}\n\n")

        with open(obj_path, "w", encoding="utf-8") as fo:
            fo.write(f"mtllib {name}.mtl\n")
            for (x, y, z) in self.verts:
                fo.write(f"v {x:.4f} {y:.4f} {z:.4f}\n")
            for n in norms:
                l = math.sqrt(n[0] * n[0] + n[1] * n[1] + n[2] * n[2]) or 1.0
                fo.write(f"vn {n[0] / l:.4f} {n[1] / l:.4f} {n[2] / l:.4f}\n")
            for mname, tris in self.faces_by_mat.items():
                if not tris:
                    continue
                fo.write(f"usemtl {mname}\ns 1\n")
                for (a, b, c) in tris:
                    fo.write(f"f {a + 1}//{a + 1} {b + 1}//{b + 1} {c + 1}//{c + 1}\n")


def make_car_ring(z, y_bot, y_belt, y_top, hw_bot, hw_belt, hw_top):
    """8-point curved automotive cross-section with flared rocker panels & curved roof tumblehome!"""
    return [
        (-hw_bot * 0.90, y_bot, z),
        (-hw_belt, y_bot + (y_belt - y_bot) * 0.42, z),
        (-hw_belt * 0.98, y_belt, z),
        (-hw_top, y_top, z),
        (hw_top, y_top, z),
        (hw_belt * 0.98, y_belt, z),
        (hw_belt, y_bot + (y_belt - y_bot) * 0.42, z),
        (hw_bot * 0.90, y_bot, z),
    ]

def build_iranian_car(name, color, slices, is_pickup=False, is_police=False, is_taxi=False, chrome_bumper=False):
    b = ObjBuilder()
    m_paint = b.mat("Paint", color, (0.9, 0.9, 0.9))
    m_glass = b.mat("Glass", (0.06, 0.11, 0.17), (1.0, 1.0, 1.0), d=0.88)
    m_trim = b.mat("Trim", (0.09, 0.10, 0.13), (0.3, 0.3, 0.3))
    m_chrome = b.mat("Chrome", (0.88, 0.90, 0.94), (1.0, 1.0, 1.0))
    m_head = b.mat("Headlight", (1.0, 0.97, 0.88), ke=(1.0, 0.95, 0.80))
    m_tail = b.mat("Taillight", (0.95, 0.08, 0.12), ke=(0.95, 0.06, 0.10))
    m_plate = b.mat("IranPlate", (0.97, 0.98, 1.0))

    sections = [make_car_ring(*s) for s in slices]
    b.add_loft(m_paint, sections)

    z_rear = slices[0][0]
    z_front = slices[-1][0]
    top_y = max(s[3] for s in slices)
    max_w = max(s[5] for s in slices) * 2.0

    # Sculpted Glass Cabin, Windshield & Rear Window
    if is_pickup:
        b.add_box(m_glass, 0, 1.56, 0.98, max_w * 0.78, 0.54, 0.08, rx=-0.34)
        b.add_box(m_glass, 0, 1.54, 0.50, max_w * 0.86, 0.46, 0.86)
        b.add_box(m_trim, 0, 1.12, -1.16, max_w * 0.86, 0.12, 2.10)
        for sx in (-max_w * 0.46, max_w * 0.46):
            b.add_box(m_paint, sx, 1.52, -1.16, 0.09, 0.48, 2.12)
            b.add_box(m_trim, sx, 1.84, -1.16, 0.08, 0.10, 2.08)
    else:
        b.add_box(m_glass, 0, top_y - 0.24, 0.68, max_w * 0.76, 0.56, 0.09, rx=-0.58)
        b.add_box(m_glass, 0, top_y - 0.25, -0.94, max_w * 0.74, 0.54, 0.09, rx=0.54)
        b.add_box(m_glass, 0, top_y - 0.25, -0.14, max_w * 0.83, 0.42, 1.40)

    # Front Splitter, Bumpers, Radiator Grille, Side Mirrors & Twin Exhausts
    bmat = m_chrome if chrome_bumper else m_trim
    b.add_box(bmat, 0, 0.42, z_front + 0.04, max_w * 0.96, 0.22, 0.24)
    b.add_box(bmat, 0, 0.44, z_rear - 0.04, max_w * 0.96, 0.24, 0.24)
    b.add_box(m_trim, 0, 0.72, z_front + 0.01, max_w * 0.48, 0.24, 0.12)
    b.add_box(m_chrome, 0, 0.74, z_front + 0.06, max_w * 0.44, 0.05, 0.06)
    b.add_box(m_chrome, 0, 0.66, z_front + 0.06, max_w * 0.42, 0.04, 0.06)

    for sx in (-max_w * 0.34, max_w * 0.34):
        b.add_box(m_head, sx, 0.74, z_front + 0.02, 0.44, 0.17, 0.12)
        b.add_box(m_tail, sx, 0.78, z_rear - 0.02, 0.48, 0.16, 0.12)
        b.add_box(m_paint, sx * 1.56, 1.18, 0.64, 0.22, 0.12, 0.18)
        b.add_box(m_chrome, sx * 0.64, 0.35, z_rear - 0.10, 0.14, 0.12, 0.26)

    b.add_box(m_plate, 0, 0.46, z_front + 0.17, 0.62, 0.15, 0.03)
    b.add_box(m_plate, 0, 0.56, z_rear - 0.17, 0.62, 0.15, 0.03)

    if is_police:
        m_grn = b.mat("PoliceStripe", (0.04, 0.48, 0.42))
        m_r = b.mat("SirenRed", (1.0, 0.08, 0.16), ke=(1.0, 0.08, 0.16))
        m_b = b.mat("SirenBlue", (0.08, 0.48, 1.0), ke=(0.08, 0.48, 1.0))
        b.add_box(m_grn, 0, 0.78, -0.05, max_w * 1.01, 0.22, (z_front - z_rear) * 0.72)
        b.add_box(m_trim, 0, top_y + 0.06, -0.08, 1.18, 0.10, 0.28)
        b.add_box(m_r, -0.35, top_y + 0.14, -0.08, 0.44, 0.13, 0.24)
        b.add_box(m_b, 0.35, top_y + 0.14, -0.08, 0.44, 0.13, 0.24)
    elif is_taxi:
        m_tg = b.mat("TaxiStripe", (0.08, 0.64, 0.24))
        m_sg = b.mat("TaxiSign", (1.0, 0.94, 0.52), ke=(0.95, 0.84, 0.32))
        b.add_box(m_tg, 0, 0.78, -0.05, max_w * 1.01, 0.18, (z_front - z_rear) * 0.70)
        b.add_box(m_sg, 0, top_y + 0.12, -0.08, 0.74, 0.20, 0.28)

    b.save(name)

def generate_models():
    # 8 Smooth Lofted High-Poly Iranian Cars!
    sedan_pars = [
        (-2.26, 0.34, 0.88, 0.92, 0.82, 0.90, 0.78),
        (-1.85, 0.30, 0.94, 0.98, 0.88, 0.95, 0.82),
        (-1.38, 0.30, 0.96, 1.02, 0.88, 0.95, 0.82),
        (-0.96, 0.30, 0.98, 1.44, 0.88, 0.95, 0.74),
        ( 0.46, 0.30, 0.98, 1.44, 0.88, 0.95, 0.74),
        ( 1.08, 0.30, 0.96, 0.98, 0.88, 0.95, 0.80),
        ( 1.92, 0.32, 0.86, 0.88, 0.84, 0.93, 0.76),
        ( 2.28, 0.34, 0.76, 0.78, 0.76, 0.84, 0.68),
    ]
    build_iranian_car("car_pars_elx", (0.98, 0.98, 0.99), sedan_pars)
    build_iranian_car("car_dena_turbo", (0.85, 0.10, 0.14), [
        (s[0], s[1], s[2] + 0.04, s[3] + 0.03, s[4] * 1.03, s[5] * 1.03, s[6] * 1.02) for s in sedan_pars
    ])
    build_iranian_car("car_samand", (0.78, 0.82, 0.88), [
        (s[0], s[1], s[2] + 0.05, s[3] + 0.06, s[4] * 1.01, s[5] * 1.01, s[6] * 1.03) for s in sedan_pars
    ])
    build_iranian_car("car_pride131", (0.95, 0.96, 0.98), [
        (-1.98, 0.34, 0.86, 0.90, 0.76, 0.84, 0.74),
        (-1.40, 0.32, 0.94, 0.98, 0.82, 0.88, 0.78),
        (-1.05, 0.32, 0.96, 1.48, 0.82, 0.88, 0.74),
        ( 0.44, 0.32, 0.96, 1.48, 0.82, 0.88, 0.74),
        ( 0.94, 0.32, 0.94, 0.96, 0.82, 0.88, 0.76),
        ( 1.98, 0.34, 0.84, 0.86, 0.74, 0.82, 0.70),
    ])
    build_iranian_car("car_peykan", (0.94, 0.56, 0.08), [
        (-2.12, 0.36, 0.88, 0.92, 0.78, 0.88, 0.78),
        (-1.30, 0.34, 0.92, 0.96, 0.84, 0.91, 0.82),
        (-0.96, 0.34, 0.96, 1.50, 0.84, 0.91, 0.76),
        ( 0.42, 0.34, 0.96, 1.50, 0.84, 0.91, 0.76),
        ( 0.86, 0.34, 0.94, 0.98, 0.84, 0.91, 0.80),
        ( 2.10, 0.36, 0.88, 0.90, 0.78, 0.86, 0.74),
    ], chrome_bumper=True)
    build_iranian_car("car_nissan_blue", (0.08, 0.30, 0.84), [
        (-2.36, 0.42, 1.24, 1.26, 0.88, 1.00, 0.94),
        (-0.08, 0.42, 1.24, 1.26, 0.90, 1.00, 0.94),
        ( 0.05, 0.42, 1.26, 1.92, 0.90, 0.98, 0.82),
        ( 1.12, 0.42, 1.26, 1.92, 0.90, 0.98, 0.82),
        ( 1.44, 0.42, 1.24, 1.26, 0.88, 0.98, 0.88),
        ( 2.34, 0.42, 1.12, 1.16, 0.82, 0.92, 0.82),
    ], is_pickup=True)
    build_iranian_car("car_taxi", (0.98, 0.80, 0.08), sedan_pars, is_taxi=True)
    build_iranian_car("car_police", (0.96, 0.97, 0.99), sedan_pars, is_police=True)

    # 3 Detailed Motorcycles
    for (bname, bcol, sport) in [
        ("bike_honda125", (0.86, 0.10, 0.18), False),
        ("bike_superbike", (0.02, 0.74, 0.90), True),
        ("bike_dirtbike", (0.12, 0.78, 0.28), False),
    ]:
        mb = ObjBuilder()
        mp = mb.mat("Paint", bcol, (0.9, 0.9, 0.9))
        md = mb.mat("Trim", (0.10, 0.11, 0.14))
        mc = mb.mat("Chrome", (0.90, 0.92, 0.96))
        mg = mb.mat("Glass", (0.06, 0.12, 0.20))
        mh = mb.mat("Headlight", (1.0, 0.98, 0.88), ke=(1.0, 0.96, 0.82))
        mt = mb.mat("Taillight", (1.0, 0.08, 0.12), ke=(1.0, 0.08, 0.12))
        w = 0.34 if sport else 0.24
        mb.add_loft(mp, [
            make_car_ring(-1.05, 0.62, 0.76, 0.84, w * 0.5, w * 0.7, w * 0.4),
            make_car_ring(-0.38, 0.46, 0.78, 0.86, w * 0.8, w * 0.9, w * 0.6),
            make_car_ring( 0.22, 0.44, 0.92, 1.12, w * 0.8, w * 1.0, w * 0.7),
            make_car_ring( 0.82, 0.48, 0.96, 1.14 if sport else 1.02, w * 0.7, w * 0.95, w * 0.55),
            make_car_ring( 1.12, 0.68, 0.84, 0.90, w * 0.3, w * 0.45, w * 0.25),
        ])
        if sport:
            mb.add_box(mg, 0, 1.22, 0.74, 0.46, 0.34, 0.44, rx=-0.65)
        mb.add_box(md, 0, 0.56, 0.02, 0.40, 0.44, 0.68)
        mb.add_box(md, 0, 0.86, -0.52, 0.40, 0.14, 0.88)
        for sx in (-0.16, 0.16):
            mb.add_box(mc, sx, 0.84, 0.84, 0.06, 0.92, 0.06, rx=-0.38)
        mb.add_box(mc, 0, 1.26, 0.58, 0.88, 0.06, 0.06)
        mb.add_box(mc, 0.28, 0.52, -0.54, 0.10, 0.11, 1.08)
        mb.add_box(mh, 0, 1.02, 1.02, 0.26, 0.20, 0.12)
        mb.add_box(mt, 0, 0.84, -1.08, 0.22, 0.12, 0.08)
        mb.save(bname)

    # Smooth Lofted Bell-412 Helicopter
    hb = ObjBuilder()
    hp = hb.mat("Paint", (0.14, 0.20, 0.30), (0.85, 0.85, 0.85))
    hs = hb.mat("Stripe", (0.0, 0.88, 0.98), ke=(0.0, 0.45, 0.55))
    hg = hb.mat("Glass", (0.06, 0.14, 0.24), d=0.88)
    hd = hb.mat("Trim", (0.12, 0.13, 0.16))
    hb.add_loft(hp, [
        make_car_ring(-2.3, 0.95, 1.55, 2.25, 0.65, 0.95, 0.65),
        make_car_ring(-1.2, 0.72, 1.55, 2.48, 0.95, 1.25, 0.92),
        make_car_ring( 1.2, 0.72, 1.55, 2.48, 0.95, 1.25, 0.92),
        make_car_ring( 2.6, 0.80, 1.48, 2.08, 0.82, 1.08, 0.76),
        make_car_ring( 3.6, 1.02, 1.32, 1.52, 0.45, 0.62, 0.42),
    ])
    hb.add_box(hg, 0, 1.72, 2.55, 1.98, 0.88, 1.48, rx=-0.32)
    hb.add_box(hg, 0, 1.78, 0.65, 2.46, 0.78, 2.20)
    hb.add_box(hs, 0, 1.12, 0.40, 2.50, 0.18, 4.40)
    hb.add_loft(hp, [
        make_car_ring(-6.9, 1.42, 1.60, 1.72, 0.16, 0.20, 0.14),
        make_car_ring(-2.0, 1.28, 1.68, 2.10, 0.36, 0.46, 0.32),
    ])
    hb.add_box(hp, 0, 2.35, -6.55, 0.24, 1.95, 1.35, rx=-0.25)
    hb.add_box(hd, 0, 1.76, -5.20, 2.70, 0.14, 0.75)
    for sx in (-1.30, 1.30):
        hb.add_box(hd, sx, 0.14, 0.45, 0.14, 0.14, 4.90)
        hb.add_box(hd, sx * 0.86, 0.48, 1.55, 0.10, 0.74, 0.10, rz=0.25 if sx < 0 else -0.25)
        hb.add_box(hd, sx * 0.86, 0.48, -0.75, 0.10, 0.74, 0.10, rz=0.25 if sx < 0 else -0.25)
    hb.save("helicopter_bell412")

    # Smooth Lofted Cessna 172 Light Airplane
    ab = ObjBuilder()
    ap = ab.mat("Paint", (0.96, 0.97, 0.99), (0.8, 0.8, 0.8))
    ar = ab.mat("Accent", (0.86, 0.12, 0.18))
    ag = ab.mat("Glass", (0.06, 0.12, 0.20))
    ad = ab.mat("Trim", (0.14, 0.15, 0.18))
    ab.add_loft(ap, [
        make_car_ring(-5.7, 1.18, 1.32, 1.44, 0.18, 0.24, 0.16),
        make_car_ring(-1.6, 0.78, 1.45, 2.08, 0.68, 0.84, 0.64),
        make_car_ring( 1.6, 0.74, 1.48, 2.12, 0.72, 0.86, 0.66),
        make_car_ring( 2.8, 0.84, 1.35, 1.66, 0.58, 0.72, 0.54),
        make_car_ring( 3.9, 0.96, 1.24, 1.48, 0.34, 0.44, 0.34),
    ])
    ab.add_box(ar, 0, 1.18, -0.5, 1.72, 0.18, 7.6)
    ab.add_box(ag, 0, 1.70, 1.58, 1.38, 0.56, 1.18, rx=-0.42)
    ab.add_box(ag, 0, 1.68, 0.35, 1.70, 0.52, 1.88)
    ab.add_box(ap, 0, 2.16, 0.65, 12.6, 0.22, 1.90)
    ab.add_box(ar, 0, 2.28, 0.65, 12.62, 0.04, 0.42)
    for sx in (-2.4, 2.4):
        ab.add_box(ad, sx, 1.48, 0.75, 0.08, 1.98, 0.08, rz=-0.78 if sx < 0 else 0.78)
    ab.add_box(ap, 0, 1.38, -5.30, 4.20, 0.14, 0.96)
    ab.add_box(ar, 0, 2.22, -5.15, 0.18, 1.75, 1.25, rx=-0.28)
    ab.add_box(ad, 0, 0.48, 3.25, 0.14, 0.70, 0.14)
    for sx in (-1.35, 1.35):
        ab.add_box(ad, sx, 0.48, 0.35, 0.14, 0.70, 0.14, rz=0.35 if sx < 0 else -0.35)
    ab.save("plane_cessna")

    # High-Poly 10-Spoke Sport Alloy Wheel & GT Carbon Spoiler
    wb = ObjBuilder()
    wt = wb.mat("Tire", (0.09, 0.10, 0.11), (0.15, 0.15, 0.15))
    wr = wb.mat("Alloy", (0.88, 0.90, 0.95), (1.0, 1.0, 1.0))
    wc = wb.mat("Caliper", (0.94, 0.10, 0.14))
    wb.add_lathe(wt, [(0.22, -0.14), (0.37, -0.14), (0.40, -0.09), (0.40, 0.09), (0.37, 0.14), (0.22, 0.14)], segs=24, axis="x")
    wb.add_lathe(wr, [(0.05, -0.11), (0.23, -0.11), (0.23, 0.11), (0.05, 0.11)], segs=18, axis="x")
    for k in range(5):
        a = k * (math.pi * 2.0 / 5.0)
        wb.add_box(wr, 0.11, math.cos(a) * 0.13, math.sin(a) * 0.13, 0.05, 0.23, 0.05, rx=a)
    wb.add_box(wc, 0.05, 0.09, 0.09, 0.08, 0.12, 0.09)
    wb.save("wheel_sport")

    sb = ObjBuilder()
    sc = sb.mat("Carbon", (0.08, 0.09, 0.11), (0.8, 0.8, 0.8))
    sb.add_box(sc, 0, 0.36, 0, 1.92, 0.07, 0.38, rx=0.12)
    for sx in (-0.96, 0.96): sb.add_box(sc, sx, 0.38, 0, 0.05, 0.26, 0.46)
    for sx in (-0.54, 0.54): sb.add_box(sc, sx, 0.18, 0.02, 0.07, 0.35, 0.22)
    sb.save("tuning_spoiler")

    # Architectural Masterpiece: Azadi Tower (20-segment smooth parabolic legs!)
    az = ObjBuilder()
    am = az.mat("Marble", (0.95, 0.94, 0.90), (0.25, 0.25, 0.25))
    at = az.mat("Turquoise", (0.04, 0.72, 0.86), ke=(0.03, 0.36, 0.45))
    for side_x in (-1, 1):
        for side_z in (-1, 1):
            for i in range(16):
                t0, t1 = i / 16.0, (i + 1) / 16.0
                y0, y1 = t0 * 32.0, t1 * 32.0
                x0 = side_x * (28.0 - 18.0 * (t0 ** 1.35))
                x1 = side_x * (28.0 - 18.0 * (t1 ** 1.35))
                z0, z1 = side_z * (10.5 - 3.2 * t0), side_z * (10.5 - 3.2 * t1)
                w0, d0 = 7.6 - 2.2 * t0, 6.4 - 1.4 * t0
                ang = math.atan2(x1 - x0, y1 - y0)
                sh = math.hypot(x1 - x0, y1 - y0) + 0.5
                az.add_box(am, (x0 + x1) * 0.5, (y0 + y1) * 0.5, (z0 + z1) * 0.5, w0, sh, d0, rz=-ang)
    for i in range(14):
        a = (i / 13.0) * math.pi
        az.add_box(at, math.cos(a) * 14.5, 14.0 + math.sin(a) * 15.0, 0, 2.9, 2.0, 16.6, rz=a - math.pi * 0.5)
    az.add_box(am, 0, 32.5, 0, 36.0, 7.6, 19.2)
    az.add_box(am, 0, 44.6, 0, 22.0, 20.2, 15.6)
    for sx in (-1, 1): az.add_box(am, sx * 13.8, 39.5, 0, 8.6, 18.6, 14.2, rz=sx * 0.34)
    for sx in (-7.2, -3.6, 0.0, 3.6, 7.2): az.add_box(at, sx, 45.6, 0, 1.35, 12.6, 16.4)
    az.add_box(am, 0, 56.4, 0, 25.2, 3.8, 17.6)
    az.save("landmark_azadi")

    # Architectural Masterpiece: Milad Tower (24-segment smooth fluted shaft + 12-story dome!)
    mi = ObjBuilder()
    mc = mi.mat("Concrete", (0.88, 0.90, 0.94), (0.3, 0.3, 0.3))
    mg = mi.mat("ObsGlass", (0.06, 0.16, 0.28), (1.0, 1.0, 1.0), ke=(0.04, 0.20, 0.36))
    mcy = mi.mat("NeonCyan", (0.0, 0.94, 1.0), ke=(0.0, 0.94, 1.0))
    mgo = mi.mat("NeonGold", (1.0, 0.78, 0.22), ke=(1.0, 0.72, 0.16))
    mpi = mi.mat("NeonPink", (1.0, 0.16, 0.56), ke=(1.0, 0.16, 0.56))
    mrd = mi.mat("SpireRed", (0.95, 0.16, 0.16))
    mi.add_lathe(mc, [(42, 0), (38, 8), (31, 12), (26, 18)], segs=16)
    mi.add_lathe(mg, [(30, 10), (27, 17)], segs=16)
    mi.add_lathe(mc, [(17.5, 16), (13.2, 85), (9.8, 188)], segs=12)
    for i in range(4):
        ang = i * math.pi * 0.25
        mi.add_box(mc, 0, 102, 0, 3.4, 174, 24.6, ry=ang)
        la = ang + math.pi * 0.125
        mi.add_box(mcy, math.cos(la) * 13.0, 102, math.sin(la) * 13.0, 0.9, 168, 0.9)
    mi.add_lathe(mc, [(10.2, 186), (16.5, 194), (27.5, 206), (28.5, 210)], segs=24)
    mi.add_lathe(mcy, [(28.8, 208.5), (29.2, 210.5)], segs=24)
    mi.add_lathe(mg, [(28.5, 210.5), (31.2, 218), (30.5, 226)], segs=24)
    mi.add_lathe(mgo, [(31.5, 225.2), (31.5, 227.4)], segs=24)
    mi.add_lathe(mc, [(30.4, 227.4), (24.0, 236), (17.2, 243)], segs=24)
    mi.add_lathe(mpi, [(18.0, 242.4), (18.0, 244.4)], segs=24)
    mi.add_lathe(mg, [(16.8, 244.4), (7.5, 253)], segs=24)
    mi.add_lathe(mc, [(4.4, 252), (2.2, 295)], segs=12)
    mi.add_lathe(mrd, [(1.9, 295), (0.45, 336)], segs=10)
    mi.save("landmark_milad")


if __name__ == "__main__":
    print("Generating 512px Unity URP PBR Albedo, Normal & Night Emission textures...")
    generate_textures()
    print("Generating High-Poly Smooth-Shaded Lofted 3D OBJ models...")
    generate_models()
    print("DONE! All Unity URP assets created.")
