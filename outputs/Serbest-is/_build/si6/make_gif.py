"""Frames (BMP, white background) -> one cropped, looping GIF. usage: make_gif.py <framesDir> <out.gif> [width]"""
import sys, glob
from PIL import Image, ImageChops

src, out = sys.argv[1], sys.argv[2]
width = int(sys.argv[3]) if len(sys.argv) > 3 else 760
files = sorted(glob.glob(src + "/f*.bmp"))
frames = [Image.open(f).convert("RGB") for f in files]
# common bounding box of everything non-white over all frames
box = None
for im in frames:
    bb = ImageChops.difference(im, Image.new("RGB", im.size, (255, 255, 255))).point(lambda v: 255 if v > 12 else 0).getbbox()
    if bb:
        box = bb if box is None else (min(box[0], bb[0]), min(box[1], bb[1]), max(box[2], bb[2]), max(box[3], bb[3]))
pad = 20
box = (max(box[0] - pad, 0), max(box[1] - pad, 0), min(box[2] + pad, frames[0].width), min(box[3] + pad, frames[0].height))
h = round((box[3] - box[1]) * width / (box[2] - box[0]))
small = [im.crop(box).resize((width, h), Image.LANCZOS) for im in frames]
pal = small[0].quantize(colors=128, method=Image.Quantize.MEDIANCUT)
q = [im.quantize(palette=pal, dither=Image.Dither.NONE) for im in small]
q[0].save(out, save_all=True, append_images=q[1:], duration=80, loop=0, optimize=True)
print(len(files), "frames", box, (width, h), out)
