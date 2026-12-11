extends SceneTree
# Graba una cinemática como la ve el jugador: carga la sala, pone al jugador en (x, y), deja
# correr el juego con SU cámara y guarda un PNG cada <cada> cuadros. Sirve para revisar
# encuadre y ritmo antes de mostrarla (Diseno/Cinematicas.md, paso 4 "blocking").
# Uso (sin --headless, necesita dibujar):
#   godot --path <proyecto> --script tools/arte/render_cinematica.gd -- <res://escena.tscn> <dir_salida> <x,y> [cada=30] [total=1200]

var escena := ""
var salida := ""
var inicio := Vector2.ZERO
var cada := 30
var total := 1200
var frame := 0
var n := 0

func _initialize() -> void:
	var a := OS.get_cmdline_user_args()
	escena = a[0]
	salida = a[1]
	var xy := a[2].split(",")
	inicio = Vector2(float(xy[0]), float(xy[1]))
	if a.size() > 3: cada = int(a[3])
	if a.size() > 4: total = int(a[4])
	root.size = Vector2i(1280, 720)
	change_scene_to_file(escena)

func _process(_d: float) -> bool:
	frame += 1
	if frame == 3:
		var j := current_scene.get_node_or_null("Player")
		if j:
			j.global_position = inicio
			var cam := j.get_node_or_null("Camera2D")
			if cam: cam.reset_smoothing()
		var z := root.get_node_or_null("ZoneTitle")
		if z: z.set("visible", false)
	if frame > 3 and frame % cada == 0:
		var img := root.get_texture().get_image()
		# hdr_2d=true: la imagen viene en lineal; sin convertir sale más oscura que el juego.
		if img.get_format() in [Image.FORMAT_RGBAH, Image.FORMAT_RGBAF, Image.FORMAT_RGBH, Image.FORMAT_RGBF]:
			img.convert(Image.FORMAT_RGBA8)
			img.linear_to_srgb()
		img.save_png("%s/cuadro_%03d.png" % [salida, n])
		n += 1
	return frame >= total
