extends CanvasLayer

# O mesmo painel roda na V0.13 e na cópia local de comparação da V0.12.
const JANELA = 120
var tempos: Array[float] = []
var anterior := 0
var atualizar := 0
var titulo := Label.new()
var numeros := Label.new()
var detalhes := Label.new()
var barra := ProgressBar.new()

func _ready():
    process_mode = Node.PROCESS_MODE_ALWAYS
    layer = 90
    var caixa := PanelContainer.new()
    caixa.mouse_filter = Control.MOUSE_FILTER_IGNORE
    add_child(caixa)
    caixa.set_anchors_preset(Control.PRESET_TOP_RIGHT)
    caixa.position = Vector2(get_viewport().get_visible_rect().size.x-305, 108)
    caixa.custom_minimum_size.x = 285
    var estilo := StyleBoxFlat.new()
    estilo.bg_color = Color("102c2af4")
    estilo.set_corner_radius_all(12)
    estilo.set_content_margin_all(15)
    estilo.border_width_left = 3
    estilo.border_color = Color("e7be72")
    caixa.add_theme_stylebox_override("panel", estilo)
    var coluna := VBoxContainer.new()
    coluna.mouse_filter = Control.MOUSE_FILTER_IGNORE
    caixa.add_child(coluna)
    for item in [titulo, numeros, barra, detalhes]:
        coluna.add_child(item)
        item.mouse_filter = Control.MOUSE_FILTER_IGNORE
    titulo.add_theme_color_override("font_color",Color("ffda95"))
    titulo.add_theme_font_size_override("font_size",14)
    numeros.add_theme_font_size_override("font_size",21)
    detalhes.add_theme_font_size_override("font_size",15)
    detalhes.add_theme_color_override("font_color",Color("dfefe4"))
    barra.show_percentage = false
    barra.custom_minimum_size.y = 5
    barra.max_value = 33.33
    titulo.text = "F3    •    DESEMPENHO    /    " + ProjectSettings.get_setting("gearberry/versao", "V0.12")
    hide()
    RenderingServer.frame_post_draw.connect(_quadro)

func _input(e):
    if e is InputEventKey and e.pressed and not e.echo and e.keycode == KEY_F3:
        visible = not visible
        tempos.clear()
        anterior = Time.get_ticks_usec()
        atualizar = anterior + 250000
        numeros.text = "Medindo…"
        detalhes.text = ""
        barra.value = 0
        get_viewport().set_input_as_handled()

func _quadro():
    if not visible: return
    var agora := Time.get_ticks_usec()
    tempos.append((agora-anterior)/1000.0)
    anterior = agora
    if tempos.size() > JANELA: tempos.pop_front()
    if agora < atualizar: return
    atualizar = agora + 350000
    var media: float = tempos.reduce(func(a,b): return a+b,0.0)/tempos.size()
    var ordenados = tempos.duplicate()
    ordenados.sort()
    var p95: float = ordenados[ceili(.95*ordenados.size())-1]
    var memoria := Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED)
    var vram := "%.0f MiB" % (memoria/1048576.0) if memoria > 0 else "indisponível"
    numeros.text = "%.1f FPS   %.1f ms" % [1000.0/maxf(media,.001), media]
    barra.value = media
    var cor := StyleBoxFlat.new()
    cor.bg_color = Color("7adea7") if media <= 16.7 else Color("ffb36a")
    barra.add_theme_stylebox_override("fill",cor)
    detalhes.text = "P95   %.1f ms    •    %d quadros\nPrimitivas    %d\nDraw calls    %d\nMemória de vídeo    %s" % [
        p95, tempos.size(), Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME),
        Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME), vram]
