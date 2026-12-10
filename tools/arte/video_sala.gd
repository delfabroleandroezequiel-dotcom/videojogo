extends SceneTree
# Recorrido de camara por una sala, para grabar con --write-movie (preview en video).
# Uso: godot --path . --write-movie out.avi --fixed-fps 30 --script res://tools/arte/video_sala.gd -- <res://sala.tscn> [velocidad] [res://arte.tscn]
# Recorre la sala en zigzag por filas (como render_sala.gd), a zoom 1.5. El jugador va invisible
# pegado a la camara para que la vida reaccione (murcielagos que se espantan). Enemigos y trampas
# quedan quietos para que nadie persiga al jugador invisible. Los primeros 4 s son carga: recortarlos.

const ARRANQUE := 120
var escena := ""
var velocidad := 240.0
var frame := 0
var cam: Camera2D
var jugador: Node2D
var camino: Array[Vector2] = []
var tramo := 0
var pausa := 0.0
var arte := ""

func _initialize() -> void:
	var a := OS.get_cmdline_user_args()
	escena = a[0]
	if a.size() > 1: velocidad = float(a[1])
	if a.size() > 2: arte = a[2]  # overlay opcional, como render_sala.gd (para salas sin enchufar)
	root.size = Vector2i(1152, 648)
	change_scene_to_file(escena)

func _process(d: float) -> bool:
	frame += 1
	if frame < ARRANQUE:
		return false
	if frame == ARRANQUE:
		_preparar()
		return false
	if pausa > 0.0:
		pausa -= d
		return false
	if tramo >= camino.size() - 1:
		return true
	var destino := camino[tramo + 1]
	var paso := velocidad * d
	if cam.global_position.distance_to(destino) <= paso:
		cam.global_position = destino
		tramo += 1
		pausa = 0.6
	else:
		cam.global_position += (destino - cam.global_position).normalized() * paso
	if jugador:
		jugador.global_position = cam.global_position + Vector2(0, 60)
	return false

func _preparar() -> void:
	var sala := current_scene
	if arte != "":
		var v := sala.get_node_or_null("Visible")
		if v: v.visible = false
		sala.add_child(load(arte).instantiate())
		var fm := sala.get_node_or_null("FondoMina")
		if fm: fm.modulate = Color(0.85, 0.85, 0.92, 1)
	var z := root.get_node_or_null("ZoneTitle")
	if z: z.set("visible", false)
	for c in _todas(root):
		if c is Camera2D:
			c.enabled = false
	for n in ["Enemigos", "Trampas"]:
		var g := sala.get_node_or_null(n)
		if g: g.process_mode = Node.PROCESS_MODE_DISABLED
	jugador = sala.get_node_or_null("Player")
	if jugador:
		jugador.process_mode = Node.PROCESS_MODE_DISABLED
		jugador.visible = false
	var l: int = sala.get("CameraLimitLeft")
	var r: int = sala.get("CameraLimitRight")
	var t: int = sala.get("CameraLimitTop")
	var b: int = sala.get("CameraLimitBottom")
	var hw := 384.0
	var hh := 216.0
	var y := t + hh
	var fila := 0
	while true:
		var xa := l + hw
		var xb: float = max(xa, r - hw)
		var yy: float = min(y, b - hh)
		if fila % 2 == 0:
			camino.append(Vector2(xa, yy)); camino.append(Vector2(xb, yy))
		else:
			camino.append(Vector2(xb, yy)); camino.append(Vector2(xa, yy))
		if y + hh >= b: break
		y += hh * 1.6
		fila += 1
	cam = Camera2D.new()
	cam.zoom = Vector2(1.5, 1.5)
	sala.add_child(cam)
	cam.make_current()
	cam.global_position = camino[0]
	pausa = 1.0
	print("CAMINO ", camino.size())

func _todas(n: Node) -> Array:
	var out := [n]
	for c in n.get_children():
		out.append_array(_todas(c))
	return out
