using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Um desenho de unha: os fáceis o jogador desenha à mão; os difíceis viram adesivo
[System.Serializable]
public class DesenhoUnha
{
    public string nome;
    public Sprite imagem;      // desenho branco no tamanho da unha
    public bool aMao;          // true = desenhar à mão, false = adesivo
}

// Minigame da manicure:
//  - são 5 dedos, um de cada vez (do polegar ao mindinho);
//  - para cada dedo a cliente pede uma cor de fundo e um desenho;
//  - o jogador acha esse desenho na lista e escolhe ele;
//  - os desenhos fáceis ele desenha com o mouse, seguindo o contorno que aparece na unha;
//  - os difíceis são adesivos: é só pintar o fundo e clicar na unha para colar;
//  - ENTREGAR dá a nota daquele dedo (0 a 100) e passa para o próximo;
//  - se o tempo do dedo acabar, entrega sozinho;
//  - no fim, a nota é a média dos 5 dedos.
// Os botões chamam as funções públicas abaixo pelo OnClick no Inspector.
public class ManicureMinigame : MinigameBase
{
    public float tempoPorDedo = 30f;
    public int notaParaGanhar = 70;

    [Header("Unhas")]
    public TelaUnha tela;            // a unha onde o jogador pinta
    public Image unhaPedido;
    public Image desenhoPedido;

    [Header("Desenhos")]
    public DesenhoUnha[] desenhos;
    public Image[] botoesDesenho;    // um botão para cada desenho (mesma ordem)
    public RawImage guia;            // contorno do desenho em cima da unha do jogador
    public TMP_Text textoDesenho;    // nome do desenho que a cliente pediu
    public TMP_Text textoModo;       // explica se é à mão ou adesivo
    public Color corBotao = new Color(0.86f, 0.8f, 0.9f);
    public Color corBotaoEscolhido = new Color(0.42f, 0.62f, 0.84f);

    [Header("Interface")]
    public Image corAtual;           // mostra a cor do pincel
    public TMP_Text textoTempo;
    public TMP_Text textoDedo;       // "DEDO 1 DE 5: POLEGAR"
    public TMP_Text textoResultado;
    public GameObject painelFinal;   // caixa do resultado com o botão SAIR

    static readonly Color[] Cores =
    {
        new Color(0.9f, 0.2f, 0.25f),   // vermelho
        new Color(1f, 0.5f, 0.75f),     // rosa
        new Color(0.6f, 0.3f, 0.9f),    // roxo
        new Color(0.25f, 0.5f, 0.95f),  // azul
        new Color(0.25f, 0.8f, 0.45f),  // verde
        new Color(0.95f, 0.8f, 0.25f),  // amarelo
        Color.white
    };
    const int Branco = 6;

    static readonly string[] Dedos = { "polegar", "indicador", "médio", "anelar", "mindinho" };

    Color fundoPedido;
    Texture2D imagemDesenho;
    Texture2D[] contornos;
    float tempoRestante;
    bool entregou;
    int dedo;            // o dedo que está sendo pintado agora (0 = polegar ... 4 = mindinho)
    int somaDasNotas;    // soma das notas dos dedos já entregues

    // Prepara os contornos, esconde os botões de desenhos sem imagem e começa o primeiro dedo
    void Start()
    {
        MostrarMouse();
        painelFinal.SetActive(false);
        contornos = new Texture2D[desenhos.Length];

        // Desenho sem imagem (arquivo faltando no projeto): esconde o botão dele
        for (int i = 0; i < botoesDesenho.Length && i < desenhos.Length; i++)
            if (desenhos[i].imagem == null)
                botoesDesenho[i].gameObject.SetActive(false);

        NovoDedo();
    }

    // Começa o próximo dedo: unha limpa, tempo cheio e um pedido novo
    void NovoDedo()
    {
        tempoRestante = tempoPorDedo;
        tela.Limpar();
        textoDedo.text = "Dedo " + (dedo + 1) + " de " + Dedos.Length + ": " + Dedos[dedo];

        // A cliente pede a cor e o desenho (o fundo não pode ser amarelo nem branco, senão o desenho branco some)
        fundoPedido = Cores[Random.Range(0, 5)];
        unhaPedido.color = fundoPedido;
        DesenhoUnha pedido;
        do
            pedido = desenhos[Random.Range(0, desenhos.Length)];
        while (pedido.imagem == null);   // pula os desenhos cuja imagem está faltando
        imagemDesenho = pedido.imagem.texture;
        desenhoPedido.sprite = pedido.imagem;
        if (textoDesenho != null) textoDesenho.text = pedido.nome;

        EscolherDesenho(-1); // o jogador ainda precisa achar o desenho na lista
        EscolherCor(Branco);
    }

    // Conta o tempo do dedo; quando acaba, entrega sozinho
    void Update()
    {
        if (entregou)
            return;

        tempoRestante -= Time.deltaTime;
        textoTempo.text = TextoTempo(tempoRestante);
        if (tempoRestante <= 0f)
            Entregar();
    }

    // Botões de cor (o número da cor fica no OnClick de cada botão)
    public void EscolherCor(int numero)
    {
        tela.corPincel = Cores[numero];
        corAtual.color = Cores[numero];
    }

    // Botões de desenho (o número do desenho fica no OnClick de cada botão).
    // Escolher o desenho mostra o contorno dele na unha (ou prepara o adesivo); -1 = nenhum.
    public void EscolherDesenho(int numero)
    {
        for (int i = 0; i < botoesDesenho.Length; i++)
        {
            botoesDesenho[i].color = i == numero ? corBotaoEscolhido : corBotao;
            botoesDesenho[i].transform.localScale = Vector3.one * (i == numero ? 1.12f : 1f);
        }

        if (numero < 0)
        {
            guia.enabled = false;
            tela.adesivo = null;
            if (textoModo != null) textoModo.text = "Escolha na lista o desenho que a cliente pediu";
            return;
        }

        DesenhoUnha d = desenhos[numero];
        guia.enabled = true;
        guia.texture = Contorno(numero);
        tela.adesivo = d.aMao ? null : d.imagem.texture;
        if (textoModo != null)
            textoModo.text = d.aMao
                ? "À mão: pinte o fundo e desenhe em branco seguindo o contorno"
                : "Adesivo: pinte o fundo e clique na unha para colar no contorno";
    }

    // Botão FUNDO: pinta a unha inteira com a cor do pincel
    public void PintarFundo()
    {
        tela.PintarTudo(tela.corPincel);
    }

    // Botão LIMPAR
    public void LimparUnha()
    {
        tela.Limpar();
    }

    // Botão ENTREGAR (ou quando o tempo do dedo acaba)
    public void Entregar()
    {
        if (entregou)
            return;

        // Guarda a nota deste dedo e passa para o próximo
        int notaDoDedo = CalcularNota();
        somaDasNotas += notaDoDedo;
        dedo++;
        if (dedo < Dedos.Length)
        {
            Sons.Tocar(notaDoDedo >= notaParaGanhar ? "Acerto" : "Erro");
            NovoDedo();
            return;
        }

        // Acabaram os 5 dedos: a nota final é a média
        entregou = true;
        tela.GetComponent<RawImage>().raycastTarget = false; // não dá mais para pintar
        tela.adesivo = null;
        painelFinal.SetActive(true);

        int nota = somaDasNotas / Dedos.Length;
        bool venceu = nota >= notaParaGanhar;
        Terminar(1, venceu);

        string titulo = venceu ? "Ficou parecido!" : "Não ficou parecido!";
        textoResultado.text = titulo + "\nNota média: " + nota;
    }

    // Olha cada pixel da unha e conta os acertos no fundo e no desenho.
    // A nota é a média dos dois, assim só pintar o fundo não basta para ganhar.
    int CalcularNota()
    {
        Texture2D forma = tela.formaUnha;
        int totalFundo = 0, certosFundo = 0, totalDesenho = 0, certosDesenho = 0;

        for (int x = 0; x < forma.width; x++)
        {
            for (int y = 0; y < forma.height; y++)
            {
                if (forma.GetPixel(x, y).a < 0.5f)
                    continue; // fora da unha
                if (PertoDaBorda(imagemDesenho, x, y))
                    continue; // na beiradinha do desenho a mão não precisa ser perfeita

                Color pintada = tela.pintura.GetPixel(x, y);
                if (imagemDesenho.GetPixel(x, y).a > 0.5f)
                {
                    totalDesenho++;
                    if (CorIgual(pintada, Color.white)) certosDesenho++;
                }
                else
                {
                    totalFundo++;
                    if (CorIgual(pintada, fundoPedido)) certosFundo++;
                }
            }
        }

        float media = ((float)certosFundo / Mathf.Max(1, totalFundo) + (float)certosDesenho / Mathf.Max(1, totalDesenho)) / 2f;
        return Mathf.RoundToInt(media * 100f);
    }

    // Duas cores são "iguais" se o pixel estiver pintado e as cores forem bem parecidas
    bool CorIgual(Color pintada, Color certa)
    {
        return pintada.a > 0.5f
            && Mathf.Abs(pintada.r - certa.r) < 0.1f
            && Mathf.Abs(pintada.g - certa.g) < 0.1f
            && Mathf.Abs(pintada.b - certa.b) < 0.1f;
    }

    // Contorno tracejado do desenho, para o jogador saber onde desenhar ou colar
    Texture2D Contorno(int numero)
    {
        if (contornos[numero] == null)
        {
            Texture2D d = desenhos[numero].imagem.texture;
            contornos[numero] = TelaDePintura.ContornoTracejado(d.width, d.height, (x, y) => NaBorda(d, x, y),
                                                                new Color32(64, 64, 90, 190));
        }
        return contornos[numero];
    }

    // O pixel está a até 2 pixels da borda do desenho (de um lado ou do outro)
    static bool PertoDaBorda(Texture2D d, int x, int y)
    {
        bool dentro = d.GetPixel(x, y).a > 0.5f;
        for (int i = -2; i <= 2; i++)
            for (int j = -2; j <= 2; j++)
                if ((d.GetPixel(Mathf.Clamp(x + i, 0, d.width - 1), Mathf.Clamp(y + j, 0, d.height - 1)).a > 0.5f) != dentro)
                    return true;
        return false;
    }

    // O pixel é do desenho e tem algum vizinho (até 2 pixels) fora dele
    static bool NaBorda(Texture2D d, int x, int y)
    {
        if (d.GetPixel(x, y).a <= 0.5f)
            return false;
        for (int i = -2; i <= 2; i++)
            for (int j = -2; j <= 2; j++)
                if (d.GetPixel(Mathf.Clamp(x + i, 0, d.width - 1), Mathf.Clamp(y + j, 0, d.height - 1)).a <= 0.5f)
                    return true;
        return false;
    }
}
