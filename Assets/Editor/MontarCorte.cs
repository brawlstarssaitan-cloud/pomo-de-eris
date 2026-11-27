using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// Montador da interface do minigame de corte de cabelo (mesmo estilo do Hidro, ver EstiloClean).
// Menu: Ferramentas > Montar Interface Corte. Abre a cena MinigameCorteCabelo,
// refaz o Canvas, configura as ferramentas 3D e liga tudo ao CorteCabeloMinigame.
// A cabeça, a câmera e a luz da cena NÃO são mexidas (só a cor de fundo da câmera).
public static class MontarCorte
{
    public const string Caminho = "Assets/Scenes/MinigameCorteCabelo.unity";
    const string PastaSprites = "Assets/Sprites/Corte";
    const string PastaMateriais = "Assets/Materials/Corte";

    // Item do menu: pergunta antes de refazer e monta a interface do corte
    [MenuItem("Ferramentas/Montar Interface Corte")]
    static void MenuMontar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        if (!CriarUI.Confirmar("a interface do corte de cabelo"))
            return;
        Montar();
    }

    // Monta a cena do corte: câmera, luz, ferramentas e a interface inteira
    public static string Montar()
    {
        var cena = EditorSceneManager.OpenScene(Caminho, OpenSceneMode.Single);
        CorteCabeloMinigame jogo = Object.FindAnyObjectByType<CorteCabeloMinigame>() ?? throw new System.Exception("CorteCabeloMinigame não encontrado na cena");
        Directory.CreateDirectory(PastaMateriais);

        // Fundo de salão
        jogo.camMinigame.clearFlags = CameraClearFlags.SolidColor;
        jogo.camMinigame.backgroundColor = EstiloClean.FundoCena;
        // Câmera um pouco mais baixa e para trás: a cabeça fica no meio, acima da barra de ferramentas
        jogo.camMinigame.transform.position = jogo.cabeca.position + new Vector3(0f, -0.08f, -2.3f);
        jogo.camMinigame.transform.rotation = Quaternion.Euler(-4f, 0f, 0f);
        // Luz vindo da frente e de cima, mais suave
        Light sol = Object.FindAnyObjectByType<Light>();
        if (sol != null)
        {
            sol.transform.rotation = Quaternion.Euler(30f, 340f, 0f);
            sol.intensity = 1.15f;
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.62f, 0.56f, 0.62f);

        ConfigurarFerramentas(jogo);
        jogo.desenhosPedido = new[] { DesenhoPedido(0), DesenhoPedido(1), DesenhoPedido(2) };
        jogo.rostoFeliz = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Aprovacao/Satisfeita.png");
        jogo.rostoTriste = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Aprovacao/Insatisfeita.png");

        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            GameObject eventos = new GameObject("EventSystem", typeof(EventSystem));
            System.Type modulo = System.Type.GetType("UnityEngine.InputSystem.UI.InputSystemUIInputModule, Unity.InputSystem");
            eventos.AddComponent(modulo ?? typeof(StandaloneInputModule));
        }

        GameObject antigo = GameObject.Find("Canvas Corte");
        if (antigo != null)
            Object.DestroyImmediate(antigo);
        MontarInterface(jogo);

        EditorUtility.SetDirty(jogo);
        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena);
        return "interface montada: " + Caminho;
    }

    // ---------- Ferramentas 3D ----------
    static void ConfigurarFerramentas(CorteCabeloMinigame jogo)
    {
        jogo.maquininha.prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/maquinaCabelo.fbx");
        jogo.maquininha.tamanho = 0.5f;
        // A ponta que corta fica no cursor: o modelo vai para cima e para a direita dele
        // (no container da ferramenta, x positivo é para a ESQUERDA da tela)
        jogo.maquininha.rotacao = new Vector3(0f, -90f, -150f);
        jogo.maquininha.offset = new Vector3(-0.12f, 0.2f, 0f);

        jogo.tesoura.prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/tesoura.fbx");
        jogo.tesoura.tamanho = 0.4f;
        jogo.tesoura.rotacao = new Vector3(0f, 0f, -125f);
        jogo.tesoura.offset = new Vector3(-0.1f, 0.12f, 0f);

        jogo.raspador.prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/portaNavalha.fbx");
        jogo.raspador.tamanho = 0.4f;
        jogo.raspador.rotacao = new Vector3(0f, 90f, -150f);
        jogo.raspador.offset = new Vector3(-0.1f, 0.16f, 0f);

        string caminho = PastaMateriais + "/Mechas.mat";
        Material mat = AssetDatabase.LoadAssetAtPath<Material>(caminho);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            AssetDatabase.CreateAsset(mat, caminho);
        }
        jogo.materialMechas = mat;
    }

    // ---------- Interface ----------
    static void MontarInterface(CorteCabeloMinigame jogo)
    {
        Transform canvas = CriarUI.Canvas("Canvas Corte", 0);
        Color cor = EstiloClean.CorCartao;

        RectTransform titulo = EstiloClean.Cartao(canvas, "Titulo", new Vector2(0f, 312f), new Vector2(400f, 68f), cor);
        TMP_Text textoTitulo = EstiloClean.Texto(titulo, "Texto", "CORTE DE CABELO", EstiloClean.Titulo(), 40f, EstiloClean.Tinta);
        CriarUI.Esticar(textoTitulo.rectTransform);
        textoTitulo.rectTransform.anchoredPosition = new Vector2(0f, 3f);

        // Anel que mostra a área da ferramenta (segue o mouse)
        Image anel = CriarUI.Imagem(canvas, "Anel Mouse", EstiloClean.SpriteAnel(), new Color(1f, 1f, 1f, 0.85f));
        EstiloClean.Pos(anel.rectTransform, Vector2.zero, new Vector2(100f, 100f));
        jogo.anelMouse = anel.rectTransform;

        MontarPedido(canvas, jogo);
        MontarProgresso(canvas, jogo);
        MontarFerramentas(canvas, jogo);

        Image dica = EstiloClean.Pilula(canvas, "Como Jogar", new Vector2(0f, -334f), new Vector2(720f, 32f), new Color(1f, 1f, 1f, 0.85f));
        TMP_Text textoDica = EstiloClean.Texto(dica.transform, "Texto",
            "BOTÃO ESQUERDO CORTA, BOTÃO DIREITO GIRA, TECLAS 1, 2 E 3 TROCAM A FERRAMENTA",
            EstiloClean.CorpoForte(), 15f, EstiloClean.TintaSuave);
        CriarUI.Esticar(textoDica.rectTransform);

        MontarPainelFinal(canvas, jogo);
    }

    // Cartão da esquerda: o desenho e o nome do corte pedido
    static void MontarPedido(Transform canvas, CorteCabeloMinigame jogo)
    {
        RectTransform cartao = EstiloClean.Cartao(canvas, "Pedido", new Vector2(-505f, 20f), new Vector2(230f, 400f), EstiloClean.CorCartao);
        TMP_Text legenda = EstiloClean.Texto(cartao, "Legenda", "PEDIDO", EstiloClean.Titulo(), 30f, EstiloClean.Tinta);
        EstiloClean.Pos(legenda.rectTransform, new Vector2(0f, 162f), new Vector2(210f, 44f));

        Image moldura = CriarUI.Imagem(cartao, "Moldura", CriarUI.Circulo(), EstiloClean.Tubo);
        EstiloClean.Pos(moldura.rectTransform, new Vector2(0f, 45f), new Vector2(170f, 170f));
        jogo.imagemPedido = CriarUI.Imagem(moldura.transform, "Desenho", null, Color.white);
        jogo.imagemPedido.preserveAspect = true;
        CriarUI.Esticar(jogo.imagemPedido.rectTransform, 8f);

        Image pilula = EstiloClean.Pilula(cartao, "Corte", new Vector2(0f, -78f), new Vector2(150f, 44f), EstiloClean.Azul);
        jogo.textoPedido = EstiloClean.Texto(pilula.transform, "Texto", "CURTO", EstiloClean.Titulo(), 28f, Color.white);
        CriarUI.Esticar(jogo.textoPedido.rectTransform);
        jogo.textoPedido.rectTransform.anchoredPosition = new Vector2(0f, 2f);

        jogo.textoDescricaoPedido = EstiloClean.Texto(cartao, "Descricao", "", EstiloClean.CorpoForte(), 17f, EstiloClean.TintaSuave);
        EstiloClean.Pos(jogo.textoDescricaoPedido.rectTransform, new Vector2(0f, -140f), new Vector2(200f, 60f));
    }

    // Cartão da direita: as barras de progresso e o botão ENTREGAR
    static void MontarProgresso(Transform canvas, CorteCabeloMinigame jogo)
    {
        RectTransform cartao = EstiloClean.Cartao(canvas, "Progresso", new Vector2(505f, 20f), new Vector2(230f, 400f), EstiloClean.CorCartao);
        TMP_Text legenda = EstiloClean.Texto(cartao, "Legenda", "COMO ESTÁ", EstiloClean.Titulo(), 30f, EstiloClean.Tinta);
        EstiloClean.Pos(legenda.rectTransform, new Vector2(0f, 162f), new Vector2(210f, 44f));

        jogo.barraCerto = Barra(cartao, "NO PONTO", 95f, new Color(0.35f, 0.78f, 0.5f), out jogo.textoCerto);
        jogo.barraLongo = Barra(cartao, "AINDA LONGO", 25f, new Color(0.98f, 0.72f, 0.3f), out jogo.textoLongo);
        jogo.barraDemais = Barra(cartao, "CURTO DEMAIS", -45f, new Color(0.95f, 0.4f, 0.45f), out jogo.textoDemais);

        Button entregar = EstiloClean.Botao(cartao, "Botao ENTREGAR", "ENTREGAR", new Vector2(0f, -140f), new Vector2(180f, 60f),
            EstiloClean.Azul, EstiloClean.AzulEscuro, 30f);
        entregar.gameObject.AddComponent<BotaoAnimado>();
        UnityEventTools.AddPersistentListener(entregar.onClick, jogo.Entregar);
    }

    // Uma barra: nome e porcentagem em cima, tubo com o preenchimento embaixo
    static Image Barra(RectTransform pai, string nome, float y, Color cor, out TMP_Text textoPorcentagem)
    {
        TMP_Text rotulo = EstiloClean.Texto(pai, "Rotulo " + nome, nome, EstiloClean.CorpoForte(), 17f, EstiloClean.Tinta);
        rotulo.alignment = TextAlignmentOptions.Left;
        EstiloClean.Pos(rotulo.rectTransform, new Vector2(-18f, y + 16f), new Vector2(150f, 26f));
        textoPorcentagem = EstiloClean.Texto(pai, "Porcentagem " + nome, "0%", EstiloClean.Titulo(), 20f, EstiloClean.Tinta);
        textoPorcentagem.alignment = TextAlignmentOptions.Right;
        EstiloClean.Pos(textoPorcentagem.rectTransform, new Vector2(65f, y + 16f), new Vector2(60f, 26f));

        Image tubo = EstiloClean.Pilula(pai, "Barra " + nome, new Vector2(0f, y - 10f), new Vector2(190f, 18f), EstiloClean.Tubo);
        tubo.gameObject.AddComponent<Mask>();
        Image cheio = CriarUI.Imagem(tubo.transform, "Preenchimento", EstiloClean.SpriteBranco(), cor);
        cheio.type = Image.Type.Filled;
        cheio.fillMethod = Image.FillMethod.Horizontal;
        cheio.fillAmount = 0f;
        CriarUI.Esticar(cheio.rectTransform);
        return cheio;
    }

    // Barra de baixo: os botões das ferramentas e as setas para girar
    static void MontarFerramentas(Transform canvas, CorteCabeloMinigame jogo)
    {
        RectTransform barra = EstiloClean.Cartao(canvas, "Ferramentas", new Vector2(0f, -262f), new Vector2(620f, 92f), EstiloClean.CorCartao);

        string[] nomes = { "MÁQUINA", "TESOURA", "NAVALHA" };
        jogo.fundosFerramentas = new Image[3];
        jogo.corFerramentaEscolhida = EstiloClean.Azul;
        jogo.corTextoFerramenta = EstiloClean.Tinta;
        for (int i = 0; i < 3; i++)
        {
            Image fundo = EstiloClean.Pilula(barra, "Ferramenta " + nomes[i], new Vector2(-135f + i * 135f, 0f), new Vector2(125f, 60f), Color.white);
            fundo.raycastTarget = true;
            Button botao = fundo.gameObject.AddComponent<Button>();
            botao.targetGraphic = fundo;
            fundo.gameObject.AddComponent<BotaoAnimado>();
            UnityEventTools.AddIntPersistentListener(botao.onClick, jogo.EscolherFerramenta, i);

            TMP_Text numero = EstiloClean.Texto(fundo.transform, "Tecla", (i + 1).ToString(), EstiloClean.CorpoForte(), 14f, EstiloClean.Tinta);
            EstiloClean.Pos(numero.rectTransform, new Vector2(0f, 15f), new Vector2(100f, 20f));
            TMP_Text nome = EstiloClean.Texto(fundo.transform, "Nome", nomes[i], EstiloClean.Titulo(), 24f, EstiloClean.Tinta);
            EstiloClean.Pos(nome.rectTransform, new Vector2(0f, -6f), new Vector2(120f, 34f));
            jogo.fundosFerramentas[i] = fundo;
        }

        // Botões de girar a cabeça nas pontas
        Button esquerda = EstiloClean.Botao(barra, "Girar Esquerda", "‹", new Vector2(-258f, 0f), new Vector2(64f, 60f), EstiloClean.Lilas, EstiloClean.LilasEscuro, 44f);
        esquerda.transition = Selectable.Transition.None;
        jogo.girarEsquerda = esquerda.gameObject.AddComponent<BotaoSegurar>();
        Button direita = EstiloClean.Botao(barra, "Girar Direita", "›", new Vector2(258f, 0f), new Vector2(64f, 60f), EstiloClean.Lilas, EstiloClean.LilasEscuro, 44f);
        direita.transition = Selectable.Transition.None;
        jogo.girarDireita = direita.gameObject.AddComponent<BotaoSegurar>();
    }

    // Tela do resultado com o botão SAIR
    static void MontarPainelFinal(Transform canvas, CorteCabeloMinigame jogo)
    {
        Image painel = CriarUI.Imagem(canvas, "Painel Final", null, EstiloClean.Veu);
        painel.raycastTarget = true;
        CriarUI.Esticar(painel.rectTransform);

        RectTransform cartao = EstiloClean.Cartao(painel.transform, "Caixa Final", Vector2.zero, new Vector2(460f, 400f), EstiloClean.CartaoForte);
        Image borda = CriarUI.Imagem(cartao, "Borda Rosto", CriarUI.Circulo(), EstiloClean.Azul);
        EstiloClean.Pos(borda.rectTransform, new Vector2(0f, 120f), new Vector2(120f, 120f));
        jogo.rostoFinal = CriarUI.Imagem(borda.transform, "Rosto", jogo.rostoFeliz, Color.white);
        jogo.rostoFinal.preserveAspect = true;
        CriarUI.Esticar(jogo.rostoFinal.rectTransform, 10f);

        jogo.textoResultado = EstiloClean.Texto(cartao, "Texto Resultado", "FICOU LINDO!", EstiloClean.Titulo(), 42f, EstiloClean.Tinta);
        EstiloClean.Pos(jogo.textoResultado.rectTransform, new Vector2(0f, 20f), new Vector2(420f, 60f));
        jogo.textoDetalhe = EstiloClean.Texto(cartao, "Texto Detalhe", "", EstiloClean.CorpoForte(), 22f, EstiloClean.TintaSuave);
        EstiloClean.Pos(jogo.textoDetalhe.rectTransform, new Vector2(0f, -45f), new Vector2(420f, 70f));

        Button sair = EstiloClean.Botao(cartao, "Botao SAIR", "SAIR", new Vector2(0f, -140f), new Vector2(180f, 60f),
            EstiloClean.Rosa, EstiloClean.RosaEscuro, 32f);
        sair.gameObject.AddComponent<BotaoAnimado>();
        UnityEventTools.AddPersistentListener(sair.onClick, jogo.Encerrar);

        jogo.painelFinal = painel.gameObject;
        painel.gameObject.SetActive(false);
    }

    // ---------- Desenhos do pedido (cabeça vista de frente com o corte pedido) ----------
    static Sprite DesenhoPedido(int nivel)
    {
        string[] nomes = { "Raspado", "Curto", "Medio" };
        Color pele = new Color(0.98f, 0.8f, 0.68f);
        Color cabelo = new Color(0.4f, 0.24f, 0.13f);
        Color olho = new Color(0.22f, 0.13f, 0.1f);
        Color boca = new Color(0.82f, 0.3f, 0.38f);
        Color bochecha = new Color(1f, 0.6f, 0.62f, 0.8f);
        Vector2 centro = new Vector2(80f, 76f);

        return Desenho.SalvarSprite(PastaSprites + "/Pedido " + nomes[nivel] + ".png", 160, 160, p =>
        {
            Color c = Color.clear;
            // cabelo de trás (só no médio: desce até o queixo)
            if (nivel == 2)
                Desenho.Pintar(ref c, cabelo, Desenho.Retangulo(p, new Vector2(80f, 72f), new Vector2(54f, 44f), 22f));
            // orelhas
            Desenho.Pintar(ref c, pele, Desenho.Elipse(p, new Vector2(38f, 74f), new Vector2(9f, 13f)));
            Desenho.Pintar(ref c, pele, Desenho.Elipse(p, new Vector2(122f, 74f), new Vector2(9f, 13f)));
            // rosto
            Desenho.Pintar(ref c, pele, Desenho.Elipse(p, centro, new Vector2(42f, 48f)));

            // cabelo de cima
            float topo = Desenho.Elipse(p, new Vector2(80f, 92f), new Vector2(47f, 42f));
            if (nivel == 0)
            {
                // raspado: só uma sombrinha de cabelo, com pontinhos
                float tampa = Mathf.Max(topo, 96f - p.y);
                Desenho.Pintar(ref c, new Color(cabelo.r, cabelo.g, cabelo.b, 0.35f), tampa);
                if (tampa < 0f && Desenho.Ruido((int)p.x, (int)p.y) > 0.85f)
                    Desenho.Pintar(ref c, cabelo, -1f);
            }
            else
            {
                float altura = nivel == 1 ? 100f : 96f;          // onde a franja termina
                Desenho.Pintar(ref c, cabelo, Mathf.Max(topo, altura - p.y));
                if (nivel == 2)
                {
                    // laterais descendo até perto do queixo
                    Desenho.Pintar(ref c, cabelo, Desenho.Retangulo(p, new Vector2(38f, 70f), new Vector2(10f, 30f), 8f));
                    Desenho.Pintar(ref c, cabelo, Desenho.Retangulo(p, new Vector2(122f, 70f), new Vector2(10f, 30f), 8f));
                }
                else
                {
                    // curto: costeletas pequenas, acima das orelhas
                    Desenho.Pintar(ref c, cabelo, Desenho.Retangulo(p, new Vector2(40f, 94f), new Vector2(7f, 10f), 5f));
                    Desenho.Pintar(ref c, cabelo, Desenho.Retangulo(p, new Vector2(120f, 94f), new Vector2(7f, 10f), 5f));
                }
            }

            // olhos, bochechas e sorriso
            Desenho.Pintar(ref c, olho, Desenho.Elipse(p, new Vector2(64f, 76f), new Vector2(5f, 6.5f)));
            Desenho.Pintar(ref c, olho, Desenho.Elipse(p, new Vector2(96f, 76f), new Vector2(5f, 6.5f)));
            Desenho.Pintar(ref c, Color.white, Desenho.Elipse(p, new Vector2(65.5f, 78f), new Vector2(1.6f, 1.6f)));
            Desenho.Pintar(ref c, Color.white, Desenho.Elipse(p, new Vector2(97.5f, 78f), new Vector2(1.6f, 1.6f)));
            Desenho.Pintar(ref c, bochecha, Desenho.Elipse(p, new Vector2(56f, 62f), new Vector2(7f, 4.5f)));
            Desenho.Pintar(ref c, bochecha, Desenho.Elipse(p, new Vector2(104f, 62f), new Vector2(7f, 4.5f)));
            Desenho.Pintar(ref c, boca, Desenho.Arco(p, new Vector2(80f, 62f), 10f, 1.8f, false));
            return c;
        }, default, true);
    }

}
