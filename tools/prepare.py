"""Generate all embedded media from the original clip. Requires pillow, numpy, imageio-ffmpeg."""
from pathlib import Path
import gzip
import io
import subprocess
import struct
import wave

import imageio_ffmpeg
import numpy as np
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "src" / "Assets"
OUT.mkdir(exist_ok=True)


def decode(*args):
    return subprocess.check_output([
        imageio_ffmpeg.get_ffmpeg_exe(), "-loglevel", "error", "-i",
        str(ROOT / "Media" / "Foxy Jumpscare.mp4"), *args, "pipe:1"
    ])


def remove_green(rgb):
    # The source contains a 4:3 animation inside a 16:9 matte with dark scanlines.
    r, g, b = rgb[2:-2, 80:560].astype(np.float32).transpose(2, 0, 1)
    excess = g - np.maximum(r, b)
    a = np.clip((210 - excess) / 196, 0, 1)
    # Suppress spill and the pale contour from chroma subsampling.
    g = np.minimum(g, np.maximum(r, b) + 2)
    return np.dstack((b*a, g*a, r*a, 255*a)).round().astype(np.uint8)


def prepare_clip():
    raw = decode("-an", "-vf", "scale=in_color_matrix=bt709", "-pix_fmt", "rgb24", "-f", "rawvideo")
    frames = np.frombuffer(raw, np.uint8).reshape(-1, 360, 640, 3)
    assert len(frames) == 26, "Check the frame rate and dimensions of the source clip"
    pcm = decode("-vn", "-ac", "2", "-ar", "44100", "-f", "s16le")
    audio = io.BytesIO()
    with wave.open(audio, "wb") as w:
        w.setparams((2, 2, 44100, 0, "NONE", ""))
        w.writeframes(pcm)
    with gzip.open(OUT / "clip.gz", "wb", compresslevel=6) as out:
        out.write(struct.pack("<5I", 480, 356, len(frames), 30000, 1001))
        for frame in frames:
            out.write(remove_green(frame).tobytes())
        out.write(audio.getvalue())


def fox_icon(paused):
    # Original pixel art for the taskbar, large window icon and notification area.
    art = [
        ".kkk........kkk.",
        "krrrkk....kkrrrk",
        "krpprk.rr.krpprk",
        "krpprrrrrrrrpprk",
        ".krrrroooorrrrk.",
        "..krrroooorrrk..",
        "..kkkrrrorrkkk..",
        ".krrkkkrorkkrrk.",
        "krrkkkkrorkyykrk",
        ".krkkkkrorkywkk.",
        "krrokkrooorroork",
        ".kdoowwkkwwoodk.",
        "..kdwwwkkwwwdk..",
        "...kkwkkkkwkk...",
        ".....kwddwk.....",
        "......kkkk......",
    ]
    colors = dict(k="#1a131b",r="#f55437",o="#ff8851",d="#aa3428",
                  p="#74252a",y="#ffcf4c",w="#fff1cd")
    if paused:
        colors.update(r="#94949c",o="#c1c1c7",d="#727278",p="#55555d",y="#dadadd",w="#ececef")
    icon = Image.new("RGBA", (16,16))
    pen = ImageDraw.Draw(icon)
    for y, row in enumerate(art):
        assert len(row) == 16
        for x, token in enumerate(row):
            if token != ".":
                pen.point((x,y), fill=colors[token])
    sizes = [16, 20, 24, 32, 40, 48, 64, 128, 256]
    versions = [icon.resize((n,n), Image.Resampling.NEAREST) for n in sizes]
    versions[-1].save(OUT / ("off.ico" if paused else "fox.ico"),
                      sizes=[v.size for v in versions], append_images=versions[:-1])
    if not paused:
        versions[-1].save(OUT / "fox.png")


if __name__ == "__main__":
    prepare_clip()
    fox_icon(False)
    fox_icon(True)
