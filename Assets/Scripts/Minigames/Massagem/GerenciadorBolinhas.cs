using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Minigame da massagem, por tempo e pontuação.
// Bolinhas (os pontos de tensão da cliente) aparecem em lugares aleatórios e somem depois de alguns segundos:
//  - bolinha rosa (boa): clicar dá pontos; deixar sumir tira pontos;
//  - bolinha vermelha com X (ruim): clicar tira pontos; deixar sumir não faz nada;
//  - clicar fora das bolinhas também tira pontos.
// Quando o tempo acaba, ganha quem fez a meta de pontos. Aí muda a aprovação da cliente
// e aparece a tela final com o botão SAIR.
public class MassagemMinigame : MinigameBase
{
    [Header("Referências da cena")]
    public GameObject bolinhaPrefab;      // a bolinha modelo (fica escondida e é copiada)
    public RectTransform areaMassagem;    // onde as bolinhas aparecem
    public ParticleSystem explosao;       // o Particle System "Explosao" (pedacinhos quando a bolinha estoura)
    public TMP_Text textoPontuacao;       // "PONTOS 40"
    public GameObject textoVitoria;       // título "VOCÊ GANHOU!"
    public TMP_Text textoCronometro;
    public GameObject textoDerrota;       // título "QUE PENA!"
    public TMP_Text textoMeta;            // "META 100"

    [Header("Tempo")]
    public float tempoInicial = 30f;           // duração do jogo
    public float tempoBolinha = 1.5f;          // segundos que cada bolinha fica na tela
    public float intervaloEntreBolinhas = 0.8f;
    public int maximoNaTela = 4;               // bolinhas ao mesmo tempo, no máximo
    [Range(0f, 1f)] public float chanceBolinhaRuim = 0.3f; // 0.3 = 30% das bolinhas são ruins

    [Header("Pontuação")]
    public int pontosParaGanhar = 100;
    public int pontosPorAcerto = 10;
    public int perdaBolinhaRuim = 15;   // clicou numa bolinha ruim
    public int perdaClicarFora = 5;     // clicou fora das bolinhas
    public int perdaDeixarSumir = 5;    // deixou uma bolinha boa sumir

    [Header("Visual")]
    public float margemTopo = 130f; // espaço do placar: a bolinha não nasce embaixo dele
    public float margemBordas = 30f;

    [Header("Mensagens do resumo final")]
    public string mensagemVitoria = "A cliente está relaxada!";
    public string mensagemDerrota = "A cliente ainda está tensa!";

    [Header("Interface")]
    public RectTransform caixaPontos;
    public RectTransform caixaMeta;
    public RectTransform caixaTempo;
    public CanvasGroup telaFinal;
    public RectTransform cartaoFinal;
    public TMP_Text textoResumo;
    public Button botaoSair;

    float tempoRestante;
    float tempoAteProximaBolinha;
    int pontos;
    int bolinhasNaTela;
    bool jogando; // false durante a introdução e depois que o jogo acaba
    int ultimoSegundo;

    // "Pulinhos" do placar: 1 = acabou de acontecer, vai diminuindo até 0
    float pulsoGanhou;
    float pulsoPerdeu;
    float pulsoTempo;

    // Prepara a partida: esconde a bolinha modelo e as telas, liga o SAIR e o clique no fundo
    void Start()
    {
        // A bolinha modelo da cena só serve para ser copiada
        if (bolinhaPrefab.scene.IsValid())
            bolinhaPrefab.SetActive(false);

        textoVitoria.SetActive(false);
        textoDerrota.SetActive(false);
        telaFinal.gameObject.SetActive(false);
        botaoSair.onClick.AddListener(Sair);

        // Clicar no fundo (fora das bolinhas) avisa este script
        areaMassagem.gameObject.AddComponent<CliqueNoFundo>().gerenciador = this;

        MostrarMouse();
        tempoRestante = tempoInicial;
        textoMeta.text = "Meta: " + pontosParaGanhar;
        AtualizarPlacar();

        // Espera um instante e começa o jogo (a explicação fica na tela da Mab, antes)
        Invoke(nameof(ComecarPartida), 0.5f);
    }

    // Libera o jogo (as bolinhas começam a aparecer)
    void ComecarPartida()
    {
        jogando = true;
    }

    // Anima o placar, conta o tempo e cria bolinhas novas no intervalo certo
    void Update()
    {
        AnimarPlacar();

        if (!jogando)
            return;

        tempoRestante -= Time.deltaTime;
        AtualizarCronometro();

        if (tempoRestante <= 0f)
        {
            TerminarJogo();
            return;
        }

        // De tempos em tempos aparece uma bolinha nova (se não tiver bolinhas demais na tela)
        tempoAteProximaBolinha -= Time.deltaTime;
        if (tempoAteProximaBolinha <= 0f && bolinhasNaTela < maximoNaTela)
        {
            CriarBolinha();
            tempoAteProximaBolinha = intervaloEntreBolinhas;
        }
    }

    // ---------- Bolinhas ----------

    // Cria uma bolinha (boa ou ruim, sorteado) num lugar livre da área
    void CriarBolinha()
    {
        // Primeiro escolhe o lugar, depois cria a bolinha lá
        float tamanho = ((RectTransform)bolinhaPrefab.transform).sizeDelta.x;
        Vector2 lugar = SortearPosicao(tamanho);

        GameObject nova = Instantiate(bolinhaPrefab, areaMassagem);
        ((RectTransform)nova.transform).anchoredPosition = lugar;
        nova.SetActive(true);

        bool ruim = Random.value < chanceBolinhaRuim;
        nova.GetComponent<Bolinha>().Iniciar(this, tempoBolinha, ruim);
        bolinhasNaTela++;
    }

    // Um lugar aleatório dentro da área, longe das bordas, do placar e das outras bolinhas
    Vector2 SortearPosicao(float tamanhoBolinha)
    {
        float raio = tamanhoBolinha / 2f;
        float metadeLargura = areaMassagem.rect.width / 2f;
        float metadeAltura = areaMassagem.rect.height / 2f;

        Vector2 pos = Vector2.zero;
        for (int tentativa = 0; tentativa < 12; tentativa++)
        {
            pos.x = Random.Range(-metadeLargura + margemBordas + raio, metadeLargura - margemBordas - raio);
            pos.y = Random.Range(-metadeAltura + margemBordas + raio, metadeAltura - margemTopo - raio);
            if (LugarLivre(pos, tamanhoBolinha))
                break;
        }
        return pos;
    }

    // Diz se o lugar está longe o bastante das outras bolinhas
    bool LugarLivre(Vector2 pos, float tamanhoBolinha)
    {
        foreach (Bolinha outra in areaMassagem.GetComponentsInChildren<Bolinha>())
        {
            Vector2 posicaoOutra = ((RectTransform)outra.transform).anchoredPosition;
            if (Vector2.Distance(pos, posicaoOutra) < tamanhoBolinha * 1.5f)
                return false;
        }
        return true;
    }

    // ---------- Avisos que chegam das bolinhas e do fundo ----------

    // Clicou numa bolinha boa: ganha pontos
    public void AcertouBolinha()
    {
        bolinhasNaTela--;
        if (jogando)
            MudarPontos(pontosPorAcerto);
    }

    // Clicou numa bolinha ruim: perde pontos
    public void ClicouBolinhaRuim()
    {
        bolinhasNaTela--;
        if (jogando)
            MudarPontos(-perdaBolinhaRuim);
    }

    // Uma bolinha sumiu sozinha (o tempo dela acabou)
    public void BolinhaSumiu(bool eraRuim)
    {
        bolinhasNaTela--;
        if (jogando && !eraRuim)
            MudarPontos(-perdaDeixarSumir);
    }

    // Clicou fora das bolinhas: perde pontos
    public void ClicouFora()
    {
        if (jogando)
            MudarPontos(-perdaClicarFora);
    }

    // Solta pedacinhos do Particle System no lugar da bolinha, na cor dela
    public void Explodir(Vector3 lugar, Color cor, int quantidade)
    {
        explosao.transform.position = lugar;
        ParticleSystem.EmitParams config = new ParticleSystem.EmitParams();
        config.startColor = cor;
        config.applyShapeToPosition = true;
        explosao.Emit(config, quantidade);
    }

    // Soma ou tira pontos (nunca fica negativo), faz o placar pulsar e toca o som
    void MudarPontos(int quanto)
    {
        pontos = Mathf.Max(0, pontos + quanto);
        AtualizarPlacar();

        if (quanto > 0)
            pulsoGanhou = 1f;
        else
            pulsoPerdeu = 1f;
        Sons.Tocar(quanto > 0 ? "Acerto" : "Erro");
    }

    // ---------- Fim de jogo ----------

    // Fim do tempo: some com as bolinhas, registra o resultado e chama a tela final
    void TerminarJogo()
    {
        jogando = false;
        explosao.Clear();   // apaga as partículas que ainda estão na tela

        // Some com as bolinhas que ainda estão na tela
        foreach (Bolinha bolinha in areaMassagem.GetComponentsInChildren<Bolinha>())
            bolinha.Sumir();

        bool venceu = pontos >= pontosParaGanhar;
        Terminar(0, venceu);

        textoVitoria.SetActive(venceu);
        textoDerrota.SetActive(!venceu);

        string mensagem = venceu ? mensagemVitoria : mensagemDerrota;
        textoResumo.text = "<size=120%>" + mensagem + "</size>\n"
                         + "<alpha=#CC>Pontos: " + pontos + "      Meta: " + pontosParaGanhar;

        StartCoroutine(MostrarTelaFinal());
    }

    // A tela final escurece o fundo e o cartão aparece com "pop"
    IEnumerator MostrarTelaFinal()
    {
        yield return new WaitForSeconds(0.4f); // deixa as bolinhas sumirem antes

        telaFinal.gameObject.SetActive(true);

        // A tela escurece e o cartão aparece com "pop"
        for (float t = 0f; t < 0.4f; t += Time.deltaTime)
        {
            float p = t / 0.4f;
            telaFinal.alpha = p;
            cartaoFinal.localScale = Vector3.one * EstiloJogo.Pop(p);
            yield return null;
        }
        telaFinal.alpha = 1f;
        cartaoFinal.localScale = Vector3.one;
    }

    // ---------- Textos e animações ----------

    // Escreve os pontos e o tempo
    void AtualizarPlacar()
    {
        textoPontuacao.text = "Pontos: " + pontos;
        AtualizarCronometro();
    }

    // Escreve o tempo; nos últimos 5 segundos fica vermelho e pula a cada segundo
    void AtualizarCronometro()
    {
        int segundos = Mathf.Max(0, Mathf.CeilToInt(tempoRestante));
        textoCronometro.text = segundos + "s";

        // Nos últimos 5 segundos o tempo fica vermelho e pula a cada segundo
        bool acabando = segundos <= 5;
        textoCronometro.color = acabando ? EstiloJogo.CorErro : EstiloJogo.CorTexto;
        if (acabando && jogando && segundos != ultimoSegundo)
            pulsoTempo = 1f;
        ultimoSegundo = segundos;
    }

    // Ganhou pontos: a caixa dos pontos pula e fica verde.
    // Perdeu pontos: ela chacoalha e fica vermelha.
    void AnimarPlacar()
    {
        float passo = Time.deltaTime * 3.5f;
        pulsoGanhou = Mathf.MoveTowards(pulsoGanhou, 0f, passo);
        pulsoPerdeu = Mathf.MoveTowards(pulsoPerdeu, 0f, passo);
        pulsoTempo = Mathf.MoveTowards(pulsoTempo, 0f, passo);

        caixaPontos.localScale = Vector3.one * (1f + 0.25f * pulsoGanhou * pulsoGanhou + 0.1f * pulsoPerdeu);
        caixaPontos.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 45f) * 8f * pulsoPerdeu);

        Color cor = Color.Lerp(EstiloJogo.CorTexto, EstiloJogo.CorAcerto, pulsoGanhou);
        textoPontuacao.color = Color.Lerp(cor, EstiloJogo.CorErro, pulsoPerdeu);

        caixaTempo.localScale = Vector3.one * (1f + 0.2f * pulsoTempo * pulsoTempo);
    }
}
