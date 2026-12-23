"""Blender writes absolute folders (with the Windows user name) into every .blend. The repository is public: run this after save.py, before a commit.
Needs Blender's own Python (it knows zstd):  <Blender>/5.3/python/bin/python.exe Tools/blender/scrub.py [scapes.blend]"""
import os, re
import sys
P = os.path.join(os.path.dirname(os.path.abspath(__file__)), sys.argv[1] if len(sys.argv) > 1 else "terrarium.blend")
raw = open(P, "rb").read()
try:
    import io, zstandard as z
    data = z.ZstdDecompressor().stream_reader(io.BytesIO(raw), read_across_frames=True).read()
    pack = lambda d: z.ZstdCompressor(level=12).compress(d)
except ImportError:
    from compression import zstd as z
    data = z.decompress(raw)
    pack = lambda d: z.compress(d, 12)
b = bytearray(data)
found = list(re.finditer(rb"[A-Z]:[\\/][^\0]{8,250}\0", data))
for m in found:
    if re.match(rb"[A-Z]:[\\/][ -~]+\0$", m.group()):
        b[m.start():m.end()] = b"//" + b"\0" * (m.end() - m.start() - 2)
        print("removed", m.group()[:-1].decode())
if bytes(b) != data:
    open(P, "wb").write(pack(bytes(b)))
print("clean:", b"\\Users\\" not in b)
