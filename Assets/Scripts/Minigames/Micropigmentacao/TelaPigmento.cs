using UnityEngine;
using UnityEngine.UI;

// A pele onde o jogador desenha os fios da sobrancelha com a agulha (o mouse).
// Fica numa RawImage por cima do desenho do rosto. Guarda, para cada pixel,
// qual pigmento foi usado (-1 = nada), para o minigame conferir a cor depois.
// (O mouse e o arrasto ficam na TelaDePintura, que esta tela herda.)
public class TelaPigmento : TelaDePintura
{
    public int largura = 512, altura = 256;
    public float raioAgulha = 2.2f;
    public Color corAgulha = Color.black;
    public int tintaAtual;               // número do pigmento na agulha
    public bool podePintar = true;
    public float xMinimo, xMaximo = 512; // só dá para desenhar nesta faixa (a sobrancelha da vez)

    public sbyte[,] tinta;               // pigmento de cada pixel (-1 = pele sem nada)
    public System.Action<Vector2> aoPintar;

    Color32[] pixels;

    // Cria a textura da pintura e o mapa de pigmentos, e começa com tudo limpo
    protected override void Awake()
    {
        base.Awake();
        pintura = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
        pintura.wrapMode = TextureWrapMode.Clamp;
        pixels = new Color32[largura * altura];
        tinta = new sbyte[largura, altura];
        GetComponent<RawImage>().texture = pintura;
        Limpar(0, largura);
    }

    // Apaga o que foi desenhado entre x0 e x1
    public void Limpar(float x0, float x1)
    {
        for (int x = Mathf.Max(0, (int)x0); x < Mathf.Min(largura, (int)x1); x++)
            for (int y = 0; y < altura; y++)
            {
                tinta[x, y] = -1;
                pixels[y * largura + x] = new Color32(0, 0, 0, 0);
            }
        AtualizarTextura();
    }

    // Para de deixar pintar quando o minigame acaba
    protected override bool PodePintar() { return podePintar; }

    // Manda os pixels pintados para a textura (aparece na tela)
    protected override void AtualizarTextura()
    {
        pintura.SetPixels32(pixels);
        pintura.Apply();
    }

    // Um furinho da agulha: uma bolinha bem pequena de pigmento
    protected override void Pintar(Vector2 centro)
    {
        if (centro.x < xMinimo || centro.x >= xMaximo || centro.y < 0 || centro.y >= altura)
            return;
        aoPintar?.Invoke(centro);

        int r = Mathf.CeilToInt(raioAgulha + 1f);
        for (int x = (int)centro.x - r; x <= (int)centro.x + r; x++)
        {
            for (int y = (int)centro.y - r; y <= (int)centro.y + r; y++)
            {
                if (x < 0 || y < 0 || x >= largura || y >= altura) continue;
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), centro);
                float a = Mathf.Clamp01(raioAgulha + 0.5f - d);
                if (a <= 0f) continue;

                int i = y * largura + x;
                Color nova = corAgulha;
                nova.a = Mathf.Max(((Color)pixels[i]).a, a * 0.9f);
                pixels[i] = nova;
                if (a > 0.5f) tinta[x, y] = (sbyte)tintaAtual;
            }
        }
    }
}
