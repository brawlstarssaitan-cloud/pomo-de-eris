using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// A "tela" de pintura da unha: uma imagem (RawImage) onde o jogador desenha com o mouse.
// A pintura é uma textura: cada ponto da imagem é um pixel que muda de cor.
// A imagem "formaUnha" serve de molde: só dá para pintar dentro do formato da unha.
// Se tiver um "adesivo", o clique cola o adesivo em vez de pintar.
// (O mouse e o arrasto ficam na TelaDePintura, que esta tela herda.)
public class TelaUnha : TelaDePintura, IPointerMoveHandler, IPointerExitHandler
{
    public Texture2D formaUnha;
    public int tamanhoPincel = 7;
    public Color corPincel = Color.white;

    [Header("Adesivo")]
    public Texture2D adesivo;          // vazio = pincel normal
    public RawImage fantasma;          // prévia do adesivo seguindo o mouse
    public float ima = 12f;            // perto do lugar certo (em pixels), o adesivo encaixa sozinho

    // Cria a textura da pintura do tamanho da unha e começa com ela limpa
    protected override void Awake()
    {
        base.Awake();
        pintura = new Texture2D(formaUnha.width, formaUnha.height, TextureFormat.RGBA32, false);
        GetComponent<RawImage>().texture = pintura;
        Limpar();
    }

    // Esconde a prévia do adesivo quando não tem adesivo escolhido
    void Update()
    {
        if (fantasma != null && adesivo == null && fantasma.enabled)
            fantasma.enabled = false;
    }

    // Apaga a unha (deixa transparente)
    public void Limpar()
    {
        PintarTudo(new Color(0f, 0f, 0f, 0f)); // cor transparente
    }

    // Pinta a unha inteira de uma cor (só dentro do formato da unha)
    public void PintarTudo(Color cor)
    {
        Color nada = new Color(0f, 0f, 0f, 0f);
        for (int x = 0; x < pintura.width; x++)
            for (int y = 0; y < pintura.height; y++)
                pintura.SetPixel(x, y, DentroDaUnha(x, y) ? cor : nada);
        pintura.Apply();
    }

    // Com adesivo, o clique cola o adesivo; sem adesivo, pinta normal
    public override void OnPointerDown(PointerEventData eventData)
    {
        if (adesivo == null)
        {
            base.OnPointerDown(eventData);
            return;
        }
        Colar(Deslocamento(PontoDoMouse(eventData)));
        pintura.Apply();
    }

    // Só pinta arrastando quando não tem adesivo escolhido
    protected override bool PodePintar() { return adesivo == null; }

    // Mostra a prévia do adesivo onde ele vai ser colado
    public void OnPointerMove(PointerEventData eventData)
    {
        if (adesivo == null || fantasma == null)
            return;
        fantasma.texture = adesivo;
        fantasma.enabled = true;
        Vector2 d = Deslocamento(PontoDoMouse(eventData));
        fantasma.rectTransform.anchoredPosition = new Vector2(d.x / pintura.width * area.rect.width,
                                                              d.y / pintura.height * area.rect.height);
    }

    // O mouse saiu da unha: esconde a prévia do adesivo
    public void OnPointerExit(PointerEventData eventData)
    {
        if (fantasma != null)
            fantasma.enabled = false;
    }

    // Quanto o adesivo fica fora do lugar certo (o centro da unha). Perto do centro, encaixa.
    Vector2 Deslocamento(Vector2 ponto)
    {
        Vector2 d = ponto - new Vector2(pintura.width / 2f, pintura.height / 2f);
        if (d.magnitude < ima)
            d = Vector2.zero;
        return new Vector2(Mathf.Round(d.x), Mathf.Round(d.y));
    }

    // Cola o adesivo (a parte branca dele) com o deslocamento escolhido
    void Colar(Vector2 d)
    {
        for (int x = 0; x < adesivo.width; x++)
            for (int y = 0; y < adesivo.height; y++)
                if (adesivo.GetPixel(x, y).a > 0.5f && DentroDaUnha(x + (int)d.x, y + (int)d.y))
                    pintura.SetPixel(x + (int)d.x, y + (int)d.y, Color.white);
    }

    // Pinta uma bolinha do tamanho do pincel
    protected override void Pintar(Vector2 centro)
    {
        for (int x = -tamanhoPincel; x <= tamanhoPincel; x++)
        {
            for (int y = -tamanhoPincel; y <= tamanhoPincel; y++)
            {
                if (x * x + y * y > tamanhoPincel * tamanhoPincel)
                    continue; // fora da bolinha

                int px = (int)centro.x + x;
                int py = (int)centro.y + y;
                if (DentroDaUnha(px, py))
                    pintura.SetPixel(px, py, corPincel);
            }
        }
    }

    // Diz se o pixel está dentro da imagem e dentro do formato da unha
    bool DentroDaUnha(int x, int y)
    {
        return x >= 0 && y >= 0 && x < formaUnha.width && y < formaUnha.height && formaUnha.GetPixel(x, y).a > 0.5f;
    }
}
