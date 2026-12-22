# Vista de comparação do GLB em luz neutra, fora da iluminação quente da casa.
extends SceneTree

func _initialize():
    comparar.call_deferred()

func comparar():
    var args = OS.get_cmdline_user_args()
    var pasta = args[0] if args.size() else ProjectSettings.globalize_path("res://../.tools/mochis")
    DirAccess.make_dir_recursive_absolute(pasta)
    root.size = Vector2i(1800, 510)
    root.msaa_3d = Viewport.MSAA_4X
    var grupo = load("res://Modelos/Mochis.glb").instantiate()
    root.add_child(grupo)
    var ambiente = Environment.new()
    ambiente.background_mode = Environment.BG_COLOR
    ambiente.background_color = Color("f5eae1")
    ambiente.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    ambiente.ambient_light_color = Color("fff9f6")
    ambiente.ambient_light_energy = .54
    ambiente.ssao_enabled = true
    ambiente.ssao_radius = .23
    ambiente.ssao_intensity = 2.2
    ambiente.ssao_light_affect = .5
    root.world_3d.environment = ambiente
    var chao = MeshInstance3D.new()
    chao.mesh = PlaneMesh.new()
    chao.mesh.size = Vector2(100,100)
    chao.material_override = StandardMaterial3D.new()
    chao.material_override.albedo_color = Color("d7cdc7")
    chao.position.z = -10
    root.add_child(chao)
    var luz = DirectionalLight3D.new()
    luz.rotation_degrees = Vector3(-39, -32, 0)
    luz.light_energy = .45
    luz.shadow_enabled = true
    luz.directional_shadow_max_distance = 16
    luz.light_angular_distance = 4
    root.add_child(luz)
    var camera = Camera3D.new()
    camera.projection = Camera3D.PROJECTION_ORTHOGONAL
    camera.size = 1.82
    root.add_child(camera)
    camera.look_at_from_position(Vector3(0,1.32,6),Vector3(0,.5,0))
    for i in 10:
        await process_frame
    await RenderingServer.frame_post_draw
    if root.get_texture().get_image().save_png(pasta.path_join("paleta.png")) != OK:
        push_error("Falha ao registrar a paleta.")
        quit(1)
        return
    print("Paleta OK  ",pasta)
    quit()
