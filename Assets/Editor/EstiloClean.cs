using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;
using TMPro;

// Estilo "cleancore" da interface do jogo (só usado no editor, pelos montadores):
// muito branco, azul-bebê, painéis de vidro fosco,
// sombras quase invisíveis e a fonte Quicksand (gratuita, licença OFL, em Assets/Fonts/Hidro).
public static class EstiloClean
{
    const string PastaFontes = "Assets/Fonts/Hidro";
    const string PastaSprites = "Assets/Sprites/Hidro";

    // ---------- Cores ----------
    public static readonly Color Tinta = new Color(0.24f, 0.30f, 0.38f);         // texto principal (cinza-azulado)
    public static readonly Color TintaSuave = new Color(0.50f, 0.57f, 0.66f);    // texto secundário
    public static readonly Color Azul = new Color(0.42f, 0.62f, 0.84f);          // destaque / botão principal
    public static readonly Color AzulEscuro = new Color(0.33f, 0.51f, 0.72f);
    public static readonly Color Rosa = new Color(0.90f, 0.58f, 0.68f);          // botão secundário (blush)
    public static readonly Color RosaEscuro = new Color(0.78f, 0.47f, 0.57f);
    public static readonly Color Lilas = new Color(0.62f, 0.66f, 0.82f);         // botão terciário (lavanda acinzentada)
    public static readonly Color LilasEscuro = new Color(0.50f, 0.54f, 0.70f);
    public static readonly Color CorCartao = new Color(1f, 1f, 1f, 0.8f);        // vidro fosco
    public static readonly Color CartaoForte = new Color(1f, 1f, 1f, 0.95f);     // caixas por cima de tudo (resultado)
    public static readonly Color Tubo = new Color(0.88f, 0.92f, 0.96f);          // trilho de barras
    public static readonly Color FundoCena = new Color(0.96f, 0.76f, 0.83f);     // fundo das telas 2D (rosa)
    public static readonly Color Veu = new Color(0.96f, 0.8f, 0.86f, 0.6f);      // véu rosado atrás do resultado
    public static readonly Color Sombra = new Color(0.35f, 0.45f, 0.6f, 0.13f);

    // ---------- Fontes ----------
    public static TMP_FontAsset Titulo() { return Fonte("Quicksand-Bold"); }
    public static TMP_FontAsset Corpo() { return Fonte("Quicksand-SemiBold"); }
    public static TMP_FontAsset CorpoForte() { return Fonte("Quicksand-Bold"); }

    // Material do título com contorno (usado pelo Aplicar Estilo Clean)
    public static Material TituloComContorno()
    {
        return AssetDatabase.LoadAssetAtPath<Material>(PastaFontes + "/Quicksand Contorno.mat");
    }

    // Cria (uma vez) o Font Asset do TextMeshPro a partir do arquivo .ttf
    static TMP_FontAsset Fonte(string nome)
    {
        string caminho = PastaFontes + "/" + nome + " SDF.asset";
        TMP_FontAsset existente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(caminho);
        if (existente != null)
            return existente;

        Font ttf = AssetDatabase.LoadAssetAtPath<Font>(PastaFontes + "/" + nome + ".ttf");
        TMP_FontAsset fonte = TMP_FontAsset.CreateFontAsset(ttf, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
        fonte.name = nome + " SDF";
        AssetDatabase.CreateAsset(fonte, caminho);
        fonte.atlasTextures[0].name = nome + " Atlas";
        AssetDatabase.AddObjectToAsset(fonte.atlasTextures[0], fonte);
        fonte.material.name = nome + " Material";
        AssetDatabase.AddObjectToAsset(fonte.material, fonte);

        // Já desenha as letras do português no atlas
        fonte.TryAddCharacters("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789" +
                               "ÁÀÂÃÉÊÍÓÔÕÚÇáàâãéêíóôõúç .,;:!?¡¿-+/%()\"'·…‹›");
        EditorUtility.SetDirty(fonte);
        AssetDatabase.SaveAssets();
        return fonte;
    }

    // ---------- Imagens (desenhadas por código, ficam em Assets/Sprites/Hidro) ----------
    // Quadradinho branco (para barras que enchem)
    public static Sprite SpriteBranco()
    {
        return Desenho.SalvarSprite(PastaSprites + "/Branco.png", 8, 8, p => Color.white);
    }

    // Retângulo branco bem arredondado (fundo dos cartões)
    public static Sprite SpriteCartao()
    {
        return Desenho.SalvarSprite(PastaSprites + "/Cartao.png", 128, 128,
            p => new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - Desenho.Retangulo(p, new Vector2(64f, 64f), new Vector2(64f, 64f), 36f))),
            new Vector4(40, 40, 40, 40));
    }

    // Mancha suave e esfumaçada (sombra embaixo dos cartões)
    static Sprite SpriteSombra()
    {
        return Desenho.SalvarSprite(PastaSprites + "/Sombra.png", 128, 128, p =>
        {
            float d = Desenho.Retangulo(p, new Vector2(64f, 64f), new Vector2(40f, 40f), 24f);
            float a = 1f - Mathf.SmoothStep(-6f, 22f, d);
            return new Color(1f, 1f, 1f, a);
        }, new Vector4(60, 60, 60, 60));
    }

    // Pílula branca (retângulo com as pontas redondas) para botões e etiquetas
    public static Sprite SpritePilula()
    {
        return Desenho.SalvarSprite(PastaSprites + "/Pilula.png", 64, 64,
            p => new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - Desenho.Retangulo(p, new Vector2(32f, 32f), new Vector2(32f, 32f), 31.5f))),
            new Vector4(31, 31, 31, 31));
    }

    // Anel branco (círculo só com a borda)
    public static Sprite SpriteAnel()
    {
        return Desenho.SalvarSprite(PastaSprites + "/Anel.png", 128, 128, p =>
        {
            float d = Vector2.Distance(p, new Vector2(64f, 64f));
            float a = Mathf.Clamp01(0.5f - (Mathf.Abs(d - 56f) - 7f));
            return new Color(1f, 1f, 1f, a);
        });
    }

    // ---------- Peças da interface ----------

    // Cartão de vidro fosco com sombra bem leve. Devolve o "conteúdo" (onde colocar o que vai dentro).
    public static RectTransform Cartao(Transform pai, string nome, Vector2 posicao, Vector2 tamanho, Color cor)
    {
        RectTransform raiz = CriarUI.Objeto(pai, nome);
        Pos(raiz, posicao, tamanho);

        Image sombra = CriarUI.Imagem(raiz, "Sombra", SpriteSombra(), Sombra);
        sombra.type = Image.Type.Sliced;
        CriarUI.Esticar(sombra.rectTransform, -22f);
        sombra.rectTransform.anchoredPosition = new Vector2(0f, -5f);

        Image fundo = CriarUI.Imagem(raiz, "Fundo", SpriteCartao(), cor);
        fundo.type = Image.Type.Sliced;
        fundo.pixelsPerUnitMultiplier = 1.4f;
        CriarUI.Esticar(fundo.rectTransform);
        return raiz;
    }

    // Cria uma pílula colorida na posição e tamanho pedidos
    public static Image Pilula(Transform pai, string nome, Vector2 posicao, Vector2 tamanho, Color cor)
    {
        Image img = CriarUI.Imagem(pai, nome, SpritePilula(), cor);
        img.type = Image.Type.Sliced;
        Pos(img.rectTransform, posicao, tamanho);
        return img;
    }

    // Cria um texto centralizado com a fonte, o tamanho e a cor pedidos
    public static TextMeshProUGUI Texto(Transform pai, string nome, string conteudo, TMP_FontAsset fonte, float tamanho, Color cor)
    {
        TextMeshProUGUI t = CriarUI.Objeto(pai, nome).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = fonte;
        t.fontSize = tamanho;
        t.color = cor;
        t.text = conteudo;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    // Botão em pílula, liso, com uma sombrinha colorida bem suave embaixo
    public static Button Botao(Transform pai, string nome, string conteudo, Vector2 posicao, Vector2 tamanho, Color cor, Color corBase, float tamanhoTexto)
    {
        RectTransform raiz = CriarUI.Objeto(pai, nome);
        Pos(raiz, posicao, tamanho);

        Image baseImg = CriarUI.Imagem(raiz, "Base", SpritePilula(), new Color(corBase.r, corBase.g, corBase.b, 0.35f));
        baseImg.type = Image.Type.Sliced;
        CriarUI.Esticar(baseImg.rectTransform);
        baseImg.rectTransform.offsetMin = new Vector2(0f, -3f);
        baseImg.rectTransform.offsetMax = new Vector2(0f, -3f);

        Image face = CriarUI.Imagem(raiz, "Face", SpritePilula(), cor);
        face.type = Image.Type.Sliced;
        face.raycastTarget = true;
        CriarUI.Esticar(face.rectTransform);

        TextMeshProUGUI texto = Texto(face.transform, "Texto", conteudo, Titulo(), tamanhoTexto * 0.85f, Color.white);
        texto.characterSpacing = 2f;
        CriarUI.Esticar(texto.rectTransform);
        texto.rectTransform.anchoredPosition = new Vector2(0f, 1f);

        Button botao = raiz.gameObject.AddComponent<Button>();
        botao.targetGraphic = face;
        ColorBlock cores = botao.colors;
        cores.highlightedColor = new Color(1.06f, 1.06f, 1.06f);
        cores.pressedColor = new Color(0.92f, 0.92f, 0.92f);
        botao.colors = cores;
        return botao;
    }

    // Prende o objeto no meio do pai, numa posição e tamanho
    public static void Pos(RectTransform rt, Vector2 posicao, Vector2 tamanho)
    {
        CriarUI.Ancorar(rt, new Vector2(0.5f, 0.5f), posicao, tamanho);
    }
}
