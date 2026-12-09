"""Word timestamps of a narration take: py words.py toma1.mp3 out.tsv"""
import sys, subprocess, numpy as np
from faster_whisper import WhisperModel
FF = r"C:\Users\delfa\Downloads\ffmpeg.exe"
audio = np.frombuffer(subprocess.run([FF, "-v", "error", "-i", sys.argv[1], "-ac", "1", "-ar", "16000", "-f", "f32le", "-"],
                                     capture_output=True, check=True).stdout, np.float32)
m = WhisperModel("medium", device="cpu", compute_type="int8")
segs, _ = m.transcribe(audio, language="es", word_timestamps=True)
with open(sys.argv[2], "w", encoding="utf-8") as fh:
    for s in segs:
        for w in s.words:
            fh.write(f"{w.start:.3f}\t{w.end:.3f}\t{w.word.strip()}\n")
