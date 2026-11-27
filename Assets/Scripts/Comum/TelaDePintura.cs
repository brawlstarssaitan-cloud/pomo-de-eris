using UnityEngine;
using UnityEngine.EventSystems;

// Base das "telas" onde o jogador desenha com o mouse numa RawImage
// (a unha da manicure e a pele da micropigmentação).
// Cuida do que é igual nas duas: converter o mouse para o pixel da textura e ligar os
// pontos do arrasto, para a linha não ficar falhada. Quem herda diz o que fazer em cada ponto.
public abstract class TelaDePintura : MonoBehaviour, IPointerDownHandler, IDragHandler
{
    public Texture2D pintura;   // o desenho do jogador

    protected RectTransform area;
    Vector2 pontoAnterior;

    // Guarda a área (RectTransform) da imagem, usada para converter o mouse em pixel
    protected virtual void Awake()
    {
        area = (RectTransform)transform;
    }

    protected abstract void Pintar(Vector2 ponto);      // pinta um ponto (em pixels da textura)
    // Quem herda pode trocar: quando deixa pintar e como manda a pintura para a tela
    protected virtual bool PodePintar() { return true; }
    protected virtual void AtualizarTextura() { pintura.Apply(); }

    // O Unity chama quando o jogador aperta o mouse em cima da tela
    public virtual void OnPointerDown(PointerEventData eventData)
    {
        if (!PodePintar()) return;
        pontoAnterior = PontoDoMouse(eventData);
        Pintar(pontoAnterior);
        AtualizarTextura();
    }

    // O Unity chama enquanto o jogador arrasta o mouse
    public void OnDrag(PointerEventData eventData)
    {
        if (!PodePintar()) return;
        Vector2 ponto = PontoDoMouse(eventData);

        // Pinta vários pontos entre o anterior e o novo (um por pixel de distância)
        int passos = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(pontoAnterior, ponto)));
        for (int i = 1; i <= passos; i++)
            Pintar(Vector2.Lerp(pontoAnterior, ponto, i / (float)passos));

        pontoAnterior = ponto;
        AtualizarTextura();
    }

    // Converte a posição do mouse na tela para o pixel da pintura
    protected Vector2 PontoDoMouse(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position, null, out Vector2 local);
        return new Vector2((local.x / area.rect.width + 0.5f) * pintura.width,
                           (local.y / area.rect.height + 0.5f) * pintura.height);
    }

    // Contorno tracejado (para mostrar ao jogador onde desenhar).
    // "naBorda" diz se o pixel (x, y) faz parte da linha.
    public static Texture2D ContornoTracejado(int largura, int altura, System.Func<int, int, bool> naBorda, Color32 cor)
    {
        Texture2D c = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
        Color32[] px = new Color32[largura * altura];
        for (int x = 0; x < largura; x++)
            for (int y = 0; y < altura; y++)
                if (((x + y) / 4) % 2 == 0 && naBorda(x, y))
                    px[y * largura + x] = cor;
        c.SetPixels32(px);
        c.Apply();
        return c;
    }
}
