extends SceneTree
# Desierto: llegadas (cada salida deja al jugador parado y fuera de otra salida) y saltos con el jugador real.
# uso: godot --headless --fixed-fps 60 --path . --script res://tools/salas/probar_desierto.gd -- llegadas|<Sala>
const D := "res://scenes/world/Mapas/Desierto/"
const N := ["Desierto01_Linde", "Desierto02_Oasis", "Desierto03_Canon", "Desierto04_Tormenta", "Desierto05_Escalinata"]
# [columna inicio, fila parado, columna destino, fila destino, saltos, nombre]
const SALTOS := {
	"Desierto01_Linde": [[13, 19, 16, 14, 2, "a la losa alta"], [18, 14, 23, 11, 2, "a la roca alta"], [30, 11, 36, 11, 2, "losa 35"], [38, 11, 43, 10, 2, "losa 42"], [44, 10, 50, 9, 2, "cofre alto"], [68, 19, 78, 19, 2, "movediza larga de un salto"], [70, 19, 73, 15, 2, "losa sobre movediza"], [74, 15, 78, 12, 2, "nicho"]],
	"Desierto02_Oasis": [[29, 21, 33, 16, 2, "losa 1"], [35, 16, 38, 13, 2, "losa 2"], [39, 13, 43, 9, 2, "cornisa de la reja"], [7, 19, 10, 14, 2, "losa mirador"], [12, 14, 17, 11, 2, "mirador"]],
	"Desierto03_Canon": [[18, 24, 23, 27, 1, "al pilar"], [44, 30, 49, 35, 1, "al fondo"], [15, 36, 18, 31, 2, "salir de la cueva"], [19, 31, 23, 27, 2, "volver al pilar"], [23, 27, 18, 24, 2, "vuelta a la losa 25"], [18, 24, 12, 21, 2, "vuelta a la entrada"], [48, 35, 43, 30, 2, "vuelta al pilar este"], [66, 7, 59, 8, 2, "alto 1"], [56, 8, 50, 9, 2, "alto 2"], [48, 9, 42, 9, 2, "alto 3"], [37, 9, 31, 9, 2, "alto 4"], [29, 9, 24, 8, 2, "alto 5"], [22, 8, 17, 9, 2, "alto 6"], [15, 9, 10, 9, 2, "alto 7"]],
	"Desierto04_Tormenta": [[14, 23, 19, 22, 2, "pilar 1"], [21, 22, 26, 21, 2, "pilar 2"], [29, 21, 35, 23, 2, "pilar 3"], [37, 23, 42, 21, 2, "ruinas"], [60, 21, 65, 21, 2, "losa cascada 1"], [66, 21, 70, 20, 2, "losa cascada 2"], [71, 20, 76, 19, 2, "orilla este"], [80, 19, 84, 15, 2, "trepada 1"], [83, 15, 79, 12, 2, "trepada 2"], [78, 12, 74, 9, 2, "dintel"], [59, 9, 52, 9, 2, "alto 1"], [46, 9, 40, 9, 2, "alto 2"], [37, 9, 32, 8, 2, "alto 3"], [28, 8, 23, 7, 2, "alto 4"], [21, 7, 15, 7, 2, "alto 5"]],
	"Desierto05_Escalinata": [[45, 19, 50, 15, 2, "escalon"], [60, 15, 64, 15, 2, "losa rota 1"], [65, 15, 69, 14, 2, "losa rota 2"], [70, 14, 75, 13, 2, "llano"], [64, 26, 67, 22, 2, "salir de la cripta 1"], [68, 22, 70, 18, 2, "salir de la cripta 2"], [71, 18, 74, 13, 2, "salir de la cripta 3"]],
}
const R0 := {"Desierto01_Linde": 20, "Desierto02_Oasis": 22, "Desierto03_Canon": 14, "Desierto04_Tormenta": 24, "Desierto05_Escalinata": 29}
var casos := []; var i := -1; var f := 0; var modo := ""; var jug: CharacterBody2D; var saltos := 0; var intento := 0; var malos := 0

func _initialize() -> void:
	modo = OS.get_cmdline_user_args()[0]
	if modo == "llegadas":
		var rutas := ["res://scenes/world/Mapas/CaminoDesierto1.tscn", "res://scenes/world/Mapas/CaminoDesierto.tscn"]
		for n in N: rutas.append(D + n + ".tscn")
		for r in rutas:
			for b in FileAccess.get_file_as_string(r).split("\n[node "):
				if b.find('TargetScenePath = "') < 0 or b.find("Desierto") < 0: continue
				var dest := b.get_slice('TargetScenePath = "', 1).get_slice('"', 0)
				if dest.find("Desierto") < 0: continue
				var v := b.get_slice("TargetSpawnPosition = Vector2(", 1).get_slice(")", 0).split(",")
				casos.append([dest, Vector2(float(v[0]), float(v[1])), r.get_file() + "." + b.get_slice('name="', 1).get_slice('"', 0)])
	else:
		casos = SALTOS[modo]
		change_scene_to_file(D + modo + ".tscn")

func _pie(c: int, fila: int) -> Vector2: return Vector2(c * 32 + 16, (fila + 1 - R0[modo]) * 32 - 33)
func _sueltas() -> void:
	for a in ["move_left", "move_right", "jump"]: Input.action_release(a)

func _physics_process(_d: float) -> bool:
	return _llegada() if modo == "llegadas" else _salto()

func _llegada() -> bool:
	if i < 0 or f > 110:
		if i >= 0:
			var en := ""
			for n in current_scene.find_children("*", "Area2D", true, false):
				if n.get("TargetScenePath") != null and n.overlaps_body(jug): en = n.name
			var ok := jug.is_on_floor() and en == "" and jug.global_position.distance_to(casos[i][1]) < 60
			print("OK    " if ok else "FALLA ", casos[i][2], " -> ", casos[i][0].get_file(), " pos ", jug.global_position.round(), " piso ", jug.is_on_floor(), " salida ", en)
		i += 1; f = 0; jug = null
		if i >= casos.size(): return true
		change_scene_to_file(casos[i][0]); return false
	f += 1
	if f == 8:
		jug = get_first_node_in_group("player"); jug.global_position = casos[i][1]; jug.velocity = Vector2.ZERO
	return false

func _salto() -> bool:
	f += 1
	if not is_instance_valid(jug):  # arranque, o la escena se recargó porque el jugador murió
		jug = null
		if f < 40: return false
		jug = get_first_node_in_group("player")
		if jug == null: return false
		jug.get_node("Abilities").Unlock("double_jump")
		for e in current_scene.get_node("Enemigos").get_children(): e.queue_free()
		i = maxi(i, 0); f = 0; intento = 0
	var c = casos[i]
	var dir := signi(c[2] - c[0])
	if f == 1:
		_sueltas(); jug.global_position = _pie(c[0], c[1]); jug.velocity = Vector2.ZERO; saltos = 0; jug.get_node("Stats").Heal(9999)
	if f < 25: return false
	var meta := _pie(c[2], c[3])
	if f == 25: Input.action_press("move_right" if dir > 0 else "move_left")
	if f == 27: Input.action_press("jump"); saltos = 1
	if f == 47: Input.action_release("jump")
	if c[4] > 1 and saltos == 1 and f > 48 and jug.velocity.y > -20: Input.action_press("jump"); saltos = 2
	if (meta.x - jug.global_position.x) * dir < 6: Input.action_release("move_right"); Input.action_release("move_left")
	var ok: bool = f > 45 and jug.is_on_floor() and absf(jug.global_position.y - meta.y) < 14 and absf(jug.global_position.x - meta.x) < 80
	if ok or f > 190:
		if not ok and intento < 4:
			intento += 1; f = -125 - 40 * intento;  # la ráfaga dura 252 cuadros: cada intento cae en otro momento
			_sueltas(); return false
		print("OK    " if ok else "FALLA ", modo, " ", c[5], "" if ok else " quedo en %s, meta %s" % [jug.global_position.round(), meta], " (intento %d)" % (intento + 1) if intento > 0 else "")
		if not ok: malos += 1
		i += 1; f = 0; intento = 0; _sueltas()
		if i >= casos.size(): print("FIN ", modo, " fallas ", malos); return true
	return false
