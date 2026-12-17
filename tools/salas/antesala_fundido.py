"""Le pone a AntesalaArana el fundido de negro de la caída (FundidoPorAltura): arranca negro en
lo alto del pozo y se aclara al llegar a la galería, así no choca el cambio de arte de la cueva
vieja (InteriorCueva7) a la mina. Idempotente. Uso: antesala_fundido.py <AntesalaArana.tscn>"""
import sys
f = sys.argv[1]; t = open(f, encoding="utf-8").read()
if 'name="FundidoCaida"' not in t:
    ext = '[ext_resource type="Script" path="res://scripts/world/FundidoPorAltura.cs" id="fundido"]\n'
    i = t.index("\n[", t.rindex("[ext_resource")) + 1
    t = t[:i] + ext + t[i:]
    t = t.rstrip("\n") + '\n\n[node name="FundidoCaida" type="Node" parent="."]\nscript = ExtResource("fundido")\nYNegro = -800.0\nYClaro = -300.0\n'
    open(f, "w", encoding="utf-8", newline="\n").write(t)
print("fundido ok")
