using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Minigame de micropigmentação de sobrancelha:
//  - a cliente pede um formato de sobrancelha e uma cor de pigmento;
//  - o jogador escolhe o pigmento e desenha fios curtos com a agulha (o mouse)
//    dentro do contorno tracejado: primeiro a sobrancelha da esquerda, depois a da direita;
//  - ENTREGAR (ou o tempo acabar) passa para a outra sobrancelha;
//  - a nota de cada lado olha: quanto do contorno foi preenchido, se a cor é a pedida
//    e quanto saiu para fora. No fim, a nota é a média dos dois lados.
// Os botões chamam as funções públicas abaixo pelo OnClick no Inspector.
public class MicropigmentacaoMinigame : MinigameBase
{
    public float tempoPorSobrancelha = 25f;
    public int notaParaGanhar = 60;

    [Header("Rosto")]
    public TelaPigmento tela;         // onde o jogador desenha
    public RawImage guia;             // contorno tracejado da sobrancelha da vez

    [Header("Pedido")]
    public RawImage previaPedido;     // a sobrancelha pedida, já pintada
    public TMP_Text textoPedido;

    [Header("Pigmentos")]
    public Image[] potes;             // um botão para cada pigmento (mesma ordem de Pigmentos)
    public Image agulhaAtual;         // mostra a cor que está na agulha

    [Header("Interface")]
    public TMP_Text textoTempo;
    public TMP_Text textoEtapa;       // "LADO 1 DE 2"
    public TMP_Text textoModo;        // dica e avisos embaixo
    public TMP_Text textoResultado;
    public GameObject painelFinal;

    public static readonly Color[] Pigmentos =
    {
        new Color(0.70f, 0.52f, 0.32f),  // mel
        new Color(0.50f, 0.34f, 0.22f),  // castanho
        new Color(0.30f, 0.20f, 0.14f),  // café
        new Color(0.12f, 0.10f, 0.10f),  // preto
    };
    public static readonly string[] NomesPigmentos = { "mel", "castanho", "café", "preto" };
    static readonly string[] Lados = { "esquerda", "direita" };

    int estilo, corPedida, lado, somaNotas, somaCor;
    float tempoRestante, avisoAte;
    bool acabou;

    // Sorteia o pedido (formato e pigmento), mostra a prévia e começa pela sobrancelha da esquerda
    void Start()
    {
        MostrarMouse();
        painelFinal.SetActive(false);

        estilo = Random.Range(0, FormatoSobrancelha.Nomes.Length);
        corPedida = Random.Range(0, Pigmentos.Length);
        textoPedido.text = "Sobrancelha " + FormatoSobrancelha.Nomes[estilo] + "\nPigmento " + NomesPigmentos[corPedida];
        previaPedido.texture = Previa();

        tela.aoPintar = AoPintar;
        EscolherPigmento(0);
        NovoLado();
    }

    // Começa uma sobrancelha: tempo cheio, só deixa desenhar do lado dela e mostra o contorno
    void NovoLado()
    {
        tempoRestante = tempoPorSobrancelha;
        textoEtapa.text = "Lado " + (lado + 1) + " de 2";
        tela.xMinimo = lado == 0 ? 0 : tela.largura / 2;
        tela.xMaximo = lado == 0 ? tela.largura / 2 : tela.largura;
        guia.texture = Contorno();
        textoModo.text = Dica();
    }

    // Conta o tempo (acabou, entrega) e tira o aviso "fora do contorno" depois de um tempinho
    void Update()
    {
        if (acabou)
            return;

        tempoRestante -= Time.deltaTime;
        textoTempo.text = TextoTempo(tempoRestante);
        if (tempoRestante <= 0f)
            Entregar();

        if (avisoAte > 0f && Time.time > avisoAte)
        {
            avisoAte = 0f;
            textoModo.text = Dica();
        }
    }

    // Texto de ajuda embaixo da tela, dizendo qual sobrancelha é a da vez
    string Dica() => "Sobrancelha da " + Lados[lado] + ": desenhe fios curtos dentro do contorno";

    // Toda vez que a agulha fura a pele: avisa se saiu do contorno
    void AoPintar(Vector2 ponto)
    {
        if (FormatoSobrancelha.Distancia(estilo, lado, ponto.x, ponto.y) > 3f)
        {
            textoModo.text = "<color=#E0607A>Fora do contorno!</color>";
            avisoAte = Time.time + 0.8f;
        }
    }

    // Botões dos potes de pigmento
    public void EscolherPigmento(int numero)
    {
        tela.tintaAtual = numero;
        tela.corAgulha = Pigmentos[numero];
        agulhaAtual.color = Pigmentos[numero];
        for (int i = 0; i < potes.Length; i++)
            potes[i].transform.localScale = Vector3.one * (i == numero ? 1.15f : 1f);
    }

    // Botão LIMPAR: apaga a sobrancelha da vez
    public void Limpar()
    {
        tela.Limpar(tela.xMinimo, tela.xMaximo);
    }

    // Botão ENTREGAR (ou quando o tempo acaba)
    public void Entregar()
    {
        if (acabou)
            return;

        int notaDoLado = CalcularNota(out int cor);
        somaNotas += notaDoLado;
        somaCor += cor;
        lado++;
        if (lado < 2)
        {
            Sons.Tocar(notaDoLado >= notaParaGanhar ? "Acerto" : "Erro");
            NovoLado();
            return;
        }

        acabou = true;
        tela.podePintar = false;
        guia.texture = null;
        guia.enabled = false;
        painelFinal.SetActive(true);

        int nota = somaNotas / 2;
        bool venceu = nota >= notaParaGanhar;
        Terminar(6, venceu);

        string titulo;
        if (venceu) titulo = nota >= 85 ? "Sobrancelhas perfeitas!" : "Ficou bonito!";
        else titulo = somaCor / 2 < 50 ? "Cor errada!" : "Ficou falhada!";
        textoResultado.text = titulo + "\nNota: " + nota;
    }

    // Nota de 0 a 100 da sobrancelha da vez:
    // preenchimento (em quadradinhos de 6 pixels) x cor certa, menos o que saiu do contorno
    int CalcularNota(out int corCerta)
    {
        const int celula = 6;
        int x0 = (int)tela.xMinimo, x1 = (int)tela.xMaximo;
        int celulasContorno = 0, celulasCheias = 0;
        int pintados = 0, fora = 0, dentro = 0, dentroCorCerta = 0;

        for (int cx = x0; cx < x1; cx += celula)
        {
            for (int cy = 0; cy < tela.altura; cy += celula)
            {
                bool ehContorno = FormatoSobrancelha.Distancia(estilo, lado, cx + celula / 2f, cy + celula / 2f) < 0f;
                bool temTinta = false;
                for (int x = cx; x < Mathf.Min(cx + celula, x1); x++)
                {
                    for (int y = cy; y < Mathf.Min(cy + celula, tela.altura); y++)
                    {
                        int t = tela.tinta[x, y];
                        if (t < 0) continue;
                        temTinta = true;
                        pintados++;
                        if (FormatoSobrancelha.Distancia(estilo, lado, x + 0.5f, y + 0.5f) > 3f) fora++;
                        else
                        {
                            dentro++;
                            if (t == corPedida) dentroCorCerta++;
                        }
                    }
                }
                if (ehContorno)
                {
                    celulasContorno++;
                    if (temTinta) celulasCheias++;
                }
            }
        }

        float preenchido = celulasContorno > 0 ? (float)celulasCheias / celulasContorno : 0f;
        float cor = dentro > 0 ? (float)dentroCorCerta / dentro : 0f;
        float saiu = pintados > 0 ? (float)fora / pintados : 0f;
        corCerta = Mathf.RoundToInt(cor * 100f);
        return Mathf.Clamp(Mathf.RoundToInt(preenchido * cor * 100f - saiu * 100f), 0, 100);
    }

    // Contorno tracejado da sobrancelha da vez
    Texture2D Contorno()
    {
        return TelaDePintura.ContornoTracejado(tela.largura, tela.altura,
            (x, y) => x >= tela.xMinimo && x < tela.xMaximo && Mathf.Abs(FormatoSobrancelha.Distancia(estilo, lado, x + 0.5f, y + 0.5f)) < 1.3f,
            new Color32(60, 50, 70, 220));
    }

    // A sobrancelha pedida, pintada com o pigmento pedido (recorte em volta da sobrancelha esquerda)
    Texture2D Previa()
    {
        const int l = 160, a = 80;
        Texture2D p = new Texture2D(l, a, TextureFormat.RGBA32, false);
        Color32[] px = new Color32[l * a];
        Color cor = Pigmentos[corPedida];
        for (int x = 0; x < l; x++)
            for (int y = 0; y < a; y++)
            {
                float fx = 70f + x * (150f / l), fy = 125f + y * (75f / a);
                float d = FormatoSobrancelha.Distancia(estilo, 0, fx, fy);
                Color c = cor;
                c.a = Mathf.Clamp01(0.5f - d);
                px[y * l + x] = c;
            }
        p.SetPixels32(px);
        p.Apply();
        return p;
    }
}

// O formato das sobrancelhas no desenho do rosto (512 x 256 pixels).
// Distancia() é negativa dentro da sobrancelha e positiva fora (em pixels, aproximado).
public static class FormatoSobrancelha
{
    public static readonly string[] Nomes = { "reta", "arqueada", "fina", "grossa" };
    static readonly float[] Arco = { 5f, 24f, 15f, 10f };
    static readonly float[] GrossuraInicio = { 10f, 9f, 5.5f, 14f };
    static readonly float[] GrossuraFim = { 5f, 4f, 3f, 7f };

    const float Inicio = 205f, Fim = 85f, Base = 150f;   // sobrancelha esquerda: do meio do rosto para fora

    // Distância (em pixels) de um ponto até a borda da sobrancelha: negativa = dentro
    public static float Distancia(int estilo, int lado, float x, float y)
    {
        if (lado == 1) x = 512f - x;   // a direita é o espelho da esquerda

        float t = Mathf.Clamp01((Inicio - x) / (Inicio - Fim));
        float centro = Centro(estilo, t);
        float meia = Mathf.Lerp(GrossuraInicio[estilo], GrossuraFim[estilo], t);

        if (x > Inicio)   // ponta de dentro, arredondada
            return Vector2.Distance(new Vector2(x, y), new Vector2(Inicio, centro)) - meia;
        if (x < Fim)      // ponta de fora, fininha
            return Vector2.Distance(new Vector2(x, y), new Vector2(Fim, centro)) - meia;
        return Mathf.Abs(y - centro) - meia;
    }

    // Altura da linha do meio da sobrancelha em cada ponto (sobe no arco e desce na ponta)
    static float Centro(int estilo, float t)
    {
        float perfil = t < 0.65f ? Mathf.Sin(t / 0.65f * Mathf.PI / 2f) : 1f - (t - 0.65f) / 0.35f * 0.7f;
        return Base + Arco[estilo] * perfil;
    }
}