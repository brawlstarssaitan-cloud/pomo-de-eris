using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

// Uma bolinha do minigame da massagem.
// Aparece com um "pop" e fica na tela por alguns segundos; o anel em volta vai esvaziando.
//  - Bolinha boa (branca): clicar = ganha pontos. Deixar sumir = perde pontos.
//  - Bolinha ruim (vermelha, com X): clicar = perde pontos. Deixar sumir = nada acontece.
// Quem soma e tira os pontos é o GerenciadorBolinhas; a bolinha só avisa o que aconteceu.
public class Bolinha : MonoBehaviour, IPointerClickHandler
{
    [Header("Partes da bolinha (filhos do prefab)")]
    public Image brilho;          // a imagem da própria bolinha: brilho em volta e área de clique
    public Image anel;            // anel que esvazia com o tempo
    public Image corpo;
    public CanvasGroup grupo;
    public GameObject marcaRuim;  // o "X" que só aparece nas bolinhas ruins

    MassagemMinigame gerenciador;
    RectTransform rt;
    Vector2 posicao;
    float tempoDeVida;
    float tempo;
    bool ruim;
    bool viva; // a bolinha modelo da cena nunca fica "viva"

    // Chamado pelo GerenciadorBolinhas logo depois de criar a bolinha
    public void Iniciar(MassagemMinigame dono, float segundos, bool ehRuim)
    {
        gerenciador = dono;
        tempoDeVida = segundos;
        ruim = ehRuim;
        rt = (RectTransform)transform;
        posicao = rt.anchoredPosition;
        transform.localScale = Vector3.zero;
        viva = true;

        // A bolinha ruim é vermelha e tem um X
        marcaRuim.SetActive(ruim);
        if (ruim)
            corpo.color = EstiloJogo.CorErro;
    }

    // Anima a bolinha (cresce, respira, pisca no fim) e avisa quando o tempo dela acaba
    void Update()
    {
        if (!viva)
            return;

        tempo += Time.deltaTime;
        float restante = 1f - tempo / tempoDeVida; // 1 = acabou de nascer, 0 = acabou o tempo

        // Cresce com "pop" ao nascer e "respira" devagar
        float escala = EstiloJogo.Pop(tempo / 0.3f) * (1f + Mathf.Sin(tempo * 6f) * 0.04f);

        // Bolinha boa no último terço do tempo: pisca e treme para avisar
        if (!ruim && restante < 0.33f)
        {
            escala *= 1f + Mathf.Sin(tempo * 30f) * 0.06f;
            rt.anchoredPosition = posicao + Random.insideUnitCircle * 2.5f;
        }
        transform.localScale = Vector3.one * escala;

        // Anel esvaziando. Na boa ele muda de cor (verde -> amarelo -> vermelho); na ruim é sempre vermelho
        Color cor = ruim ? EstiloJogo.CorErro : EstiloJogo.CorDoTempo(restante);
        anel.fillAmount = restante;
        anel.color = cor;
        brilho.color = new Color(cor.r, cor.g, cor.b, 0.55f);

        if (restante <= 0f)
            TempoAcabou();
    }

    // Clique na bolinha: a boa dá pontos e estoura; a ruim tira pontos e some girando
    public void OnPointerClick(PointerEventData eventData)
    {
        if (!viva)
            return;

        if (ruim)
        {
            StartCoroutine(Sair(0.3f, 0f, 120f)); // encolhe girando
            gerenciador.Explodir(transform.position, EstiloJogo.CorErro, 8);
            gerenciador.ClicouBolinhaRuim();
        }
        else
        {
            StartCoroutine(Sair(0.18f, 1.6f, 0f)); // cresce e some
            gerenciador.Explodir(transform.position, anel.color, 14);
            gerenciador.AcertouBolinha();
        }
    }

    // A bolinha sumiu sozinha: a boa fica vermelha (perde pontos), a ruim só some
    void TempoAcabou()
    {
        if (ruim)
        {
            StartCoroutine(Sair(0.25f, 0f, 0f)); // a ruim some quietinha
        }
        else
        {
            corpo.color = EstiloJogo.CorErro;     // a boa fica vermelha e encolhe girando
            StartCoroutine(Sair(0.3f, 0f, 120f));
            gerenciador.Explodir(transform.position, EstiloJogo.CorErro, 6);
        }
        gerenciador.BolinhaSumiu(ruim);
    }

    // Usado quando o jogo acaba com a bolinha ainda na tela
    public void Sumir()
    {
        if (viva)
            StartCoroutine(Sair(0.25f, 0f, 0f));
    }

    // Animação de saída: muda de tamanho, gira, fica transparente e se destrói
    IEnumerator Sair(float duracao, float escalaFinal, float giro)
    {
        viva = false;
        grupo.blocksRaycasts = false; // não dá mais para clicar
        rt.anchoredPosition = posicao;
        float escalaInicial = transform.localScale.x;

        for (float t = 0f; t < duracao; t += Time.deltaTime)
        {
            float p = t / duracao;
            transform.localScale = Vector3.one * Mathf.Lerp(escalaInicial, escalaFinal, p * p);
            transform.localRotation = Quaternion.Euler(0f, 0f, giro * p);
            grupo.alpha = 1f - p;
            yield return null;
        }

        Destroy(gameObject);
    }
}
