extends SceneTree
# Arena de la araña y sala de Capulino (2026-12-16). Load each room, then drop the player at every arrival point and check that it ends up
# standing on the floor, outside any exit zone. Usage: godot --headless --path <proj> --script probar.gd

const SALAS := ["AntesalaArana", "SpiderBossArena", "HabitacionRecompensaSpider"]
var casos: Array = []   # [scene, spawn Vector2, label, on_ladder]
var i := -1
var frames := 0
var cargando := false

func _initialize() -> void:
	_extra()
	for n in SALAS:
		casos.append(["res://scenes/world/Mapas/%s.tscn" % n, null, n + " (Player del mapa)", false])
	for n in SALAS:
		var txt := FileAccess.get_file_as_string("res://scenes/world/Mapas/%s.tscn" % n)
		var bloques := txt.split("\n[node ")
		for b in bloques:
			if b.find("TargetScenePath") < 0:
				continue
			var dest := b.get_slice('TargetScenePath = "', 1).get_slice('"', 0)
			var v := b.get_slice("TargetSpawnPosition = Vector2(", 1).get_slice(")", 0).split(",")
			var nombre := b.get_slice('name="', 1).get_slice('"', 0)
			casos.append([dest, Vector2(float(v[0]), float(v[1])), "%s.%s -> %s" % [n, nombre, dest.get_file()], b.find("SpawnOnLadder = true") >= 0])

func _extra() -> void:
	# llegadas desde las salas vecinas (coordenadas nuevas)
	casos.append(["res://scenes/world/Mapas/SpiderBossArena.tscn", Vector2(80, 56), "CuevaLobos4 -> Arena", false])
	casos.append(["res://scenes/world/Mapas/AntesalaArana.tscn", Vector2(208, -864), "Cueva7 compuerta -> Antesala (caida)", false])
	casos.append(["res://scenes/world/Mapas/SpiderBossArena.tscn", Vector2(1280, 376), "Lavas00 -> Arena", false])
	casos.append(["res://scenes/world/Mapas/HabitacionRecompensaSpider.tscn", Vector2(1296, -700), "Arbol2_7 -> Capulino", false])
	casos.append(["res://scenes/world/Mapas/HabitacionRecompensaSpider.tscn", Vector2(1456, -40), "MinaN01 -> Capulino", false])
	casos.append(["res://scenes/world/Mapas/MinaNueva/MinaN01_Bocamina.tscn", Vector2(144, -360), "Capulino -> MinaN01", false])

func _process(_d: float) -> bool:
	if i == -1 or frames > 150:
		if i >= 0:
			_reportar()
		i += 1
		if i >= casos.size():
			print("FIN")
			return true
		frames = 0
		change_scene_to_file(casos[i][0])
		return false
	frames += 1
	if frames == 3 and casos[i][1] != null:
		var p := _jugador()
		if p:
			p.global_position = casos[i][1]
			p.velocity = Vector2.ZERO
	return false

func _jugador() -> CharacterBody2D:
	if current_scene == null:
		return null
	return current_scene.get_node_or_null("Player") as CharacterBody2D

func _reportar() -> void:
	var p := _jugador()
	if p == null:
		print("FALLA ", casos[i][2], ": sin escena/jugador")
		return
	var en_salida := ""
	for n in current_scene.get_children():
		if n is Area2D and n.get("TargetScenePath") != null:
			if (n as Area2D).overlaps_body(p):
				en_salida = n.name
	var ok: bool = p.is_on_floor() or bool(casos[i][3])
	var esperado: Vector2 = casos[i][1] if casos[i][1] != null else p.global_position
	print("%s %s  pos=%s  piso=%s  salida=%s  derivo=%.0f" % ["OK  " if ok and en_salida == "" else "FALLA", casos[i][2],
		p.global_position.round(), p.is_on_floor(), en_salida, p.global_position.distance_to(esperado)])
