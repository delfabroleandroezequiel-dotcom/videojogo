extends SceneTree
# Load each new mine room, then drop the player at every arrival point and check that it ends up
# standing on the floor, outside any exit zone. Usage: godot --headless --path <proj> --script probar.gd

const SALAS := ["LlaveRoja1_Galeria", "LlaveRoja2_Pozo", "LlaveVerde1_Campamento", "LlaveVerde2_Chimenea", "LlaveVioleta1_Cubos", "LlaveVioleta2_Raices"]
var casos: Array = []   # [scene, spawn Vector2, label, on_ladder]
var i := -1
var frames := 0
var cargando := false

func _initialize() -> void:
	for n in SALAS:
		casos.append(["res://scenes/world/Mapas/Cueva1/Llaves/%s.tscn" % n, null, n + " (Player del mapa)", false])
	for n in SALAS:
		var txt := FileAccess.get_file_as_string("res://scenes/world/Mapas/Cueva1/Llaves/%s.tscn" % n)
		var bloques := txt.split("\n[node ")
		for b in bloques:
			if b.find("TargetScenePath") < 0:
				continue
			var dest := b.get_slice('TargetScenePath = "', 1).get_slice('"', 0)
			var v := b.get_slice("TargetSpawnPosition = Vector2(", 1).get_slice(")", 0).split(",")
			var nombre := b.get_slice('name="', 1).get_slice('"', 0)
			casos.append([dest, Vector2(float(v[0]), float(v[1])), "%s.%s -> %s" % [n, nombre, dest.get_file()], b.find("SpawnOnLadder = true") >= 0])

	casos.append(["res://scenes/world/Mapas/Cueva1/Llaves/LlaveRoja1_Galeria.tscn", Vector2(2608, -104), "Cueva7.HaciaRoja", false])
	casos.append(["res://scenes/world/Mapas/Cueva1/Llaves/LlaveVerde1_Campamento.tscn", Vector2(144, -40), "Cueva7.HaciaVerde", false])
	casos.append(["res://scenes/world/Mapas/Cueva1/Llaves/LlaveVioleta1_Cubos.tscn", Vector2(272, -40), "Cueva7.HaciaVioleta", false])
	casos.append(["res://scenes/world/Mapas/Cueva1/Llaves/LlaveVioleta2_Raices.tscn", Vector2(2128, -40), "Arbol2_7 -> Violeta2", false])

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
