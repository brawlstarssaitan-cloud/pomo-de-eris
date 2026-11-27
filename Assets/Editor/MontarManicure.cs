using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

// Manicure com escolha de desenho:
//  - cria os desenhos novos (listras, francesinha, lua, borboleta, laço, folha);
//  - diminui a unha do pedido e coloca embaixo dela os botões de desenho
//    (linha de cima = à mão, linha de baixo = adesivo);
//  - coloca o contorno-guia e a prévia do adesivo em cima da unha do jogador.
public static class MontarManicure
{
    const string Pasta = "Assets/Sprites/Manicure";
    const int L = 128, A = 176;                         // tamanho das imagens da unha
    static readonly Vector2 Centro = new Vector2(64f, 88f);

    // Cria os desenhos novos, a lista de botões de desenho, o contorno e a prévia do adesivo
    [MenuItem("Ferramentas/Montar Manicure")]
    public static void Montar()
    {
        ManicureMinigame jogo = Object.FindAnyObjectByType<ManicureMinigame>(FindObjectsInactive.Include);
        if (jogo == null) { Debug.LogWarning("Abra a cena Manicure primeiro."); return; }

        Texture2D unha = AssetDatabase.LoadAssetAtPath<Texture2D>(Pasta + "/Unha.png");

        // ----- Desenhos -----
        jogo.desenhos = new[]
        {
            Novo("BOLINHAS", Carregar("Bolinhas"), true),
            Novo("CORAÇÃO", Carregar("Coracao"), true),
            Novo("LISTRAS", Gerar("Listras", unha, Listras), true),
            Novo("FRANCESINHA", Gerar("Francesinha", unha, Francesinha), true),
            Novo("LUA", Gerar("Lua", unha, Lua), true),
            Novo("FLOR", Carregar("Flor"), false),
            Novo("ESTRELA", Carregar("Estrela"), false),
            Novo("BORBOLETA", Gerar("Borboleta", unha, Borboleta), false),
            Novo("LAÇO", Gerar("Laco", unha, Laco), false),
            Novo("FOLHA", Gerar("Folha", unha, Folha), false),
        };

        // ----- Caixa do pedido: unha menor e os botões embaixo -----
        Transform pedido = GameObject.Find("Canvas Manicure/Caixa Pedido").transform;
        EstiloClean.Pos((RectTransform)pedido.Find("Dedo"), new Vector2(0f, 72f), new Vector2(110f, 226f));
        RectTransform unhaPedido = (RectTransform)pedido.Find("Unha");
        EstiloClean.Pos(unhaPedido, new Vector2(0f, 119f), new Vector2(88f, 121f));
        EstiloClean.Pos((RectTransform)unhaPedido.Find("Desenho"), Vector2.zero, new Vector2(88f, 121f));

        CriarUI.ApagarFilho(pedido, "Desenhos");
        RectTransform caixa = CriarUI.Objeto(pedido, "Desenhos");
        EstiloClean.Pos(caixa, Vector2.zero, new Vector2(300f, 520f));

        jogo.textoDesenho = EstiloClean.Texto(caixa, "Nome Desenho", "BOLINHAS", EstiloClean.Titulo(), 22f, EstiloClean.Tinta);
        EstiloClean.Pos(jogo.textoDesenho.rectTransform, new Vector2(0f, -60f), new Vector2(280f, 30f));
        Legenda(caixa, "À MÃO", -88f);
        Legenda(caixa, "ADESIVO", -166f);

        jogo.corBotao = new Color(0.74f, 0.64f, 0.82f);
        jogo.corBotaoEscolhido = EstiloClean.Azul;
        Sprite spriteUnha = AssetDatabase.LoadAssetAtPath<Sprite>(Pasta + "/Unha.png");
        jogo.botoesDesenho = new Image[jogo.desenhos.Length];
        for (int i = 0; i < jogo.desenhos.Length; i++)
        {
            float x = -108f + 54f * (i % 5);
            float y = i < 5 ? -124f : -202f;
            Image fundo = CriarUI.Imagem(caixa, "Desenho " + jogo.desenhos[i].nome, spriteUnha, jogo.corBotao);
            EstiloClean.Pos(fundo.rectTransform, new Vector2(x, y), new Vector2(40f, 55f));
            fundo.raycastTarget = true;
            Image figura = CriarUI.Imagem(fundo.transform, "Figura", jogo.desenhos[i].imagem, Color.white);
            figura.raycastTarget = false;
            CriarUI.Esticar(figura.rectTransform);

            Button botao = fundo.gameObject.AddComponent<Button>();
            botao.targetGraphic = fundo;
            ColorBlock cores = botao.colors;
            cores.highlightedColor = new Color(1.08f, 1.08f, 1.08f);
            cores.pressedColor = new Color(0.9f, 0.9f, 0.9f);
            botao.colors = cores;
            UnityEventTools.AddIntPersistentListener(botao.onClick, jogo.EscolherDesenho, i);
            jogo.botoesDesenho[i] = fundo;
        }

        // ----- Texto de instrução embaixo das unhas -----
        Transform canvas = GameObject.Find("Canvas Manicure").transform;
        CriarUI.ApagarFilho(canvas, "Texto Modo");
        jogo.textoModo = EstiloClean.Texto(canvas, "Texto Modo", "", EstiloClean.CorpoForte(), 17f, EstiloClean.Tinta);
        EstiloClean.Pos(jogo.textoModo.rectTransform, new Vector2(230f, -315f), new Vector2(680f, 30f));

        // ----- Contorno e prévia do adesivo na unha do jogador -----
        Transform tela = jogo.tela.transform;
        CriarUI.ApagarFilho(tela, "Adesivo Previa");
        CriarUI.ApagarFilho(tela, "Guia");
        RawImage previa = CriarUI.Objeto(tela, "Adesivo Previa").gameObject.AddComponent<RawImage>();
        previa.color = new Color(1f, 1f, 1f, 0.6f);
        previa.raycastTarget = false;
        previa.enabled = false;
        EstiloClean.Pos(previa.rectTransform, Vector2.zero, ((RectTransform)tela).sizeDelta);
        jogo.tela.fantasma = previa;

        RawImage guia = CriarUI.Objeto(tela, "Guia").gameObject.AddComponent<RawImage>();
        guia.raycastTarget = false;
        CriarUI.Esticar(guia.rectTransform);
        jogo.guia = guia;

        EditorUtility.SetDirty(jogo);
        EditorUtility.SetDirty(jogo.tela);
        EditorSceneManager.MarkSceneDirty(jogo.gameObject.scene);
        Debug.Log("Manicure montada.");
    }

    // Junta nome, imagem e tipo (à mão ou adesivo) de um desenho
    static DesenhoUnha Novo(string nome, Sprite imagem, bool aMao)
    {
        return new DesenhoUnha { nome = nome, imagem = imagem, aMao = aMao };
    }

    // Carrega um desenho que já existe na pasta da manicure
    static Sprite Carregar(string nome)
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(Pasta + "/" + nome + ".png");
    }

    // Texto pequeno em cima de uma linha de botões ("À MÃO", "ADESIVO")
    static void Legenda(Transform pai, string texto, float y)
    {
        TMP_Text t = EstiloClean.Texto(pai, "Legenda " + texto, texto, EstiloClean.CorpoForte(), 14f, EstiloClean.TintaSuave);
        EstiloClean.Pos(t.rectTransform, new Vector2(0f, y), new Vector2(280f, 20f));
    }

    // Desenha a imagem (branca, só dentro da unha) e deixa ela legível pelo jogo
    static Sprite Gerar(string nome, Texture2D unha, System.Func<Vector2, float> forma)
    {
        string caminho = Pasta + "/" + nome + ".png";
        Sprite s = Desenho.SalvarSprite(caminho, L, A, p =>
        {
            float a = Mathf.Clamp01(0.5f - forma(p));
            a *= unha.GetPixel((int)p.x, (int)p.y).a > 0.5f ? 1f : 0f;
            return new Color(1f, 1f, 1f, a);
        }, default, true);

        TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(caminho);
        if (!imp.isReadable)
        {
            imp.isReadable = true;
            imp.SaveAndReimport();
            s = AssetDatabase.LoadAssetAtPath<Sprite>(caminho);
        }
        return s;
    }

    // ----- Formas (negativo = dentro do desenho) -----

    // Faixas inclinadas
    static float Listras(Vector2 p)
    {
        Vector2 q = Desenho.Girar(p, Centro, 30f);
        return Mathf.Abs(Mathf.Repeat(q.y, 36f) - 18f) - 6f;
    }

    // A ponta da unha, com a borda em forma de sorriso
    static float Francesinha(Vector2 p)
    {
        float curva = 130f + 0.006f * (p.x - 64f) * (p.x - 64f);
        return curva - p.y;   // a ponta da unha, com a borda em "sorriso"
    }

    // Lua crescente (um círculo menos outro círculo)
    static float Lua(Vector2 p)
    {
        return Mathf.Max(Desenho.Elipse(p, Centro, new Vector2(32f, 32f)),
                         -Desenho.Elipse(p, Centro + new Vector2(14f, 10f), new Vector2(27f, 27f)));
    }

    // Corpo fino e quatro asas (duas grandes em cima, duas menores embaixo)
    static float Borboleta(Vector2 p)
    {
        float d = Desenho.Elipse(p, new Vector2(64f, 88f), new Vector2(5f, 28f)); // corpo
        for (int lado = -1; lado <= 1; lado += 2)
        {
            Vector2 cima = new Vector2(64f + lado * 22f, 104f), baixo = new Vector2(64f + lado * 16f, 72f);
            d = Mathf.Min(d, Desenho.Elipse(Desenho.Girar(p, cima, lado * 20f), cima, new Vector2(20f, 16f)));
            d = Mathf.Min(d, Desenho.Elipse(Desenho.Girar(p, baixo, -lado * 20f), baixo, new Vector2(14f, 11f)));
        }
        return d;
    }

    // Nó no meio, duas "orelhas" e duas pontas caindo
    static float Laco(Vector2 p)
    {
        Vector2 no = new Vector2(64f, 96f);
        float d = Desenho.Elipse(p, no, new Vector2(9f, 9f));
        for (int lado = -1; lado <= 1; lado += 2)
        {
            Vector2 orelha = new Vector2(64f + lado * 22f, 98f);
            d = Mathf.Min(d, Desenho.Elipse(Desenho.Girar(p, orelha, -lado * 22f), orelha, new Vector2(20f, 12f)));
            Vector2 ponta = new Vector2(64f + lado * 10f, 72f);
            d = Mathf.Min(d, Desenho.Retangulo(Desenho.Girar(p, ponta, -lado * 20f), ponta, new Vector2(4f, 20f), 3f));
        }
        return d;
    }

    // Folha inclinada com a nervura do meio vazada
    static float Folha(Vector2 p)
    {
        Vector2 q = Desenho.Girar(p, Centro, -25f);
        float folha = Desenho.Elipse(q, Centro, new Vector2(18f, 44f));
        float nervura = Mathf.Max(Mathf.Abs(q.x - Centro.x) - 1.5f, Mathf.Abs(q.y - Centro.y) - 36f);
        return Mathf.Max(folha, -nervura);
    }
}
