"""Ogg Vorbis -> numbers, and numbers -> IMA ADPCM, with libsndfile. Its library stands in the environment as SNDFILE."""
import ctypes as C, io, os
import numpy as np
N = C.c_int64; V = C.c_void_p
class Info(C.Structure): _fields_ = [('frames', N), ('rate', C.c_int), ('channels', C.c_int), ('format', C.c_int), ('sections', C.c_int), ('seekable', C.c_int)]
LEN, SEEK, MOVE, TELL = C.CFUNCTYPE(N, V), C.CFUNCTYPE(N, N, C.c_int, V), C.CFUNCTYPE(N, V, N, V), C.CFUNCTYPE(N, V)
class IO(C.Structure): _fields_ = [('len', LEN), ('seek', SEEK), ('read', MOVE), ('write', MOVE), ('tell', TELL)]
L = C.CDLL(os.environ['SNDFILE']); L.sf_open_virtual.restype = V; L.sf_open_virtual.argtypes = [C.POINTER(IO), C.c_int, C.POINTER(Info), V]; L.sf_close.argtypes = [V]; L.sf_strerror.restype = C.c_char_p; L.sf_strerror.argtypes = [V]
for n in ('sf_readf_float', 'sf_writef_short'): f = getattr(L, n); f.restype = N; f.argtypes = [V, V, N]
def _io(b):
    def read(p, n, _): d = b.read(n); C.memmove(p, d, len(d)); return len(d)
    return IO(LEN(lambda _: len(b.getbuffer())), SEEK(lambda o, w, _: b.seek(o, w)), MOVE(read), MOVE(lambda p, n, _: b.write(C.string_at(p, n))), TELL(lambda _: b.tell()))
def _open(b, mode, info):
    v = _io(b); h = L.sf_open_virtual(C.byref(v), mode, C.byref(info), None)
    if not h: raise ValueError(L.sf_strerror(None).decode())
    return h, v   # v must outlive h
def vorbis(ogg):
    """-> samples x channels, float32, channels in the file's own order"""
    i = Info(); h, v = _open(io.BytesIO(ogg), 0x10, i); got = []
    while True:
        a = np.zeros((1 << 16, i.channels), '<f4'); n = L.sf_readf_float(h, a.ctypes.data, len(a))
        if n <= 0: break
        got.append(a[:n])
    L.sf_close(h); return np.concatenate(got) if got else np.zeros((0, i.channels), '<f4')
def adpcm(x):
    """samples x channels of -1 to 1 -> a .wav with blocks of 1024 bytes a channel"""
    a = np.clip(np.rint(np.asarray(x, dtype=np.float64) * 32768), -32768, 32767).astype('<i2'); a = np.ascontiguousarray(a)
    b = io.BytesIO(); h, v = _open(b, 0x20, Info(rate=32000, channels=a.shape[1], format=0x010012))  # libsndfile chooses the block by the rate; the real one is kept elsewhere
    assert L.sf_writef_short(h, a.ctypes.data, len(a)) == len(a); L.sf_close(h); return b.getvalue()
