using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Monta a cena da Micropigmentação a partir de uma cópia da cena da Manicure
// (mesmos painéis, tela de introdução e tela final), trocando o conteúdo:
//  - desenho do rosto (olhos e sobrancelhas falhadas) onde o jogador desenha;
//  - pedido (formato + pigmento), potes de pigmento, LIMPAR e ENTREGAR.
public static class MontarMicropigmentacao
{
    const string Cena = "Assets/Scenes/Micropigmentacao.unity";
    const string PastaSprites = "Assets/Sprites/Micropigmentacao";
    const string ImagemMostra = "Assets/Imagens/Intro/Micropigmentacao.png";

    // Transforma a cópia da cena da manicure na micropigmentação: rosto, pedido, pigmentos,
    // botões, tela final, introdução e Build Settings
    [MenuItem("Ferramentas/Montar Micropigmentacao")]
    public static void Montar()
    {
        if (EditorSceneManager.GetActiveScene().path != Cena) { Debug.LogWarning("Abra a cena " + Cena + " primeiro."); return; }

        // ----- Script do minigame no lugar do da manicure -----
        GameObject raiz = GameObject.Find("Manicure") ?? GameObject.Find("Micropigmentacao");
        foreach (var velho in raiz.GetComponents<ManicureMinigame>()) Object.DestroyImmediate(velho);
        MicropigmentacaoMinigame jogo = raiz.GetComponent<MicropigmentacaoMinigame>();
        if (jogo == null) jogo = raiz.AddComponent<MicropigmentacaoMinigame>();
        raiz.name = "Micropigmentacao";

        Transform canvas = (GameObject.Find("Canvas Manicure") ?? GameObject.Find("Canvas Micropigmentacao")).transform;
        canvas.name = "Canvas Micropigmentacao";
        Texto(canvas, "Titulo").text = "MICROPIGMENTAÇÃO";
        jogo.textoTempo = Texto(canvas, "Texto Tempo");
        jogo.textoEtapa = (canvas.Find("Texto Dedo") ?? canvas.Find("Texto Etapa")).GetComponent<TMP_Text>();
        jogo.textoEtapa.text = "LADO 1 DE 2";
        jogo.textoEtapa.name = "Texto Etapa";

        // ----- Rosto -----
        Transform rosto = canvas.Find("Caixa Jogador") ?? canvas.Find("Caixa Rosto");
        rosto.name = "Caixa Rosto";
        CriarUI.ApagarFilhos(rosto);
        EstiloClean.Pos((RectTransform)rosto, new Vector2(170f, 10f), new Vector2(760f, 400f));
        Image desenho = CriarUI.Imagem(rosto, "Rosto", DesenharRosto(), Color.white);
        desenho.raycastTarget = false;
        EstiloClean.Pos(desenho.rectTransform, Vector2.zero, new Vector2(700f, 350f));

        RawImage pintura = CriarUI.Objeto(rosto, "Pintura").gameObject.AddComponent<RawImage>();
        EstiloClean.Pos(pintura.rectTransform, Vector2.zero, new Vector2(700f, 350f));
        jogo.tela = pintura.gameObject.AddComponent<TelaPigmento>();

        jogo.guia = CriarUI.Objeto(rosto, "Guia").gameObject.AddComponent<RawImage>();
        jogo.guia.raycastTarget = false;
        EstiloClean.Pos(jogo.guia.rectTransform, Vector2.zero, new Vector2(700f, 350f));

        // ----- Pedido -----
        Transform pedido = canvas.Find("Caixa Pedido");
        CriarUI.ApagarFilhos(pedido);
        EstiloClean.Pos((RectTransform)pedido, new Vector2(170f, -255f), new Vector2(760f, 90f));
        TMP_Text legenda = EstiloClean.Texto(pedido, "Legenda", "PEDIDO", EstiloClean.Titulo(), 28f, EstiloClean.Tinta);
        EstiloClean.Pos(legenda.rectTransform, new Vector2(-280f, 0f), new Vector2(170f, 40f));
        jogo.previaPedido = CriarUI.Objeto(pedido, "Previa").gameObject.AddComponent<RawImage>();
        jogo.previaPedido.raycastTarget = false;
        EstiloClean.Pos(jogo.previaPedido.rectTransform, new Vector2(-100f, 0f), new Vector2(150f, 75f));
        jogo.textoPedido = EstiloClean.Texto(pedido, "Texto Pedido", "SOBRANCELHA ARQUEADA\nPIGMENTO CAFÉ", EstiloClean.CorpoForte(), 20f, EstiloClean.Tinta);
        EstiloClean.Pos(jogo.textoPedido.rectTransform, new Vector2(170f, 0f), new Vector2(360f, 70f));

        // ----- Painel da esquerda: pigmentos, LIMPAR e ENTREGAR -----
        Transform painel = canvas.Find("Painel Botoes");
        foreach (string nome in new[] { "Cor 5", "Cor 6", "Cor 7", "Botao FUNDO" })
            CriarUI.ApagarFilho(painel, nome);
        foreach (Transform filho in painel.Cast<Transform>().ToArray())
            if (filho.name.StartsWith("Nome Pote")) Object.DestroyImmediate(filho.gameObject);
        Texto(painel, "Texto Cores").text = "PIGMENTO";

        Vector2[] lugares = { new Vector2(-75f, 160f), new Vector2(75f, 160f), new Vector2(-75f, 55f), new Vector2(75f, 55f) };
        jogo.potes = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            Transform pote = painel.Find("Cor " + (i + 1));
            EstiloClean.Pos((RectTransform)pote, lugares[i], new Vector2(60f, 60f));
            Image img = pote.GetComponent<Image>();
            img.color = MicropigmentacaoMinigame.Pigmentos[i];
            jogo.potes[i] = img;
            Button b = pote.GetComponent<Button>();
            CriarUI.LimparCliques(b.onClick);
            UnityEventTools.AddIntPersistentListener(b.onClick, jogo.EscolherPigmento, i);

            TMP_Text nome = EstiloClean.Texto(painel, "Nome Pote " + (i + 1), MicropigmentacaoMinigame.NomesPigmentos[i], EstiloClean.CorpoForte(), 14f, EstiloClean.TintaSuave);
            EstiloClean.Pos(nome.rectTransform, lugares[i] + new Vector2(0f, -42f), new Vector2(140f, 20f));
        }

        TMP_Text agulha = Texto(painel, "Texto Pincel");
        agulha.text = "AGULHA";
        EstiloClean.Pos(agulha.rectTransform, new Vector2(-40f, -30f), new Vector2(150f, 40f));
        jogo.agulhaAtual = painel.Find("Cor Atual").GetComponent<Image>();
        EstiloClean.Pos(jogo.agulhaAtual.rectTransform, new Vector2(75f, -30f), new Vector2(56f, 56f));

        Button limpar = painel.Find("Botao LIMPAR").GetComponent<Button>();
        EstiloClean.Pos((RectTransform)limpar.transform, new Vector2(0f, -110f), new Vector2(220f, 64f));
        CriarUI.LimparCliques(limpar.onClick);
        UnityEventTools.AddVoidPersistentListener(limpar.onClick, jogo.Limpar);

        Button entregar = painel.Find("Botao ENTREGAR").GetComponent<Button>();
        CriarUI.LimparCliques(entregar.onClick);
        UnityEventTools.AddVoidPersistentListener(entregar.onClick, jogo.Entregar);

        // ----- Dica embaixo -----
        CriarUI.ApagarFilho(canvas, "Texto Modo");
        jogo.textoModo = EstiloClean.Texto(canvas, "Texto Modo", "", EstiloClean.CorpoForte(), 17f, EstiloClean.Tinta);
        EstiloClean.Pos(jogo.textoModo.rectTransform, new Vector2(170f, -325f), new Vector2(760f, 30f));

        // ----- Tela final -----
        Transform final = canvas.Find("Painel Final");
        jogo.painelFinal = final.gameObject;
        jogo.textoResultado = final.Find("Caixa Final/Texto Resultado").GetComponent<TMP_Text>();
        Button sair = final.Find("Caixa Final/Botao SAIR").GetComponent<Button>();
        CriarUI.LimparCliques(sair.onClick);
        UnityEventTools.AddVoidPersistentListener(sair.onClick, jogo.Sair);

        // ----- Tela de introdução -----
        TelaIntroducao intro = Object.FindAnyObjectByType<TelaIntroducao>(FindObjectsInactive.Include);
        intro.minigame = jogo;
        Texto(intro.transform, "Titulo").text = "Micropigmentação";
        intro.textoFala.text =
            "<color=#5E8FC8>Como jogar:</color> A cliente pede o formato e a cor. Escolha o pigmento certo " +
            "e desenhe fios curtos com o mouse dentro do contorno tracejado. Termine uma sobrancelha, aperte Entregar " +
            "e faça a outra. Não saia do contorno!\n\n" +
            "<color=#5E8FC8>Para que serve:</color> Nada de lápis toda manhã! Suas sobrancelhas ficam cheias " +
            "e desenhadas fio a fio, e duram meses. Você já acorda pronta!\n\n" +
            "<color=#5E8FC8>Com segurança:</color> Eu uso agulha descartável, luvas e pigmento próprio " +
            "pra pele, e faço o teste de alergia antes. Pode confiar!";
        // O "dedo" da mostra desenha fios na sobrancelha da esquerda e aperta ENTREGAR
        intro.caminho = new[] { new Vector2(-170f, 95f), new Vector2(15f, 30f), new Vector2(-25f, 40f), new Vector2(-65f, 45f), new Vector2(-105f, 40f), new Vector2(-188f, -40f) };
        Sprite mostra = SpriteMostra();
        if (mostra != null)
            intro.transform.Find("Moldura/Mostra").GetComponent<Image>().sprite = mostra;

        // ----- Cena no Build Settings -----
        var cenas = EditorBuildSettings.scenes.ToList();
        if (!cenas.Any(c => c.path == Cena))
        {
            cenas.Add(new EditorBuildSettingsScene(Cena, true));
            EditorBuildSettings.scenes = cenas.ToArray();
        }

        EditorUtility.SetDirty(jogo);
        EditorUtility.SetDirty(intro);
        EditorSceneManager.MarkSceneDirty(raiz.scene);
        Debug.Log("Micropigmentação montada.");
    }

    // ---------- Ajudantes ----------

    // Pega o texto (TMP) de um filho pelo nome
    static TMP_Text Texto(Transform pai, string nome) => pai.Find(nome).GetComponent<TMP_Text>();



    // A imagem da mostra da introdução (uma foto do jogo, se já existir)
    static Sprite SpriteMostra()
    {
        TextureImporter imp = AssetImporter.GetAtPath(ImagemMostra) as TextureImporter;
        if (imp == null) return null;
        if (imp.textureType != TextureImporterType.Sprite)
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(ImagemMostra);
    }

    // ---------- Desenho do rosto (512 x 256): pele, olhos e sobrancelhas falhadas ----------

    // Desenha e salva a imagem do rosto
    static Sprite DesenharRosto()
    {
        return Desenho.SalvarSprite(PastaSprites + "/Rosto.png", 512, 256, PixelRosto, default, true);
    }

    // Cor de cada pixel do rosto: pele, nariz, olhos, cílios e a sobrancelha falhada
    static Color PixelRosto(Vector2 p)
    {
        // Pele com um sombreado leve nas bordas
        float vx = (p.x - 256f) / 256f, vy = (p.y - 140f) / 140f;
        Color c = new Color(0.97f, 0.82f, 0.72f) * (1f - 0.07f * vx * vx - 0.05f * vy * vy);
        c.a = 1f;

        // O rosto é simétrico: desenha só a metade da esquerda (espelhando a da direita)
        Vector2 q = p.x > 256f ? new Vector2(512f - p.x, p.y) : p;

        // Sombra do nariz
        if (q.y < 125f)
        {
            Color sombra = new Color(0.86f, 0.66f, 0.56f, 0.35f * Mathf.Clamp01((125f - q.y) / 40f));
            Desenho.Pintar(ref c, sombra, Mathf.Abs(q.x - 230f) - 7f);
        }

        Vector2 olho = new Vector2(150f, 95f);
        // Dobra da pálpebra
        if (q.y > olho.y + 12f)
            Desenho.Pintar(ref c, new Color(0.82f, 0.62f, 0.54f, 0.5f), Mathf.Abs(Desenho.Elipse(q, olho + new Vector2(0f, 4f), new Vector2(60f, 30f))) - 1.2f);

        // Olho: branco, íris, pupila e brilho
        float branco = Desenho.Elipse(q, olho, new Vector2(52f, 20f));
        Desenho.Pintar(ref c, new Color(0.98f, 0.97f, 0.96f), branco);
        Desenho.Pintar(ref c, new Color(0.45f, 0.30f, 0.20f), Mathf.Max(Desenho.Elipse(q, olho + new Vector2(0f, -2f), new Vector2(16f, 16f)), branco));
        Desenho.Pintar(ref c, new Color(0.10f, 0.07f, 0.06f), Mathf.Max(Desenho.Elipse(q, olho + new Vector2(0f, -2f), new Vector2(7f, 7f)), branco));
        Desenho.Pintar(ref c, Color.white, Desenho.Elipse(q, olho + new Vector2(5f, 3f), new Vector2(3f, 3f)));

        // Pálpebra de cima (linha escura) e cílios
        Color escuro = new Color(0.28f, 0.18f, 0.16f);
        if (q.y > olho.y - 8f)
            Desenho.Pintar(ref c, escuro, Mathf.Abs(Desenho.Elipse(q, olho, new Vector2(53f, 21f))) - 1.8f);
        for (int i = 0; i < 6; i++)
        {
            float ang = Mathf.Lerp(150f, 100f, i / 5f) * Mathf.Deg2Rad;
            Vector2 raiz = olho + new Vector2(Mathf.Cos(ang) * 53f, Mathf.Sin(ang) * 21f);
            Vector2 cilio = raiz + new Vector2(-5f, 5f);
            Desenho.Pintar(ref c, escuro, Desenho.Retangulo(Desenho.Girar(q, cilio, 35f + i * 4f), cilio, new Vector2(1f, 5f), 1f));
        }

        // Sobrancelha natural, falhada: poucos fios claros
        Color fio = new Color(0.50f, 0.36f, 0.25f, 0.35f);
        for (int k = 0; k < 28; k++)
        {
            Vector2 centro = new Vector2(95f + Desenho.Ruido(k, 1) * 105f, 147f + Desenho.Ruido(k, 2) * 22f);
            if ((q - centro).sqrMagnitude > 100f) continue;
            float inclinacao = Mathf.Lerp(55f, 25f, (centro.x - 95f) / 105f);
            Desenho.Pintar(ref c, fio, Desenho.Retangulo(Desenho.Girar(q, centro, inclinacao), centro, new Vector2(0.8f, 6f), 0.8f));
        }
        return c;
    }
}
