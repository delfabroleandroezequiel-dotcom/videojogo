extends SceneTree
# Piloto de las salas CuevaSalto1-5 con el jugador real y salto simple.
# uso: godot --headless --fixed-fps 60 --path . --script res://tools/salas/probar_plataformas.gd -- <caso>
const D := "res://scenes/world/Mapas/Cueva1/Plataformas/"
const S := ["", "CuevaSalto1_Quebradizas", "CuevaSalto2_Trampolines", "CuevaSalto3_RaizViajera", "CuevaSalto4_Pendulos", "CuevaSalto5_Vuelta", "../InteriorCuevaEspiralEsmeralda"]
# W x: caminar · J x: saltar y dirigir a x · P px, x: ir al trampolín px y dirigir a x · E s: esperar
# R nodo, x: quieto hasta que la raíz pase x · Y y: el piso pisado tiene que ser y
const RUTAS := {
	"espiral": [6, [["X", 440, 290], ["Y", 640], ["W", 410], ["J", 275], ["Y", 768], ["W", 345], ["Y", 896], ["W", 296], ["Y", 1024], ["W", 400], ["Y", 1184]]],
	"espiralcaida": [6, [["X", 440, 290], ["Y", 640], ["W", 250], ["W", 400], ["W", 220], ["W", 420], ["Y", 1184]]],
	"medir": [1, [["X", 1330, 300], ["M", 0]]],
	"1": [1, [["W", 270], ["J", 400], ["J", 560], ["W", 625], ["J", 790], ["W", 815], ["J", 950], ["W", 978], ["J", 1130], ["J", 1310], ["Y", 320], ["W", 1500]]],
	"1cofre": [1, [["X", 600, 340], ["W", 625], ["J", 790], ["W", 815], ["J", 950], ["W", 978], ["J", 1130], ["J", 985], ["Y", 256], ["E", 3.5], ["W", 1010], ["J", 1130], ["J", 1310], ["Y", 320]]],
	"1hoyo": [1, [["W", 350], ["Y", 448], ["W", 480], ["J", 550], ["Y", 384]]],
	"2": [2, [["P", 336, 480], ["Y", 576], ["W", 530], ["P", 688, 920], ["Y", 384], ["P", 1008, 1130], ["Y", 192], ["W", 1420]]],
	"2sierra": [2, [["Z", 1008, 1400]]],
	"2cofre": [2, [["P", 336, 130], ["Y", 544], ["W", 210], ["Y", 768]]],
	"3": [3, [["W", 304], ["R", "Raiz1", 505], ["J", 620], ["Y", 448], ["W", 752], ["R", "Raiz2", 880], ["J", 950], ["R", "Raiz2", 1040], ["J", 1116], ["R", "Raiz2", 1225], ["J", 1320], ["Y", 448], ["W", 1488], ["R", "Raiz3", 1580], ["W", 1700], ["Y", 256]]],
	"3cofre": [3, [["X", 680, 400], ["W", 752], ["R", "Raiz2", 880], ["J", 950], ["R", "Raiz2", 1040], ["J", 1116], ["R", "Raiz2", 1190], ["J", 1215], ["Y", 384], ["J", 1130], ["Y", 320], ["W", 1220], ["J", 1320], ["Y", 448]]],
	"4p1": [4, [["V", 555, 850, "W"]]], "4p2": [4, [["V2", 865, 995, 1335]]],
	"4s": [4, [["W", 435], ["J", 540], ["Y", 416]]],
	"4cofre": [4, [["X", 1450, 380], ["W", 1480], ["J", 1536], ["Y", 352], ["J", 1420], ["Y", 288]]],
	"5": [5, [["P", 336, 460], ["Y", 480], ["W", 565], ["J", 672], ["W", 705], ["J", 850], ["W", 885], ["J", 1010], ["Y", 480], ["W", 1136], ["R", "Raiz1", 1264], ["J", 1335], ["R", "Raiz1", 1445], ["J", 1520], ["Y", 480], ["W", 1600], ["Y", 704], ["E", 1.0], ["W", 430], ["Y", 704]]],
}
var caso := ""; var pasos := []; var k := 0; var f := 0; var t := 0; var jug: CharacterBody2D
var golpes := 0; var ant := Vector2.ZERO; var fase := 0; var malos := 0; var alto := 0.0; var x0 := 0.0; var vd := 0; var limpias := []; var sx_ant := 0.0

func _initialize() -> void:
	caso = OS.get_cmdline_user_args()[0]; pasos = RUTAS[caso][1].duplicate(true)
	change_scene_to_file(D + S[RUTAS[caso][0]] + ".tscn")

func _hacia(x: float) -> bool:
	Input.action_release("move_left"); Input.action_release("move_right")
	var dx := x - jug.global_position.x
	if absf(dx) < 5.0: return true
	Input.action_press("move_right" if dx > 0 else "move_left"); return false
func _soltar() -> void:
	for a in ["move_left", "move_right", "jump"]: Input.action_release(a)
func _fin(txt: String) -> bool:
	_soltar(); print("%s %s: %s  golpes=%d pos=%s" % ["OK   " if malos == 0 else "FALLA", caso, txt, golpes, jug.global_position.round()]); return true
func _sig() -> void:
	k += 1; t = 0; fase = 0; _soltar()

func _physics_process(_d: float) -> bool:
	f += 1
	if jug == null:
		if f < 90: return false
		jug = get_first_node_in_group("player"); jug.get_node("Stats").HitTaken.connect(func(_p): golpes += 1; print("    golpe en ", jug.global_position.round(), " v ", jug.velocity.round(), " t ", t, " fase ", fase, " sierra ", sx_ant))
		ant = jug.global_position; return false
	if k >= pasos.size(): return _fin("recorrido completo" + (" sin golpe %d/17: %s" % [limpias.size(), limpias] if vd > 0 else ""))
	var p: Array = pasos[k]; t += 1
	var pos := jug.global_position
	if p[0] in ["W", "J", "P", "R", "E"] and pos.distance_to(ant) > 45.0:
		malos += 1; return _fin("CAIDA en paso %d %s desde %s" % [k, p, ant.round()])
	ant = pos
	if t > 900: malos += 1; return _fin("TRABADO en paso %d %s" % [k, p])
	match p[0]:
		"X": jug.global_position = Vector2(p[1], p[2]); ant = jug.global_position; _sig()
		"W": if _hacia(p[1]) and jug.is_on_floor(): _sig()
		"E": if t > p[1] * 60: _sig()
		"R": if current_scene.get_node("Objetos/" + p[1]).position.x >= p[2]: _sig()
		"Y":
			if t > 12 and jug.is_on_floor():
				if absf(pos.y + 32.0 - p[1]) > 8.0: malos += 1; return _fin("piso %.0f, esperaba %s (paso %d)" % [pos.y + 32.0, p[1], k])
				_sig()
		"J":
			if t == 1: Input.action_press("jump")
			_hacia(p[1])
			if not jug.is_on_floor(): fase = 1
			elif fase == 1: _sig()
		"P":
			if fase == 0:
				_hacia(p[1])
				if t % 200 == 2 and jug.is_on_floor() and k > 0: Input.action_press("jump")
				if jug.velocity.y < -500.0: fase = 1; Input.action_release("jump")
			else:
				_hacia(p[2])
				if jug.is_on_floor(): _sig()
		"M":
			Input.action_press("move_right")
			if t == 30: Input.action_press("jump"); x0 = pos.x; alto = pos.y
			if t > 30 and jug.is_on_floor() and fase == 0: x0 = pos.x
			if not jug.is_on_floor(): fase = 1; alto = minf(alto, pos.y)
			elif fase == 1: return _fin("salto simple: alto %.0f largo %.0f" % [pos.y - alto, pos.x - x0])
		"Z":  # rebotar en el trampolín un rato y recién ahí salir hacia la sierra; en la cornisa, saltarla
			if fase == 0:
				_soltar(); jug.get_node("Stats").Heal(100); jug.global_position = Vector2(p[1], 300); jug.velocity = Vector2.ZERO; ant = jug.global_position; fase = 1; t = 1
			elif fase == 1:
				_hacia(p[1])
				if t > 60 + vd * 12 and jug.velocity.y < -550.0: fase = 2; t = 1; golpes = 0; x0 = 1.0
			elif fase == 2:
				# cae en el borde, espera quieto a que la sierra venga y la salta
				if x0 > 0.0: Input.action_release("jump")
				var sx: float = current_scene.get_node("Trampas/SierraBorde/Mover").global_position.x
				if x0 < 0.0: Input.action_press("move_right")
				elif _hacia(1110.0) and jug.is_on_floor() and sx < sx_ant and sx - pos.x < 110.0: Input.action_press("jump"); Input.action_press("move_right"); x0 = -1.0
				sx_ant = sx
				if pos.x > p[2] or t > 700 or pos.y > 330:
					print("  espera %.1f golpes %d pos %s" % [vd * 0.2, golpes, pos.round()])
					if golpes == 0 and pos.x > p[2]: limpias.append(snappedf(vd * 0.2, 0.1))
					vd += 1; fase = 0; t = 0
					if vd >= 17: golpes = 0; malos += int(limpias.is_empty()); _sig()
		"V", "V2":  # probar el péndulo con 17 esperas distintas (un ciclo entero, 3.4 s)
			if fase == 0:
				_soltar(); jug.get_node("Stats").Heal(100); jug.global_position = Vector2(p[1], 380); jug.velocity = Vector2.ZERO; ant = jug.global_position; fase = 1; t = 1; golpes = 0
			elif fase == 1 and t > 150 + vd * 12:
				golpes = 0; fase = 2; t = 1
				if p[0] == "V2" or p[3] == "J": Input.action_press("jump")
			elif fase == 2:
				var lleg := _hacia(p[2])
				if t > 14 and jug.is_on_floor() and (lleg or p[0] == "V2"):
					if p[0] == "V2": fase = 3; t = 1; _soltar()
					else: fase = 4
				elif t > 240: golpes += 1; fase = 4
			elif fase == 3:
				Input.action_press("move_right")
				if pos.x > 1236.0 and jug.is_on_floor(): Input.action_press("jump")
				if pos.x > 1330.0 and jug.is_on_floor(): fase = 4
				if false and (_hacia(p[3]) and t > 14 and jug.is_on_floor()): fase = 4
				elif t > 240: golpes += 1; fase = 4
			elif fase == 4:
				print("  espera %.1f golpes %d pos %s" % [vd * 0.2, golpes, pos.round()])
				if golpes == 0 and absf(pos.x - p[3 if p[0] == "V2" else 2]) < 90: limpias.append(snappedf(vd * 0.2, 0.1))
				vd += 1; fase = 0; t = 0
				if vd >= 17: golpes = 0; malos += int(limpias.is_empty()); _sig()
	return false
