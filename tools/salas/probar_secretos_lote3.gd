extends SceneTree
# Rompe el muro secreto de cada sala y mira que el arte falso desaparezca y el cuarto se pueda pisar.
const CASOS := [["MinaN09_Noria", Vector2(2288, 96)], ["MinaN11_Contrapesos", Vector2(144, 150)], ["MinaN12_Antesala", Vector2(1136, 160)]]
var i := -1
var t := 0
func _physics_process(_d: float) -> bool:
	t += 1
	if i == -1 or t > 120:
		i += 1; t = 0
		if i >= CASOS.size():
			print("FIN"); return true
		change_scene_to_file("res://scenes/world/Mapas/MinaNueva/%s.tscn" % CASOS[i][0])
		return false
	var sc := current_scene
	if sc == null: return false
	if t == 20:
		var muro := sc.get_node_or_null("MuroSecreto1")
		print("%s muro=%s arte=%s" % [CASOS[i][0], muro != null, sc.get_node_or_null("ArteSecreto1") != null])
		print("  overlay=", muro.get("OverlayArte"))
		muro.get_node("Stats").emit_signal("Died")
	if t == 60:
		var p := sc.get_node("Player") as CharacterBody2D
		p.global_position = CASOS[i][1]
	if t == 119:
		var p := sc.get_node("Player") as CharacterBody2D
		print("  roto: muro=%s arte=%s  jugador en el cuarto pos=%s piso=%s" % [is_instance_valid(sc.get_node_or_null("MuroSecreto1")), is_instance_valid(sc.get_node_or_null("ArteSecreto1")), p.global_position.round(), p.is_on_floor()])
	return false
