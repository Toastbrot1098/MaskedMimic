import os, time
import numpy as np
import librosa, noisereduce as nr, soundfile as sf

from .config import BASE

VOICES = os.path.join(BASE, "voices")
REF_RATE = 22050


def _dir(pid):
    safe = "".join(c for c in pid if c.isalnum() or c in "-_") or "unknown"
    path = os.path.join(VOICES, safe, "clips")
    os.makedirs(path, exist_ok=True)
    return path


def add_clip(pid, wav_bytes: bytes) -> str:
    path = os.path.join(_dir(pid), "%d.wav" % int(time.time() * 1000))
    with open(path, "wb") as f:
        f.write(wav_bytes)
    return path


def clip_paths(pid):
    d = _dir(pid)
    return sorted(os.path.join(d, f) for f in os.listdir(d) if f.endswith(".wav"))


def seconds(pid) -> float:
    total = 0.0
    for p in clip_paths(pid):
        try:
            info = sf.info(p)
            total += info.frames / info.samplerate
        except Exception:
            pass
    return total


def build_reference(pid, max_seconds=60):
    """Saeubert alle Clips (Rauschen, lange Pausen), haengt sie aneinander und liefert 22,05 kHz Audio."""
    pieces, total = [], 0.0
    gap = np.zeros(int(0.15 * REF_RATE), dtype=np.float32)
    for p in clip_paths(pid):
        y, _ = librosa.load(p, sr=REF_RATE, mono=True)
        if len(y) < REF_RATE:  # unter 1 s ignorieren
            continue
        y = nr.reduce_noise(y=y, sr=REF_RATE, stationary=True, prop_decrease=0.8)
        for a, b in librosa.effects.split(y, top_db=35, frame_length=1024, hop_length=256):
            seg = y[a:b]
            pieces.append(seg)
            pieces.append(gap)
            total += len(seg) / REF_RATE
        if total >= max_seconds:
            break
    if not pieces:
        return None
    audio = np.concatenate(pieces)[: int(max_seconds * REF_RATE)]
    peak = float(np.max(np.abs(audio)))
    return (audio / peak * 0.9).astype(np.float32) if peak > 0 else audio


def reference_path(pid):
    return os.path.join(os.path.dirname(_dir(pid)), "reference.wav")