extends SceneTree
# Une los polígonos sólidos de una sala (bloques + rampas) en contornos.
# Uso: godot --headless --path . --script tools/arte/unir_contornos.gd -- <entrada.json> <salida.json>
# entrada: [[x,y,x,y,...], ...]   salida: [{"hueco": bool, "p": [x,y,...]}, ...]

func _initialize() -> void:
	var a := OS.get_cmdline_user_args()
	var datos: Array = JSON.parse_string(FileAccess.get_file_as_string(a[0]))
	var exteriores: Array[PackedVector2Array] = []
	var huecos: Array[PackedVector2Array] = []
	for d in datos:
		var p := PackedVector2Array()
		for i in range(0, d.size(), 2):
			p.append(Vector2(d[i], d[i + 1]))
		# Unir con todo lo que ya hay: lo que se toque se funde en uno.
		var actual := p
		var quedan: Array[PackedVector2Array] = []
		for e in exteriores:
			var r := Geometry2D.merge_polygons(actual, e)
			var exts := r.filter(func(q): return not Geometry2D.is_polygon_clockwise(q))
			if exts.size() == 1:
				actual = exts[0]
				for q in r:
					if Geometry2D.is_polygon_clockwise(q): huecos.append(q)
			else:
				quedan.append(e)
		quedan.append(actual)
		exteriores = quedan
	# Los huecos pueden quedar viejos si otra pieza los tapó después: se validan afuera.
	var out := []
	for e in exteriores:
		out.append({"hueco": false, "p": _plano(e)})
	for h in huecos:
		out.append({"hueco": true, "p": _plano(h)})
	var f := FileAccess.open(a[1], FileAccess.WRITE)
	f.store_string(JSON.stringify(out))
	f.close()
	print("exteriores ", exteriores.size(), " huecos ", huecos.size())
	quit()

func _plano(p: PackedVector2Array) -> Array:
	var o := []
	for v in p:
		o.append(v.x); o.append(v.y)
	return o
