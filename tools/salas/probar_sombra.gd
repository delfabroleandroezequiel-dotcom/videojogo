extends SceneTree
# Piloto de CuevaSalto6_Sombra: jugador real, salto simple. Barre momentos de salida y esperas en el aire.
# uso: godot --headless --fixed-fps 60 --path . --script res://tools/salas/probar_sombra.gd -- <a|b|cofre|quieto> [parte] [partes]
const ESC := "res://scenes/world/Mapas/Cueva1/Plataformas/CuevaSalto6_Sombra.tscn"
# por trampolín: nodo; la espera (s) antes de salir de él sale de la grilla
const RUTA := {"a": ["T1", "T2", "T3", "T4", 1160.0], "b": ["T5Movil", "T5Movil", "T6", "T7", "T8", 1900.0], "cofre": ["T5Movil", "T5Movil", "T6", "T7", "T9Cofre", 1240.0], "quieto": ["T1", "T1", "T1", "T1", 376.0],
	"c": ["T10", "T11", "T12", "T13", 3020.0], "d": ["T14", "T15", "T16Movil", 3980.0], "e": ["T17", "T18", "T19", "T20", 4530.0], "g": ["T21Movil", "T22Movil", "T23", 5560.0], "g2": ["T21Movil", "T21Movil", "T22Movil", "T23", 5560.0], "g3": ["T21Movil", "T22Movil", "T22Movil", "T23", 5560.0]}
const INICIO := {"a": Vector2(262, 990), "b": Vector2(1262, 766), "cofre": Vector2(1262, 766), "quieto": Vector2(262, 990), "c": Vector2(2158, 318), "d": Vector2(3118, 414), "e": Vector2(4078, 958), "g": Vector2(4654, 414), "g2": Vector2(4654, 414), "g3": Vector2(4654, 414)}
const CICLO := {"a": 156, "b": 192, "cofre": 192, "quieto": 156, "c": 209, "d": 206, "e": 472, "g": 180, "g2": 180, "g3": 180}
const PASO := {"e": 24}
var modo := ""; var casos := []; var n := -1; var f := 0; var t := 0; var fase := 0; var jug: CharacterBody2D
var hop := 0; var reloj := 0; var golpe := ""; var ok := 0; var donde := {}; var vy := 0.0; var esperas := []; var buenas := []; var espera := 0

func _initialize() -> void:
	var a := OS.get_cmdline_user_args(); modo = a[0]
	var parte := int(a[1]) if a.size() > 1 else 0; var partes := int(a[2]) if a.size() > 2 else 1
	var todas := []
	var g: Array = {"a": [[0.0], [0.0], [0.0, 0.08, 0.16, 0.24, 0.32], [0.0, 0.1, 0.2], [0.0, 0.1]], "b": [[0.0], [0.0], [0.0, 0.15], [0.0], [0.0, 0.1], [0.0, 0.1, 0.2, 0.3]],
		"cofre": [[0.0], [0.0], [0.0, 0.15], [0.0], [0.0, 0.15], [0.0, 0.2]], "quieto": [[0.0], [0.0], [0.0], [0.0], [0.0]],
		"c": [[0.0], [0.0, 0.15], [0.0, 0.15], [0.0, 0.15], [0.0]], "d": [[0.0], [0.0, 0.3, 0.4, 0.5, 0.6], [0.0, 0.3], [0.0, 0.2]],
		"e": [[0.0], [0.0, 0.12], [0.0, 0.12], [0.0, 0.12], [0.0]], "g": [[0.0], [0.0, 0.2], [0.0, 0.2], [0.0, 0.1, 0.2, 0.3]], "g2": [[0.0], [0.0], [0.0, 0.2], [0.0, 0.2], [0.1, 0.2, 0.3]], "g3": [[0.0], [0.0, 0.2], [0.0], [0.0, 0.2], [0.1, 0.2, 0.3]]}[modo]
	for q in (range(0, CICLO[modo], PASO.get(modo, 12)) if modo != "quieto" else [0]): todas.append([q])
	for op in g:
		var sig := []
		for c in todas: for x in op: sig.append(c + [x])
		todas = sig
	for i in todas.size(): if i % partes == parte: casos.append(todas[i])
	seed(5 + parte); change_scene_to_file(ESC)

func _soltar() -> void:
	for a in ["move_left", "move_right", "jump"]: Input.action_release(a)
func _hacia(x: float) -> void:
	Input.action_release("move_left"); Input.action_release("move_right")
	var dx := x - jug.global_position.x
	if absf(dx) > 4.0: Input.action_press("move_right" if dx > 0 else "move_left")
func _px(i: int) -> float:
	var r = RUTA[modo][i]
	return r if r is float else current_scene.get_node("Objetos/" + r).global_position.x

func _cierra(res: String) -> void:
	if res == "BIEN": ok += 1; buenas.append(casos[n])
	else: donde[res] = donde.get(res, 0) + 1
	fase = 0; t = 0; _soltar()

func _physics_process(_d: float) -> bool:
	f += 1
	if jug == null:
		if f < 60: return false
		jug = get_first_node_in_group("player")
		jug.get_node("Stats").HitTaken.connect(func(_p): if golpe == "": golpe = "golpe tras %s en (%d,%d)" % [RUTA[modo][hop - 1] if hop > 0 else "inicio", int(jug.global_position.x / 40) * 40, int(jug.global_position.y / 40) * 40])
	t += 1; var pos := jug.global_position; var v := jug.velocity.y
	match fase:
		0:
			if t == 1:
				n += 1; espera = randi() % int(CICLO[modo])
				if n >= casos.size():
					print("RES %s: %d de %d limpias" % [modo, ok, casos.size()])
					for k in donde: print("#  ", donde[k], " x ", k)
					print("#  buenas ", buenas.slice(0, 40)); return true
			jug.get_node("Stats").Heal(100); jug.global_position = INICIO[modo]; jug.velocity = Vector2.ZERO
			if t > 45: fase = 1; t = 0
		1:
			if t > 20 + espera:  # momento de salida repartido, sin depender de cuánto dura justo el ciclo
				fase = 2; t = 0; hop = 0; golpe = ""; reloj = 0; Input.action_press("jump")
		2:
			reloj += 1
			if hop == 0 or reloj > int(casos[n][hop + 1] * 60): _hacia(_px(hop))
			else: _hacia(_px(hop - 1) if modo != "quieto" else 376.0)
			if t > 10 and hop < RUTA[modo].size() - 1 and vy > -60.0 and v < -450.0:
				var cual := _px(hop)
				if absf(cual - pos.x) < 50.0: hop += 1; reloj = 0
			if golpe != "": _cierra(golpe)
			elif t > 60 and jug.is_on_floor():
				_cierra("BIEN" if hop == RUTA[modo].size() - 1 and absf(pos.x - _px(hop)) < 60.0 else "piso en %s tras %d" % [pos.round(), hop])
			elif t > 700: _cierra("trabado tras %d %s" % [hop, pos.round()])
	vy = v
	return false
