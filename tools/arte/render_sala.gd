extends SceneTree
# Uso: godot --path <proyecto> --script render_sala.gd -- <res://escena.tscn> <dir_salida> [x,y;x,y;...]
# Carga la sala como en el juego, apaga las camaras del jugador, pone una propia
# (zoom 1.5 = lo que ve el jugador) y guarda un PNG por posicion.

var escena := ""
var salida := ""
var puntos: Array[Vector2] = []
var frame := 0
var idx := 0
var cam: Camera2D
var espera := 0
var arte := ""

func _initialize() -> void:
	var a := OS.get_cmdline_user_args()
	escena = a[0]
	salida = a[1]
	if a.size() > 3: arte = a[3]
	if a.size() > 2 and a[2] != "auto":
		for p in a[2].split(";"):
			var xy := p.split(",")
			puntos.append(Vector2(float(xy[0]), float(xy[1])))
	root.size = Vector2i(1152, 648)
	change_scene_to_file(escena)

func _process(_d: float) -> bool:
	frame += 1
	if frame == 120:
		var sala := current_scene
		for n in ["ZoneTitle"]:
			var z := root.get_node_or_null(n)
			if z: z.set("visible", false)
		for c in _todas(root):
			if c is Camera2D:
				c.enabled = false
		if arte != "":
			var v := sala.get_node_or_null("Visible")
			if v: v.visible = false
			sala.add_child(load(arte).instantiate())
			var fm := sala.get_node_or_null("FondoMina")
			if fm and OS.get_environment("FONDO_MOD") != "":
				var k := float(OS.get_environment("FONDO_MOD"))
				fm.modulate = Color(k, k, k * 1.08, 1)
		# SIN_OSCURIDAD=1 apaga los CanvasModulate (para revisar el arte con luz pareja);
		# QUITAR="NodoA,NodoB" saca nodos de la sala (cinematicas, barreras de veneno...).
		if OS.get_environment("SIN_OSCURIDAD") == "1":
			for c in _todas(sala):
				if c is CanvasModulate: c.visible = false
		for q in OS.get_environment("QUITAR").split(",", false):
			var nq := sala.get_node_or_null(q)
			if nq: nq.queue_free()
		var j := sala.get_node_or_null("Player")
		if j:
			j.process_mode = Node.PROCESS_MODE_DISABLED
		cam = Camera2D.new()
		cam.zoom = Vector2(1.5, 1.5)
		sala.add_child(cam)
		cam.make_current()
		if puntos.is_empty():
			var l: int = sala.get("CameraLimitLeft")
			var r: int = sala.get("CameraLimitRight")
			var t: int = sala.get("CameraLimitTop")
			var b: int = sala.get("CameraLimitBottom")
			var hw := 384.0
			var hh := 216.0
			var y := t + hh
			while true:
				var x := l + hw
				while true:
					puntos.append(Vector2(min(x, r - hw), min(y, b - hh)))
					if x + hw >= r: break
					x += hw * 2
				if y + hh >= b: break
				y += hh * 2
		print("PUNTOS ", puntos.size())
	if frame > 120 and idx < puntos.size():
		if espera == 0:
			cam.global_position = puntos[idx]
			cam.reset_smoothing()
			espera = 1
		elif espera < 8:
			espera += 1
		else:
			var img := root.get_texture().get_image()
			# hdr_2d=true: la imagen viene en lineal (float); sin convertir sale mas oscura que el juego
			if img.get_format() in [Image.FORMAT_RGBAH, Image.FORMAT_RGBAF, Image.FORMAT_RGBH, Image.FORMAT_RGBF]:
				img.convert(Image.FORMAT_RGBA8)
				img.linear_to_srgb()
			if frame == 129 and idx == 0: print("FORMATO ", img.get_format())
			var f := "%s/toma_%02d_%d_%d.png" % [salida, idx, int(puntos[idx].x), int(puntos[idx].y)]
			img.save_png(f)
			print("GUARDADA ", f)
			idx += 1
			espera = 0
	if frame > 120 and idx >= puntos.size():
		return true
	return false

func _todas(n: Node) -> Array:
	var out := [n]
	for c in n.get_children():
		out.append_array(_todas(c))
	return out
