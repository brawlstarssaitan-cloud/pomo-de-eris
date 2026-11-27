using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Minigame de bronzeamento, parecido com a manicure (pintar com o mouse):
//  - as costas da cliente são uma imagem (textura) em cima da maca;
//  - segurando o mouse, o pincel quadrado vai bronzeando devagar o que está embaixo dele:
//    cada ponto vai do tom de pele normal até o tom que a cliente pediu;
//  - é preciso passar devagar, porque cada ponto leva um tempinho para ficar pronto;
//  - bronzeou as costas a tempo: ganhou. Demorou demais e o tempo acabou: perdeu.
public class BronzeamentoMinigame : MinigameBase
{
    public float tempoTotal = 40f;
    [Range(50, 100)] public int notaParaGanhar = 90;   // % das costas que precisa estar pronta

    [Header("Costas")]
    public Camera camMinigame;
    public Transform costas;                            // o centro das costas
    public Vector2 tamanhoCostas = new Vector2(2.2f, 3f);
    public int pixelsPorUnidade = 50;                   // resolução da pintura

    [Header("Pincel")]
    public int tamanhoPincel = 10;                      // metade do lado do quadrado, em pixels
    public float velocidadePintura = 1.2f;              // 1 = cada ponto fica pronto em 1 segundo

    [Header("Interface")]
    public TMP_Text textoTempo;
    public TMP_Text textoPedido;
    public Image amostraPedido;
    public TMP_Text textoProgresso;
    public TMP_Text textoResultado;
    public GameObject painelFinal;

    static readonly Color PeleNormal = new Color(0.98f, 0.83f, 0.72f);
    static readonly Color CorDaMaca = new Color(0.92f, 0.94f, 1f);
    static readonly Color[] Tons = { new Color(0.85f, 0.6f, 0.4f), new Color(0.7f, 0.45f, 0.28f), new Color(0.5f, 0.3f, 0.18f) };
    static readonly string[] NomesTons = { "Dourado", "Moreno", "Chocolate" };

    Texture2D pintura;
    float[,] bronze;           // quanto cada pixel já bronzeou: 0 = nada, 1 = pronto
    bool[,] ehCostas;          // o pixel faz parte das costas? (fora delas é a maca)
    int totalCostas;
    Color tomPedido;
    GameObject pincel;
    Renderer[] bordasPincel;
    float tempoRestante;
    bool entregou;

    // Sorteia o tom pedido e cria as costas e o pincel
    void Start()
    {
        MostrarMouse();
        tempoRestante = tempoTotal;
        painelFinal.SetActive(false);

        int tom = Random.Range(0, Tons.Length);
        tomPedido = Tons[tom];
        textoPedido.text = NomesTons[tom];
        amostraPedido.color = tomPedido;

        CriarCostas();
        CriarPincel();
    }

    // Uma placa deitada em cima da maca, com a textura onde o jogador pinta
    void CriarCostas()
    {
        int largura = Mathf.RoundToInt(tamanhoCostas.x * pixelsPorUnidade);
        int altura = Mathf.RoundToInt(tamanhoCostas.y * pixelsPorUnidade);
        pintura = new Texture2D(largura, altura);
        pintura.wrapMode = TextureWrapMode.Clamp; // a borda não "vaza" para o outro lado
        bronze = new float[largura, altura];
        ehCostas = new bool[largura, altura];

        for (int x = 0; x < largura; x++)
        {
            for (int y = 0; y < altura; y++)
            {
                // u e v vão de -1 a 1 (v = 1 é o ombro)
                float u = (x + 0.5f) / largura * 2f - 1f;
                float v = (y + 0.5f) / altura * 2f - 1f;
                ehCostas[x, y] = DentroDasCostas(u, v);
                if (ehCostas[x, y])
                    totalCostas++;
                pintura.SetPixel(x, y, ehCostas[x, y] ? PeleNormal : CorDaMaca);
            }
        }
        pintura.Apply();

        // O Quad do Unity fica "em pé"; girando 90 graus ele deita, virado para a câmera
        Material material = Formas3D.MaterialDaCor(Color.white);
        material.mainTexture = pintura;
        GameObject placa = Formas3D.CriarObj(PrimitiveType.Quad, costas, material);
        placa.transform.position = costas.position + Vector3.up * 0.01f;
        placa.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
        placa.transform.localScale = new Vector3(tamanhoCostas.x, tamanhoCostas.y, 1f);
    }

    // Formato das costas: larga nos ombros, mais fina na cintura, ombros arredondados
    bool DentroDasCostas(float u, float v)
    {
        float largura = 0.8f + 0.2f * v;
        if (Mathf.Abs(u) > largura)
            return false;
        if (v <= 0.6f)
            return true;
        float ombro = (v - 0.6f) / 0.4f;
        return (u * u) / (largura * largura) + ombro * ombro < 1f;
    }

    // O pincel: a borda de um quadrado (4 barrinhas), do tamanho da área que ele pinta
    void CriarPincel()
    {
        pincel = new GameObject("Pincel");
        float lado = tamanhoPincel * 2f / pixelsPorUnidade;
        float grossura = 0.03f;
        Vector3[] posicoes = { new Vector3(0f, 0f, lado / 2f), new Vector3(0f, 0f, -lado / 2f), new Vector3(lado / 2f, 0f, 0f), new Vector3(-lado / 2f, 0f, 0f) };
        Vector3[] tamanhos = { new Vector3(lado, grossura, grossura), new Vector3(lado, grossura, grossura), new Vector3(grossura, grossura, lado), new Vector3(grossura, grossura, lado) };

        bordasPincel = new Renderer[4];
        for (int i = 0; i < 4; i++)
        {
            GameObject barra = Formas3D.CriarObjCor(PrimitiveType.Cube, pincel.transform, Color.red);
            barra.transform.localPosition = posicoes[i];
            barra.transform.localScale = tamanhos[i];
            bordasPincel[i] = barra.GetComponent<Renderer>();
        }
    }

    // Conta o tempo, move o pincel com o mouse, bronzeia segurando o clique e mostra o progresso
    void Update()
    {
        if (entregou)
            return;

        tempoRestante -= Time.deltaTime;
        textoTempo.text = TextoTempo(tempoRestante);
        if (tempoRestante <= 0f)
        {
            Entregar(); // demorou demais
            return;
        }

        bool temPonto = Formas3D.MouseNoPlano(camMinigame, Vector3.up, costas.position, out Vector3 ponto);
        pincel.SetActive(temPonto);
        if (!temPonto)
            return;

        pincel.transform.position = ponto + Vector3.up * 0.05f;
        bool pintando = Input.GetMouseButton(0);
        foreach (Renderer borda in bordasPincel)
            borda.material.color = pintando ? Color.red : new Color(0.6f, 0.3f, 0.3f);

        if (pintando)
            Pintar(ponto);

        int pronto = Porcentagem();
        textoProgresso.text = "Costas prontas:\n" + pronto + "%";
        if (pronto >= 100)
            Entregar(); // terminou tudo antes do tempo
    }

    // Bronzeia um pouquinho cada pixel das costas dentro do quadrado do pincel
    void Pintar(Vector3 ponto)
    {
        // Posição do mouse em pixels da textura
        int centroX = Mathf.RoundToInt(((ponto.x - costas.position.x) / tamanhoCostas.x + 0.5f) * pintura.width);
        int centroY = Mathf.RoundToInt(((ponto.z - costas.position.z) / tamanhoCostas.y + 0.5f) * pintura.height);

        for (int x = centroX - tamanhoPincel; x <= centroX + tamanhoPincel; x++)
        {
            for (int y = centroY - tamanhoPincel; y <= centroY + tamanhoPincel; y++)
            {
                if (x < 0 || y < 0 || x >= pintura.width || y >= pintura.height || !ehCostas[x, y])
                    continue;
                bronze[x, y] = Mathf.Min(1f, bronze[x, y] + velocidadePintura * Time.deltaTime);
                pintura.SetPixel(x, y, Color.Lerp(PeleNormal, tomPedido, bronze[x, y]));
            }
        }
        pintura.Apply();
    }

    // Quanto das costas (de 0 a 100) já está no tom pedido
    int Porcentagem()
    {
        int prontos = 0;
        for (int x = 0; x < pintura.width; x++)
            for (int y = 0; y < pintura.height; y++)
                if (ehCostas[x, y] && bronze[x, y] >= 0.95f)
                    prontos++;
        return prontos * 100 / totalCostas;
    }

    // Chamado pelo botão ENTREGAR, quando as costas ficam prontas ou quando o tempo acaba
    public void Entregar()
    {
        if (entregou)
            return;
        entregou = true;
        pincel.SetActive(false);
        painelFinal.SetActive(true);

        int nota = Porcentagem();
        bool venceu = nota >= notaParaGanhar;
        Terminar(4, venceu);

        string titulo = venceu ? "Bronze perfeito!" : (tempoRestante <= 0f ? "Demorou demais!" : "Ficou faltando!");
        textoResultado.text = titulo + "\n" + nota + "%";
    }
}
