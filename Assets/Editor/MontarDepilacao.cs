using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Montador da interface do minigame de depilação (estilo clean, ver EstiloClean).
// Menu: Ferramentas > Montar Interface Depilação. Abre a cena Depilacao, refaz o "Canvas Depilacao",
// ajusta a câmera (inclinada) e liga tudo ao DepilacaoMinigame.
// A tela de introdução, a pele e os valores do jogo (velocidade, pontos...) não são mexidos.
public static class MontarDepilacao
{
    public const string Caminho = "Assets/Scenes/Depilacao.unity";
    const string PastaMateriais = "Assets/Materials/Depilacao";

    // Item do menu: pergunta antes de refazer e monta a interface da depilação
    [MenuItem("Ferramentas/Montar Interface Depilação")]
    static void MenuMontar()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        if (!CriarUI.Confirmar("a interface da depilação"))
            return;
        Montar();
    }

    // Ajusta a câmera e os materiais da cena e refaz a interface
    public static string Montar()
    {
        var cena = EditorSceneManager.OpenScene(Caminho, OpenSceneMode.Single);
        DepilacaoMinigame jogo = Object.FindAnyObjectByType<DepilacaoMinigame>() ?? throw new System.Exception("DepilacaoMinigame não encontrado na cena");
        Directory.CreateDirectory(PastaMateriais);

        // Câmera inclinada (dá para ver os pelos em pé) e fundo claro
        Transform pele = jogo.areaPele;
        jogo.camMinigame.transform.position = pele.position + new Vector3(0f, 1.15f, -0.95f);
        jogo.camMinigame.transform.LookAt(pele.position + new Vector3(0f, 0f, -0.02f));
        jogo.camMinigame.clearFlags = CameraClearFlags.SolidColor;
        jogo.camMinigame.backgroundColor = EstiloClean.FundoCena;

        jogo.materialCamadaCera = MaterialCamadaCera();
        jogo.materialMechas = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Corte/Mechas.mat");
        jogo.rostoNeutro = Rosto("Neutra");
        jogo.rostoDor = Rosto("Insatisfeita");
        jogo.rostoFeliz = Rosto("Satisfeita");

        GameObject antigo = GameObject.Find("Canvas Depilacao");
        if (antigo != null)
            Object.DestroyImmediate(antigo);
        MontarInterface(jogo);

        EditorUtility.SetDirty(jogo);
        EditorSceneManager.MarkSceneDirty(cena);
        EditorSceneManager.SaveScene(cena);
        return "interface montada: " + Caminho;
    }

    // Título, etapas, mensagem, cartão da cliente, barra de puxar e "Esc para sair"
    static void MontarInterface(DepilacaoMinigame jogo)
    {
        // Ordem -1: a tela de introdução fica por cima até apertar COMEÇAR
        Transform canvas = CriarUI.Canvas("Canvas Depilacao", -1);

        RectTransform titulo = EstiloClean.Cartao(canvas, "Titulo", new Vector2(0f, 314f), new Vector2(340f, 60f), EstiloClean.CorCartao);
        TMP_Text textoTitulo = EstiloClean.Texto(titulo, "Texto", "DEPILAÇÃO", EstiloClean.Titulo(), 36f, EstiloClean.Tinta);
        CriarUI.Esticar(textoTitulo.rectTransform);

        // As 2 etapas
        string[] nomes = { "1. CERA", "2. PUXAR" };
        jogo.passos = new Image[nomes.Length];
        for (int i = 0; i < nomes.Length; i++)
        {
            Image passo = EstiloClean.Pilula(canvas, "Etapa " + (i + 1), new Vector2(-75f + i * 150f, 254f), new Vector2(136f, 36f), Color.white);
            TMP_Text t = EstiloClean.Texto(passo.transform, "Texto", nomes[i], EstiloClean.CorpoForte(), 17f, EstiloClean.TintaSuave);
            CriarUI.Esticar(t.rectTransform);
            jogo.passos[i] = passo;
        }
        jogo.corPassoAtual = EstiloClean.Azul;
        jogo.corPassoFeito = EstiloJogo.CorAcerto;
        jogo.corTextoPassoFuturo = EstiloClean.TintaSuave;

        Image caixaMensagem = EstiloClean.Pilula(canvas, "Caixa Mensagem", new Vector2(0f, 204f), new Vector2(620f, 40f), EstiloClean.CorCartao);
        jogo.textoMensagem = EstiloClean.Texto(caixaMensagem.transform, "Texto Mensagem", "", EstiloClean.Corpo(), 18f, EstiloClean.Tinta);
        CriarUI.Esticar(jogo.textoMensagem.rectTransform);

        MontarCliente(canvas, jogo);
        MontarBarra(canvas, jogo);

        TMP_Text esc = EstiloClean.Texto(canvas, "Texto ESC", "ESC PARA SAIR", EstiloClean.Corpo(), 15f, EstiloClean.TintaSuave);
        CriarUI.Ancorar(esc.rectTransform, new Vector2(1f, 0f), new Vector2(-24f, 16f), new Vector2(200f, 24f));
        esc.alignment = TextAlignmentOptions.Right;

        MontarPainelFinal(canvas, jogo);
    }

    // Cartão da cliente com o rosto e o texto da reação
    static void MontarCliente(Transform canvas, DepilacaoMinigame jogo)
    {
        RectTransform cartao = EstiloClean.Cartao(canvas, "Cliente", new Vector2(-505f, 20f), new Vector2(220f, 280f), EstiloClean.CorCartao);
        TMP_Text legenda = EstiloClean.Texto(cartao, "Legenda", "CLIENTE", EstiloClean.Titulo(), 26f, EstiloClean.Tinta);
        EstiloClean.Pos(legenda.rectTransform, new Vector2(0f, 105f), new Vector2(200f, 40f));

        Image borda = CriarUI.Imagem(cartao, "Borda Rosto", CriarUI.Circulo(), EstiloClean.Azul);
        EstiloClean.Pos(borda.rectTransform, new Vector2(0f, 10f), new Vector2(120f, 120f));
        Image miolo = CriarUI.Imagem(borda.transform, "Fundo Rosto", CriarUI.Circulo(), Color.white);
        CriarUI.Esticar(miolo.rectTransform, 5f);
        jogo.rostoCliente = CriarUI.Imagem(borda.transform, "Rosto", jogo.rostoNeutro, Color.white);
        jogo.rostoCliente.preserveAspect = true;
        CriarUI.Esticar(jogo.rostoCliente.rectTransform, 14f);

        jogo.textoReacao = EstiloClean.Texto(cartao, "Reacao", "", EstiloClean.Titulo(), 28f, EstiloJogo.CorErro);
        EstiloClean.Pos(jogo.textoReacao.rectTransform, new Vector2(0f, -95f), new Vector2(200f, 40f));
    }

    // Barra de baixo: progresso nas etapas 1 e 2; zona verde + marcador na etapa 3
    static void MontarBarra(Transform canvas, DepilacaoMinigame jogo)
    {
        RectTransform cartao = EstiloClean.Cartao(canvas, "Barra", new Vector2(0f, -286f), new Vector2(640f, 100f), EstiloClean.CorCartao);
        jogo.textoPontos = EstiloClean.Texto(cartao, "Texto Pontos", "", EstiloClean.CorpoForte(), 18f, EstiloClean.Tinta);
        EstiloClean.Pos(jogo.textoPontos.rectTransform, new Vector2(0f, 26f), new Vector2(600f, 28f));

        RectTransform area = CriarUI.Objeto(cartao, "Area");
        EstiloClean.Pos(area, new Vector2(0f, -14f), new Vector2(580f, 24f));

        Image trilho = EstiloClean.Pilula(area, "Trilho", Vector2.zero, new Vector2(580f, 24f), EstiloClean.Tubo);
        CriarUI.Esticar(trilho.rectTransform);
        trilho.gameObject.AddComponent<Mask>();

        Image cheio = CriarUI.Imagem(trilho.transform, "Preenchimento", EstiloClean.SpriteBranco(), Color.white);
        cheio.type = Image.Type.Filled;
        cheio.fillMethod = Image.FillMethod.Horizontal;
        cheio.fillAmount = 0f;
        CriarUI.Esticar(cheio.rectTransform);
        jogo.preenchimentoBarra = cheio;

        Image zona = CriarUI.Imagem(trilho.transform, "Zona Verde", null, new Color(0.45f, 0.82f, 0.62f));
        RectTransform rz = zona.rectTransform;
        rz.anchorMin = new Vector2(0.4f, 0f);
        rz.anchorMax = new Vector2(0.6f, 1f);
        rz.offsetMin = rz.offsetMax = Vector2.zero;
        jogo.zonaVerde = zona.gameObject;

        // O marcador fica fora da máscara para passar um pouquinho da barra (fica mais fácil de ver)
        Image marcador = CriarUI.Imagem(area, "Marcador", null, Color.black);
        RectTransform rm = marcador.rectTransform;
        rm.anchorMin = new Vector2(0.5f, 0f);
        rm.anchorMax = new Vector2(0.5f, 1f);
        rm.pivot = new Vector2(0.5f, 0.5f);
        rm.sizeDelta = new Vector2(6f, 14f);
        rm.anchoredPosition = Vector2.zero;
        jogo.marcador = rm;
    }

    // Tela do resultado com o rosto, a nota e o botão SAIR
    static void MontarPainelFinal(Transform canvas, DepilacaoMinigame jogo)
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

        jogo.textoResultado = EstiloClean.Texto(cartao, "Texto Resultado", "PERFEITO!", EstiloClean.Titulo(), 38f, EstiloClean.Tinta);
        EstiloClean.Pos(jogo.textoResultado.rectTransform, new Vector2(0f, 20f), new Vector2(420f, 60f));
        jogo.textoDetalhe = EstiloClean.Texto(cartao, "Texto Detalhe", "", EstiloClean.CorpoForte(), 22f, EstiloClean.TintaSuave);
        EstiloClean.Pos(jogo.textoDetalhe.rectTransform, new Vector2(0f, -45f), new Vector2(420f, 70f));

        Button sair = EstiloClean.Botao(cartao, "Botao SAIR", "SAIR", new Vector2(0f, -140f), new Vector2(180f, 60f),
            EstiloClean.Azul, EstiloClean.AzulEscuro, 32f);
        sair.gameObject.AddComponent<BotaoAnimado>();
        UnityEventTools.AddPersistentListener(sair.onClick, jogo.Sair);

        jogo.painelFinal = painel.gameObject;
        painel.gameObject.SetActive(false);
    }

    // Material transparente (sem luz) para a camada de cera pintada na pele
    static Material MaterialCamadaCera()
    {
        string caminho = PastaMateriais + "/Camada Cera.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(caminho);
        if (m != null) return m;
        m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        m.SetFloat("_Surface", 1f);
        m.SetFloat("_Blend", 0f);
        m.SetFloat("_ZWrite", 0f);
        m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetOverrideTag("RenderType", "Transparent");
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        m.color = Color.white;
        AssetDatabase.CreateAsset(m, caminho);
        return m;
    }

    // Carrega o sprite de um rosto (ou um círculo, se o arquivo não existir)
    static Sprite Rosto(string nome)
    {
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/Aprovacao/" + nome + ".png");
        return s != null ? s : CriarUI.Circulo();
    }

}
