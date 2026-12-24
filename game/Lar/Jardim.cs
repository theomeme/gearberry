using Godot;
namespace Gearberry;

public partial class Jardim : Node3D
{
    protected readonly Formas f = new();
    protected readonly Camera3D camera = new() { Fov = 47 };
    readonly Node3D kit = new() { Name = "NatureKit" };
    protected readonly Label ajuda = new() { Position = new(30, 661) };
    readonly Pet[] pets = new Pet[5];
    float tempo;
    protected virtual Vector3 LugarPreto => new(3.6f,.18f,.3f);
    void ConstruirCasa()
    {
        var casa = f.Grupo(this, "Chale", new(-4,0,-5));
        CasaRural.Construir(casa, f);
        for (int i=-4;i<=4;i++)
            f.Caixa(this,new(3.5f+i*.19f,1.24f,-.75f),new(.18f,2.48f,.1f),"296856");
        f.Bola(this,new(4.1f,1.1f,-.66f),Vector3.One*.16f,"ffbf41");
    }

    public override void _Ready()
    {
        AddChild(camera);
        AddChild(kit);
        Vista(1);
        AddChild(new DirectionalLight3D { Name = "Sol",
            RotationDegrees = new(-32, -48, 0), LightColor = new("ffdaaa"),
            LightEnergy = 1.12f, ShadowEnabled = true, DirectionalShadowMaxDistance = 45
        });
        camera.Environment = new() {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new("ffe7bc"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new("e3edff"), AmbientLightEnergy = .48f,
            FogEnabled = true, FogDensity = .009f, FogLightColor = new("ffe4be")
        };
        Terreno();
        if (JardimOriginal) ConstruirCasa();
        Horta();
        Bosque();
        if (JardimOriginal) CriarPets();
        var camada = new CanvasLayer();
        AddChild(camada);
        camada.AddChild(ajuda);
        ajuda.AddThemeConstantOverride("outline_size", 6);
        ajuda.AddThemeColorOverride("font_outline_color", new("303526"));
        Legenda();
    }

    void CriarPets()
    {
        var grupo = GD.Load<PackedScene>("res://Modelos/Mochis.glb").Instantiate<Node3D>();
        AddChild(grupo);
        string[] cores = ["Branco","Azul","Amarelo","Preto","Cinza"];
        for (int i=0; i<5; i++) pets[i] = new(grupo, cores[i]);
    }

    protected virtual void Bosque()
    {
        var rng = new System.Random(902);
        float R(float a, float b) => Mathf.Lerp(a,b,rng.NextSingle());
        var carvalho = GD.Load<PackedScene>("res://Modelos/tree_oak.glb");
        var pinheiro = GD.Load<PackedScene>("res://Modelos/tree_pine.glb");
        var pedra = GD.Load<PackedScene>("res://Modelos/rock_large.glb");
        var rochedo = GD.Load<PackedScene>("res://Modelos/rock_medium.glb");
        void Plantar(PackedScene modelo, float x, float z, float escala)
        {
            var item = modelo.Instantiate<Node3D>();
            kit.AddChild(item);
            item.Position = new(x,0,z);
            item.Scale = Vector3.One * escala;
            item.RotateY(R(0,6.28f));
            // A ordem das superfícies segue os quatro GLBs originais do Nature Kit.
            bool arvore = modelo == carvalho || modelo == pinheiro;
            string copa = modelo == pinheiro ? "276557" : escala > 4 ? "569546" : "83aa42";
            foreach (MeshInstance3D mesh in item.FindChildren("*","MeshInstance3D",true,false))
            {
                mesh.SetSurfaceOverrideMaterial(0,f.Cor(arvore ? copa : "877d74"));
                mesh.SetSurfaceOverrideMaterial(1,f.Cor(arvore ? "81452d" : "789744"));
            }
        }
        for (int i=-10; i<=10; i++)
        {
            f.Bola(this,new(i*4,-2,R(-34,-23)),new(17,R(12,24),19),"80a977");
            Plantar(pinheiro,i*2,R(-19,-13),R(3,6));
            Plantar(carvalho,i*2,R(-12,-10),R(3,5));
        }
        foreach (int s in new[]{-1,1})
        {
            for (int i=0;i<9;i++)
                Plantar(i%3==0 ? pinheiro : carvalho,s*R(8,11),i*1.85f-9,R(3,5));
            for (int i=0;i<16;i++)
                Plantar(i%5==0 ? rochedo : pedra,s*R(5.8f,8),R(-4,7),R(.45f,1.3f));
        }
        Plantar(carvalho,-.45f,-3,4.5f);
        Plantar(carvalho,-5.6f,3,4);
        for (int i=0;i<110;i++)
        {
            float z = R(.4f,7.6f);
            float x = i%2==0 ? R(3.75f,6.5f) : R(-6.3f,-4.98f);
            if (z>6) x *= .68f;
            foreach(int lado in new[]{-1,1})
                f.Bola(this,new(x+lado*.07f,.09f,z),new(.12f,.31f,.12f),"589438").RotateZ(-lado*.6f);
            if (i%3==0) f.Bola(this,new(x,.26f,z),new(.19f,.17f,.19f),i%2==0?"fff1bd":"ffad24");
        }
    }

    protected virtual void Terreno() => f.Caixa(this, new(0,-.1f,0), new(100,.2f,100), "92ba56");

    void Horta()
    {
        Trilha();
        CercaECanteiros();
    }

    protected virtual void Trilha()
    {
        for (int i=0;i<50;i++)
        {
            float x = 1.5f+2*Mathf.Cos(i*.17f);
            f.Cilindro(this,new(x,.005f+i*.0002f,i*.32f),2.1f,.018f,"deb477");
        }
    }

    protected virtual Vector3 Estufa => new(-3.7f,0,-2.5f);
    protected virtual bool JardimOriginal => true;

    // Conclui a coleta de lixo das cenas anteriores com o motor ainda inteiro. Se ela começasse
    // durante o encerramento do Godot, poderia abortar o processo.
    public override void _ExitTree()
    {
        System.GC.Collect();
        System.GC.WaitForPendingFinalizers();
    }
    void CercaECanteiros()
    {
        void Cerca(params float[] mouroes)
        {
            for (int i=0;i<mouroes.Length;i++)
            {
                float x = mouroes[i];
                f.Caixa(this,new(x,.46f,5.9f),new(.15f,.92f,.16f),"a86439");
                f.Caixa(this,new(x,.94f,5.9f),new(.2f,.08f,.21f),"fff0b8");
                if (i==0) continue;
                float vao = x-mouroes[i-1];
                foreach (float y in new[]{.32f,.68f})
                    f.Caixa(this,new(x-vao/2,y,5.9f),new(vao,.13f,.08f),"eab570");
            }
        }
        Cerca(-9,-7.5f,-6,-4.5f,-3,-1.5f);
        if (JardimOriginal) Cerca(1.5f,3,4.5f,6,7.5f,9);
        else
        {
            // Na fazenda, um segundo portão dá passagem à esteira da mesa dos Mochis.
            Cerca(1.5f,2.4f);
            Cerca(3.6f,4.5f,6,7.5f,9);
        }
        for (int i=0;i<4;i++)
        {
            float x = -4.45f+i*.82f;
            f.Caixa(this,new(x,.06f,2.55f),new(.74f,.14f,3.6f),"975837");
            for (int j=0;j<6;j++)
            {
                var p = new Vector3(x,.26f,1.1f+j*.58f);
                f.Bola(this,p,new(.44f,.39f,.44f),i%2==0?"ff862b":"ce4947");
                foreach(int s in new[]{-1,1})
                    f.Bola(this,p+new Vector3(s*.11f,.22f,0),new(.36f,.13f,.24f),"559339").RotateZ(s*.55f);
            }
        }
        var estufa = f.Grupo(this,"Estufa",Estufa);
        var vidro = f.Cor("91e5cf");
        vidro.Transparency = BaseMaterial3D.TransparencyEnum.Alpha;
        vidro.AlbedoColor = new Color("91e5cf66");
        foreach(int s in new[]{-1,1})
        {
            f.Caixa(estufa,new(s*1.9f,1,0),new(.04f,2,4),"91e5cf");
            if (JardimOriginal || s < 0)
                f.Caixa(estufa,new(0,1,s*2),new(3.8f,2,.04f),"91e5cf");
            else
                foreach (int lado in new[] { -1, 1 })
                    f.Caixa(estufa,new(lado*1.25f,1,2),new(1.3f,2,.04f),"91e5cf");
            f.Caixa(estufa,new(s*.95f,2.45f,0),new(2.12f,.05f,4),"91e5cf").RotateZ(-s*.44f);
            for(int j=-2;j<=2;j++)
            {
                f.Caixa(estufa,new(s*1.9f,1,j),new(.1f,2,.1f),"24796a");
                f.Caixa(estufa,new(s*.95f,2.45f,j),new(2.22f,.12f,.12f),"24796a").RotateZ(-s*.44f);
                if (JardimOriginal) f.Bola(estufa,new(s,.4f,j*.73f),new(.8f,.9f,.8f),"419446");
            }
            foreach(float y in new[]{.14f,2})
                if (JardimOriginal || s < 0 || y > 1) f.Caixa(estufa,new(0,y,s*2),new(4,.13f,.15f),"fff0c2");
            f.Caixa(estufa,new(s*.6f,1,2),new(.1f,2,.13f),"24796a");
        }
        f.Caixa(estufa,new(0,2.93f,0),new(.17f,.16f,4.25f),"cd743d");
        // O sol atravessa o vidro e ilumina os canteiros. Só a estrutura faz sombra.
        if (!JardimOriginal)
            foreach (MeshInstance3D parte in estufa.FindChildren("*","MeshInstance3D",true,false))
                if (parte.MaterialOverride == vidro) parte.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
    }

    public override void _Process(double delta)
    {
        if (!JardimOriginal) return;
        tempo += (float)delta;
        pets[0].Animar(tempo, new(new(.3f,0,4.1f),-12));
        pets[1].Animar(tempo+1, new(new(-.68f,0,3.6f),32));
        pets[2].Animar(tempo+2, new(new(1.26f,0,3.5f),-35));
        pets[3].Animar(tempo, new(LugarPreto,-28));
        pets[4].Animar(tempo, new(new(-1.3f,0,.45f),25));
    }

    void Vista(int n)
    {
        var (origem, alvo) = n switch {
            2 => (new Vector3(.1f,1.1f,6.12f), new Vector3(.25f,.55f,3.5f)),
            3 => (new Vector3(0,17,8), new Vector3(0,0,0)),
            _ => (new Vector3(-1,4.2f,13), new Vector3(0,1.35f,1))
        };
        camera.LookAtFromPosition(origem,alvo);
    }

    void Legenda() => ajuda.Text = $"  Jardim de verão    •    1 Geral    2 Mochis    3 Aérea     |     B Nature Kit {(kit.Visible?"ligado":"desligado")}    Tab Ocultar    Esc Menu";

    public override void _UnhandledInput(InputEvent evento)
    {
        if (evento is not InputEventKey e || !e.Pressed || e.Echo) return;
        switch(e.Keycode)
        {
            case Key.Key1: Vista(1); break;
            case Key.Key2: Vista(2); break;
            case Key.Key3: Vista(3); break;
            case Key.B: kit.Visible = !kit.Visible; Legenda(); break;
            case Key.Tab: ajuda.Visible = !ajuda.Visible; break;
            case Key.Escape: GetTree().ChangeSceneToFile("res://Lar/Jogo.tscn"); break;
        }
    }
}
