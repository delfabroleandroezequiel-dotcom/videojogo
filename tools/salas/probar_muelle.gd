extends SceneTree
# Muelle de Nix: llegadas de todas las salidas, saltos con salto simple, jarcias, cargas colgantes y caída al agua.
# uso: godot --headless --fixed-fps 60 --path . --script res://tools/salas/probar_muelle.gd -- llegadas|mercado|darsena|cargas
const D := "res://scenes/world/Mapas/MuelleNix/"
const M1 := D + "Muelle01_Mercado.tscn"
const M2 := D + "Muelle02_Darsena.tscn"
# [x inicio, y piso, x destino, y piso destino, nombre]
const SALTOS := {
	"mercado": [[1615, 0, 1530, 60, "este->bote 2"], [1470, 60, 1395, 0, "bote 2->plaza"], [1395, 0, 1480, 60, "plaza->bote 2"], [1540, 60, 1615, 0, "bote 2->este"], [715, 0, 610, 60, "plaza->bote 1"], [530, 60, 435, 0, "bote 1->oeste"], [435, 0, 540, 60, "oeste->bote 1"], [620, 60, 715, 0, "bote 1->plaza"],
[1078, -108, 1025, -158, "balcon->galpon"], [1028, -158, 1090, -108, "galpon->balcon"]],
	"darsena": [[2190, 0, 2030, 0, "muelle este->dock"], [2030, 0, 2190, 0, "dock->muelle este"], [2315, -160, 2165, -160, "pasarela->poste"], [2090, -160, 1965, -161, "poste->castillo"], [1970, -161, 2095, -160, "castillo->poste"], [2165, -160, 2315, -160, "poste->pasarela"], [1835, -114, 1895, -161, "alcazar->castillo"],
		[1036, 0, 1000, -35, "dock->popa hundida"], [908, -35, 805, 17, "popa->proa"], [692, 17, 565, 0, "proa->islote"], [565, 0, 692, 17, "islote->proa"], [808, 17, 910, -35, "proa->popa"], [1005, -35, 1036, 0, "popa->dock"]],
}
var modo := ""; var casos := []; var i := -1; var f := 0; var jug: CharacterBody2D; var malos := 0; var paso := 0; var intento := 0

func _initialize() -> void:
	modo = OS.get_cmdline_user_args()[0]
	if modo == "llegadas":
		for r in ["Nix", "CubiertaBarco", "MontaniaExtrania0", "MuelleNix/Muelle01_Mercado", "MuelleNix/Muelle02_Darsena"]:
			for b in FileAccess.get_file_as_string("res://scenes/world/Mapas/" + r + ".tscn").split("\n[node "):
				for par in [['TargetScenePath = "', "TargetSpawnPosition = Vector2("], ['DestinationScenePath = "', "DestinationSpawnPosition = Vector2("]]:
					if b.find(par[0]) < 0: continue
					var dest := b.get_slice(par[0], 1).get_slice('"', 0)
					if dest.find("MuelleNix/") < 0 and r.find("MuelleNix/") < 0: continue
					var v := b.get_slice(par[1], 1).get_slice(")", 0).split(",")
					casos.append([dest, Vector2(float(v[0]), float(v[1])), r + "." + b.get_slice('name="', 1).get_slice('"', 0)])
	elif modo == "cargas": change_scene_to_file(M2)
	else:
		casos = SALTOS[modo]; change_scene_to_file(M1 if modo == "mercado" else M2)

func _soltar() -> void:
	for a in ["move_left", "move_right", "move_up", "move_down", "jump"]: Input.action_release(a)
func _poner(x: float, y: float) -> void:
	_soltar(); jug.global_position = Vector2(x, y - 34); jug.velocity = Vector2.ZERO
func _di(ok: bool, que: String) -> void:
	print("OK    " if ok else "FALLA ", modo, " ", que, " pos ", jug.global_position.round()); if not ok: malos += 1

func _physics_process(_d: float) -> bool:
	if modo == "llegadas": return _llegada()
	f += 1
	if jug == null:
		if f < 20: return false
		jug = get_first_node_in_group("player"); f = 0; i = 0; return false
	return _cargas() if modo == "cargas" else _salto()

func _llegada() -> bool:
	if i < 0 or f > 100:
		if i >= 0:
			var en := ""
			for n in current_scene.find_children("*", "Area2D", true, false):
				if n.get("TargetScenePath") != null and not n.get("RequireInteract") and n.overlaps_body(jug): en = n.name
			_di(jug.is_on_floor() and en == "" and jug.global_position.distance_to(casos[i][1]) < 70, "%s -> %s %s" % [casos[i][2], casos[i][0].get_file(), en])
		i += 1; f = 0
		if i >= casos.size(): print("FIN fallas ", malos); return true
		change_scene_to_file(casos[i][0]); return false
	f += 1
	if f == 8:
		jug = get_first_node_in_group("player"); jug.global_position = casos[i][1]; jug.velocity = Vector2.ZERO
	return false

func _salto() -> bool:
	var c = casos[i]; var dir := signi(c[2] - c[0])
	if f == 1: _poner(c[0], c[1])
	if f < 25: return false
	if f == 25: Input.action_press("move_right" if dir > 0 else "move_left")
	if f == 27 + intento * 4: Input.action_press("jump")
	if f == 60: Input.action_release("jump")
	if (c[2] - jug.global_position.x) * dir < 4: Input.action_release("move_right"); Input.action_release("move_left")
	var ok: bool = f > 40 and jug.is_on_floor() and absf(jug.global_position.y + 33 - c[3]) < 12 and absf(jug.global_position.x - c[2]) < 60
	if ok or f > 130:
		if not ok and intento < 1: intento += 1; f = 0; return false
		_di(ok, c[4]); i += 1; f = 0; intento = 0; _soltar()
		if i >= casos.size(): print("FIN fallas ", malos); return true
	return false

# Guion: jarcias -> verga -> carga -> faro; después caer al agua; después la carga del mercado y la escalera.
func _cargas() -> bool:
	match paso:
		0:
			if f == 1: _poner(1712, 0)
			if f == 30: Input.action_press("move_up")
			if f > 60 and jug.is_on_floor() and jug.global_position.y < -300 or f > 700:
				_di(jug.global_position.y < -300, "jarcias hasta la verga en %d cuadros" % f); paso = 1; f = 0; _soltar()
		1:
			var p = current_scene.get_node("Objetos/CargaColgante")
			if f == 1: _poner(1545, -296)
			if f > 30 and not Input.is_action_pressed("move_left") and p.global_position.x > 1428 and i == 0: Input.action_press("move_left"); Input.action_press("jump"); i = f
			if i > 0 and jug.global_position.x < 1450: Input.action_release("move_left"); Input.action_release("jump")
			if i > 0 and p.global_position.x < 482:
				_di(absf(jug.global_position.x - p.global_position.x) < 50, "viaje sobre la carga"); _soltar(); Input.action_press("move_left"); Input.action_press("jump"); paso = 2; f = 0
			if f > 2500: _di(false, "la carga no vino"); return true
		2:
			if jug.global_position.x < 360: Input.action_release("move_left")
			if f == 90: _di(jug.is_on_floor() and absf(jug.global_position.y + 33 + 382) < 12, "galeria del faro"); _poner(1040, 0); paso = 3; f = 0
		3:
			if f == 35: Input.action_press("jump")
			if f == 45: Input.action_release("jump"); jug.global_position.x = 860  # en el aire: la vuelta tiene que ser al muelle, no acá
			if f == 150: _di(jug.is_on_floor() and absf(jug.global_position.x - 1040) < 20, "caer al agua devuelve al muelle, vida %s" % jug.get_node("Stats").get("CurrentHealth")); _soltar(); jug.get_node("Abilities").Unlock("swim"); paso = 7; f = 0
		4:
			if f == 1: _poner(1610, 0)
			if f == 30: Input.action_press("move_right")
			if jug.global_position.x > 1900 or f > 400: _di(absf(jug.global_position.y + 33 + 160) < 12, "subir la escalera caminando"); _poner(1868, -160); paso = 5; f = 0; i = 0
		5:
			var p = current_scene.get_node("Objetos/CargaColgante")
			if f > 30 and i == 0 and p.global_position.x > 1705: Input.action_press("move_left"); Input.action_press("jump"); i = f
			if i > 0 and jug.global_position.x < 1725: Input.action_release("move_left"); Input.action_release("jump")
			if i > 0 and p.global_position.x < 1483:
				_di(absf(jug.global_position.x - p.global_position.x) < 50, "carga del mercado"); _soltar(); Input.action_press("move_left"); Input.action_press("jump"); paso = 6; f = 0
			if f > 1500: _di(false, "la carga del mercado no llevo"); return true
		6:
			if jug.global_position.x < 1330: Input.action_release("move_left")
			if f == 90: _di(jug.is_on_floor() and absf(jug.global_position.y + 33 + 108) < 12, "balcon"); print("FIN fallas ", malos); return true
		7:  # nadar bajo el muelle, subir al bote y de ahí al muelle
			if f == 1: jug.global_position = Vector2(1960, 70); jug.velocity = Vector2.ZERO
			if f == 40: Input.action_press("move_right")
			if f > 40 and f < 200 and jug.global_position.x > 2100: Input.action_release("move_right")
			if f == 200: Input.action_press("jump")
			if f == 240: Input.action_release("jump"); print("      en el bote ", jug.global_position.round(), " piso ", jug.is_on_floor())
			if f == 260: Input.action_press("move_right"); Input.action_press("jump")
			if f > 260 and jug.global_position.x > 2190: Input.action_release("move_right")
			if f == 340: _di(jug.is_on_floor() and absf(jug.global_position.y + 33) < 12, "nadar, bote y muelle"); _soltar(); jug = null; i = 0; paso = 4; f = -10; change_scene_to_file(M1)
	return false
