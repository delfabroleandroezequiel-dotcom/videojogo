extends SceneTree
# Prueba headless de las trampas nuevas del lote 3 (cangilones y contrapeso) y de los jefes.
# godot --headless --path . --script res://tools/salas/probar_trampas_lote3.gd

var paso := 0
var t := 0
var sala := ""
var datos := {}

func _initialize() -> void:
	_cargar("MinaN09_Noria")

func _cargar(n: String) -> void:
	sala = n
	t = 0
	change_scene_to_file("res://scenes/world/Mapas/MinaNueva/%s.tscn" % n)

func _jug() -> CharacterBody2D:
	return current_scene.get_node_or_null("Player") as CharacterBody2D if current_scene else null

func _physics_process(_d: float) -> bool:
	t += 1
	if t < 20:
		return false
	var p := _jug()
	match paso:
		0: # noria vertical de la entrada: parado al pie, lo sube hasta la cornisa (y = 0)
			if t == 20:
				p.global_position = Vector2(944, 150); datos["min_y"] = 999.0
			datos["min_y"] = min(datos["min_y"], p.global_position.y)
			if t == 20 + 60 * 9:
				print("NORIA VERTICAL  y minima del jugador = %.0f (cornisa en 0, piso en 192) -> %s" % [datos["min_y"], "OK" if datos["min_y"] < 10 else "FALLA"])
				paso = 1; t = 19
		1: # noria horizontal sobre el ácido: subido a un balde, avanza a la derecha
			if t == 20:
				var nodo := current_scene.get_node("Trampas/NoriaAcido")
				var mejor: Node2D = null
				for c in nodo.get_children():
					if c is AnimatableBody2D and abs(c.global_position.y - 0.0) < 4 and c.global_position.x > 1500 and c.global_position.x < 1800:
						mejor = c
				if mejor == null:
					t = 10; return false
				p.global_position = mejor.global_position + Vector2(0, -40)
				p.velocity = Vector2.ZERO
				datos["x0"] = p.global_position.x
			if t == 20 + 90:
				var dx: float = p.global_position.x - datos["x0"]
				print("NORIA HORIZONTAL  avanzo %.0f px en 1.5 s, y=%.0f -> %s" % [dx, p.global_position.y, "OK" if dx > 50 and p.global_position.y < 10 else "FALLA"])
				_cargar("MinaN11_Contrapesos"); paso = 2
		2: # contrapeso del lago: parado en A, A baja y B sube
			if t == 20:
				p.global_position = Vector2(1168, -40); p.velocity = Vector2.ZERO
			if t == 20 + 60:
				var cp := current_scene.get_node("Trampas/ContrapesoLago1")
				var cuerpos := []
				for c in cp.get_children():
					if c is AnimatableBody2D: cuerpos.append(c)
				var ya: float = cuerpos[0].global_position.y
				var yb: float = cuerpos[1].global_position.y
				print("CONTRAPESO  A y=%.0f  B y=%.0f  jugador y=%.0f (reposo 0) -> %s" % [ya, yb, p.global_position.y, "OK" if ya > 40 and yb < -40 else "FALLA"])
				datos["ya"] = ya
			if t == 20 + 60 + 1:
				p.global_position = Vector2(1000, -60) # se baja a la cornisa
			if t == 20 + 60 + 240:
				var cp := current_scene.get_node("Trampas/ContrapesoLago1")
				for c in cp.get_children():
					if c is AnimatableBody2D:
						print("CONTRAPESO vuelve  y=%.0f -> %s" % [c.global_position.y, "OK" if abs(c.global_position.y) < 30 else "FALLA"])
						break
				_cargar("MinaN10_Capataz"); paso = 3
		3:
			if t == 60:
				var jefe := current_scene.get_node_or_null("Enemigos/Capataz")
				var nieblas := 0
				for c in current_scene.get_children():
					if c.name.begins_with("NieblaJefe"): nieblas += 1
				print("MINIJEFE %s  nieblas=%d -> %s" % [jefe != null, nieblas, "OK" if jefe and nieblas == 3 else "FALLA"])
				_cargar("MinaN13_Jefe"); paso = 4
		4:
			if t == 60:
				var jefe := current_scene.get_node_or_null("Enemigos/JefeMina")
				print("JEFE %s  alathea=%s -> %s" % [jefe != null, current_scene.get_node_or_null("PuntoAlathea") != null, "OK" if jefe else "FALLA"])
				print("FIN")
				return true
	return false
