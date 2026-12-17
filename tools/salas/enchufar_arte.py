"""Engancha <sala>_Arte.tscn en una sala recién exportada (las mismas ediciones que N01-N08).
uso: python enchufar_arte.py <sala.tscn> ..."""
import re, sys, os
RAIZ = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
for p in sys.argv[1:]:
    rel = os.path.relpath(os.path.abspath(p), RAIZ).replace("\\", "/")
    n = rel.split("/")[-1][:-5]; carpeta = rel.rsplit("/", 1)[0]
    s = open(p, encoding="utf-8").read()
    if 'id="arte"' in s: print("ya estaba", n); continue
    ext = list(re.finditer(r'\[ext_resource [^\n]*\n', s))[-1]
    s = s[:ext.end()] + f'[ext_resource type="PackedScene" path="res://{carpeta}/{n}_Arte.tscn" id="arte"]\n' + s[ext.end():]
    m = re.search(r'\[node name="Visible"[^\n]*\]\n', s); s = s[:m.end()] + 'visible = false\n' + s[m.end():]
    nxt = s.index('\n[node ', m.end()); s = s[:nxt + 1] + '[node name="Arte" parent="." instance=ExtResource("arte")]\n\n' + s[nxt + 1:]
    s = s.replace('modulate = Color(0.55, 0.55, 0.62, 1)', 'modulate = Color(0.85, 0.85, 0.92, 1)')
    open(p, "w", encoding="utf-8", newline="\n").write(s); print("enchufada", n)
