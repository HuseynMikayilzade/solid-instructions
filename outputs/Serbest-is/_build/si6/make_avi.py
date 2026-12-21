"""Frames (BMP) -> Motion-JPEG AVI (RIFF, OpenDML-free, < 1 GB). usage: make_avi.py <framesDir> <out.avi> [width] [fps] [loops]"""
import sys, glob, io, struct
from PIL import Image, ImageChops

src, out = sys.argv[1], sys.argv[2]
width = int(sys.argv[3]) if len(sys.argv) > 3 else 960
fps = int(sys.argv[4]) if len(sys.argv) > 4 else 12
loops = int(sys.argv[5]) if len(sys.argv) > 5 else 2
files = sorted(glob.glob(src + "/f*.bmp"))
frames = [Image.open(f).convert("RGB") for f in files]
box = None
for im in frames:
    bb = ImageChops.difference(im, Image.new("RGB", im.size, (255, 255, 255))).point(lambda v: 255 if v > 12 else 0).getbbox()
    if bb:
        box = bb if box is None else (min(box[0], bb[0]), min(box[1], bb[1]), max(box[2], bb[2]), max(box[3], bb[3]))
pad = 30
box = (max(box[0] - pad, 0), max(box[1] - pad, 0), min(box[2] + pad, frames[0].width), min(box[3] + pad, frames[0].height))
h = round((box[3] - box[1]) * width / (box[2] - box[0]))
h -= h % 2
jpgs = []
for im in frames:
    b = io.BytesIO()
    im.crop(box).resize((width, h), Image.LANCZOS).save(b, "JPEG", quality=90)
    d = b.getvalue()
    jpgs.append(d + (b"\0" if len(d) % 2 else b""))
jpgs = jpgs * loops
n = len(jpgs)


def chunk(fourcc, data):
    return fourcc + struct.pack("<I", len(data)) + data


def lst(kind, data):
    return b"LIST" + struct.pack("<I", len(data) + 4) + kind + data


maxsz = max(len(j) for j in jpgs)
avih = struct.pack("<IIIIIIIIII4I", 1000000 // fps, maxsz * fps, 0, 0x10, n, 0, 1, maxsz, width, h, 0, 0, 0, 0)
strh = struct.pack("<4s4sIHHIIIIIIIIhhhh", b"vids", b"MJPG", 0, 0, 0, 0, 1, fps, 0, n, maxsz, 0xFFFFFFFF, 0, 0, 0, width, h)
strf = struct.pack("<IiiHH4sIiiII", 40, width, h, 1, 24, b"MJPG", width * h * 3, 0, 0, 0, 0)
hdrl = lst(b"hdrl", chunk(b"avih", avih) + lst(b"strl", chunk(b"strh", strh) + chunk(b"strf", strf)))
movi_data = b""
idx = b""
off = 4
for j in jpgs:
    c = chunk(b"00dc", j)
    idx += struct.pack("<4sIII", b"00dc", 0x10, off, len(j))
    off += len(c)
    movi_data += c
body = b"AVI " + hdrl + lst(b"movi", movi_data) + chunk(b"idx1", idx)
with open(out, "wb") as f:
    f.write(b"RIFF" + struct.pack("<I", len(body)) + body)
print(n, "frames", (width, h), fps, "fps", out)
