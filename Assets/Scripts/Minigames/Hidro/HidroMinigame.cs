using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

// Minigame do relaxamento hidro (banho com sais), em 3D:
//  - a cliente conta o incômodo dela (estresse, pele ruim, dor nas costas...);
//  - na bancada ficam os potes de sal (os mesmos frascos do armário);
//    passando o mouse aparece o nome e para que serve; clicando, o pote vai até a banheira;
//  - segurando o mouse em cima da banheira (ou o botão DESPEJAR, ou a barra de espaço)
//    o pote inclina e o sal cai na água, que vai ficando da cor do sal;
//  - o medidor na tela mostra quanto sal já foi; é preciso parar perto da linha MEDIDA;
//  - PRONTO entrega a rodada. São 2 rodadas (2 procedimentos) por minigame.
// Ganha: acertou o sal e a quantidade nas duas rodadas.
// Perde: errou o sal (ou misturou sais) OU errou MUITO a quantidade.
public class HidroMinigame : MinigameBase
{
    // Um sal: nome, para que serve, cor e frases da cliente que pedem por ele
    public struct Sal
    {
        public string Nome;
        public string Efeito;
        public Color Cor;
        public string[] Falas;
    }

    // A ordem aqui é a mesma dos potes na bancada (o montador da cena lê daqui)
    public static readonly Sal[] Sais =
    {
        new Sal
        {
            Nome = "Sal do Himalaia", Efeito = "Alivia o estresse", Cor = new Color(0.96f, 0.55f, 0.65f),
            Falas = new[] { "Estou muito estressada com o trabalho.", "Minha semana foi uma correria, estou uma pilha de nervos!" }
        },
        new Sal
        {
            Nome = "Sal verde", Efeito = "Flores e corantes naturais: cuida da pele", Cor = new Color(0.4f, 0.78f, 0.4f),
            Falas = new[] { "Minha pele está ressecada e cheia de manchas.", "Queria deixar minha pele mais bonita e macia!" }
        },
        new Sal
        {
            Nome = "Sal de Epsom", Efeito = "Relaxa os músculos", Cor = new Color(0.62f, 0.78f, 0.98f),
            Falas = new[] { "Minhas costas estão doendo de tanto ficar sentada.", "Treinei demais ontem, estou toda dolorida!" }
        },
        new Sal
        {
            Nome = "Sal de lavanda", Efeito = "Ajuda a dormir", Cor = new Color(0.65f, 0.5f, 0.9f),
            Falas = new[] { "Não consigo dormir direito faz dias.", "Ando com insônia, queria descansar melhor." }
        },
        new Sal
        {
            Nome = "Sal de eucalipto", Efeito = "Melhora a respiração", Cor = new Color(0.35f, 0.8f, 0.78f),
            Falas = new[] { "Estou gripada e com o nariz entupido.", "Minha respiração anda pesada, queria respirar melhor." }
        },
    };

    public int rodadas = 2;
    public float tempoPorRodada = 30f;
    public float pausaEntreRodadas = 2.5f;

    [Header("Quantidade (1 = medidor cheio)")]
    public Vector2 doseSorteada = new Vector2(0.3f, 0.75f);  // a linha MEDIDA fica entre esses valores
    public float velocidadeDespejar = 0.22f;                 // quanto o medidor enche por segundo
    public float margemCerta = 0.06f;                        // até aqui de diferença: "Na medida!"
    public float margemErroGrande = 0.2f;                    // passou disso: errou MUITO (perde)
    public float limiteMistura = 0.04f;                      // mais que isso de outro sal = misturou

    [Header("Cena 3D")]
    public Camera camMinigame;
    public PoteDeSal[] potes;           // mesma ordem da lista Sais
    public Transform pontoDeDespejo;    // em cima da banheira
    public AguaBanheira agua;
    public Material materialGraos;

    [Header("Medidor")]
    public Image conteudo;              // barra que enche (Image do tipo Filled)
    public RectTransform linhaMedida;
    public BotaoSegurar botaoDespejar;

    [Header("Cliente")]
    public Image rosto;
    public Sprite rostoNeutro, rostoFeliz, rostoTriste;
    public TMP_Text textoFala;
    public TMP_Text textoRodada;

    [Header("Interface")]
    public RectTransform[] etiquetas;   // plaquinha com o nome embaixo de cada pote (mesma ordem dos potes)
    public RectTransform dica;          // caixinha com o efeito do sal, perto do mouse
    public TMP_Text textoDica;
    public TMP_Text textoSalEscolhido;
    public TMP_Text textoTempo;
    public TMP_Text textoAviso;         // "Na medida!", "Sal errado!"... no meio da tela
    public TMP_Text textoResultado;
    public TMP_Text textoDetalhe;       // acertos e aprovação, embaixo do resultado (opcional)
    public Image rostoFinal;            // rosto da cliente no resultado (opcional)
    public GameObject painelFinal;

    int rodada;
    int salPedido;
    int salEscolhido = -1;
    float dose;
    float[] quantidade;         // quanto de cada sal já caiu na água
    float restoCaindo;          // depois de parar, um restinho de sal ainda cai
    float proximoRespingo;
    float tempoRestante;
    float tempoAviso;
    bool despejandoComMouse;    // o clique começou fora dos potes e da interface
    bool esperando;             // entre uma rodada e outra
    bool acabou;
    int acertos;
    List<int> pedidos;

    // Prepara os grãos de cada pote, sorteia os incômodos das rodadas e começa a primeira
    void Start()
    {
        MostrarMouse();
        painelFinal.SetActive(false);
        dica.gameObject.SetActive(false);
        quantidade = new float[Sais.Length];

        foreach (PoteDeSal pote in potes)
            pote.PrepararGraos(Sais[pote.numeroSal].Cor, materialGraos, agua.transform);

        // Sorteia incômodos diferentes para cada rodada
        pedidos = new List<int>();
        for (int i = 0; i < Sais.Length; i++)
            pedidos.Add(i);
        for (int i = 0; i < pedidos.Count; i++)
        {
            int j = Random.Range(i, pedidos.Count);
            (pedidos[i], pedidos[j]) = (pedidos[j], pedidos[i]);
        }

        ComecarRodada();
    }

    // Nova rodada: fala da cliente, dose sorteada no medidor e água limpa
    void ComecarRodada()
    {
        salPedido = pedidos[rodada % pedidos.Count];
        string[] falas = Sais[salPedido].Falas;
        textoFala.text = falas[Random.Range(0, falas.Length)];
        textoRodada.text = "Rodada " + (rodada + 1) + " de " + rodadas;
        rosto.sprite = rostoNeutro;

        dose = Random.Range(doseSorteada.x, doseSorteada.y);
        float alturaMedidor = conteudo.rectTransform.rect.height;
        linhaMedida.anchoredPosition = new Vector2(linhaMedida.anchoredPosition.x, dose * alturaMedidor);

        if (salEscolhido >= 0)
            potes[salEscolhido].Voltar();
        salEscolhido = -1;
        textoSalEscolhido.text = "Nenhum pote escolhido";
        TrocarAgua();
        tempoRestante = tempoPorRodada;
        Avisar("", Color.white, 0f);
        esperando = false;
    }

    // Tempo, dica do pote embaixo do mouse, escolher pote com clique e despejar segurando
    void Update()
    {
        AtualizarEtiquetas();

        if (tempoAviso > 0f)
        {
            tempoAviso -= Time.deltaTime;
            if (tempoAviso <= 0f && !esperando)
                textoAviso.text = "";
        }

        if (acabou || esperando)
        {
            PararDeDespejar();
            dica.gameObject.SetActive(false);
            return;
        }

        tempoRestante -= Time.deltaTime;
        textoTempo.text = "Tempo: " + Mathf.Max(0, Mathf.CeilToInt(tempoRestante));
        if (tempoRestante <= 0f)
        {
            Pronto();
            return;
        }

        bool mouseNaInterface = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        PoteDeSal poteNoMouse = mouseNaInterface ? null : PoteEmbaixoDoMouse();
        foreach (PoteDeSal pote in potes)
            pote.MouseEmCima = pote == poteNoMouse;
        MostrarDica(poteNoMouse);

        if (Input.GetMouseButtonDown(0))
        {
            despejandoComMouse = false;
            if (poteNoMouse != null)
                EscolherSal(poteNoMouse.numeroSal);
            else if (!mouseNaInterface)
                despejandoComMouse = true;
        }
        if (!Input.GetMouseButton(0))
            despejandoComMouse = false;

        bool apertando = botaoDespejar.segurando || Input.GetKey(KeyCode.Space) || despejandoComMouse;
        if (apertando && salEscolhido < 0)
        {
            Avisar("Escolha um pote de sal primeiro!", EstiloJogo.CorAlerta, 1f);
            apertando = false;
        }

        if (salEscolhido >= 0)
        {
            PoteDeSal pote = potes[salEscolhido];
            pote.Despejar(apertando);

            // O sal só conta quando o pote já está inclinado e o grão chega na água
            if (apertando && pote.Inclinado)
                restoCaindo = 0.15f;
            else
                restoCaindo -= Time.deltaTime;

            if (restoCaindo > 0f)
            {
                quantidade[salEscolhido] += velocidadeDespejar * Time.deltaTime;
                if (Time.time >= proximoRespingo)
                {
                    proximoRespingo = Time.time + 0.18f;
                    agua.Respingar(agua.NaSuperficie(pote.graos.transform.position));
                }
            }
        }

        AtualizarMedidor();
        if (Total() >= 1f)
            Pronto(); // transbordou
    }

    PoteDeSal PoteEmbaixoDoMouse()
    {
        Ray raio = camMinigame.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(raio, out RaycastHit acerto, 100f))
            return acerto.collider.GetComponentInParent<PoteDeSal>();
        return null;
    }

    // Mostra perto do mouse o nome e o efeito do sal do pote (ou esconde, se não tiver pote)
    void MostrarDica(PoteDeSal pote)
    {
        dica.gameObject.SetActive(pote != null);
        if (pote == null)
            return;
        Sal sal = Sais[pote.numeroSal];
        textoDica.text = "<size=125%><color=#3D4D61>" + sal.Nome + "</color></size>\n" + sal.Efeito;
        dica.position = Input.mousePosition + new Vector3(20f, 20f, 0f);
    }

    // Cada nome fica embaixo do lugar do pote na bancada
    void AtualizarEtiquetas()
    {
        for (int i = 0; i < potes.Length && i < etiquetas.Length; i++)
        {
            Vector3 pe = potes[i].transform.position - Vector3.up * potes[i].alturaPote * 0.7f;
            Vector3 tela = camMinigame.WorldToScreenPoint(pe);
            etiquetas[i].position = tela;
            etiquetas[i].gameObject.SetActive(tela.z > 0f && i != salEscolhido);
        }
    }

    // Soma de todo o sal que já está na água
    float Total()
    {
        float total = 0f;
        foreach (float q in quantidade)
            total += q;
        return total;
    }

    // A cor da mistura (média das cores, pesada pela quantidade de cada sal)
    Color CorDaMistura()
    {
        float total = Total();
        if (total <= 0f)
            return Color.white;
        Color cor = Color.black;
        for (int i = 0; i < quantidade.Length; i++)
            cor += Sais[i].Cor * (quantidade[i] / total);
        cor.a = 1f;
        return cor;
    }

    // Atualiza o medidor e a cor da água com a mistura atual
    void AtualizarMedidor()
    {
        float total = Total();
        conteudo.fillAmount = Mathf.Min(1f, total);
        conteudo.color = CorDaMistura();
        agua.Tingir(CorDaMistura(), total / 0.8f);
    }

    // O pote escolhido para de soltar grãos
    void PararDeDespejar()
    {
        if (salEscolhido >= 0)
            potes[salEscolhido].Despejar(false);
    }

    // Escolhe o pote (o número do sal vem do pote clicado). Clicar de novo devolve o pote.
    public void EscolherSal(int numero)
    {
        if (acabou || esperando)
            return;

        if (salEscolhido >= 0)
            potes[salEscolhido].Voltar();

        if (numero == salEscolhido)
        {
            salEscolhido = -1;
            textoSalEscolhido.text = "Nenhum pote escolhido";
            return;
        }

        salEscolhido = numero;
        potes[numero].IrPara(pontoDeDespejo);
        textoSalEscolhido.text = Sais[numero].Nome;
    }

    // Botão TROCAR ÁGUA: joga fora a água com sal para tentar de novo
    public void BotaoTrocarAgua()
    {
        if (acabou || esperando)
            return;
        TrocarAgua();
        Avisar("Água trocada!", EstiloJogo.CorAlerta, 1.2f);
    }

    // Esvazia a banheira (zera os sais) e começa com água limpa
    void TrocarAgua()
    {
        for (int i = 0; i < quantidade.Length; i++)
            quantidade[i] = 0f;
        restoCaindo = 0f;
        agua.Limpar();
        AtualizarMedidor();
    }

    // Botão PRONTO (ou quando o tempo acaba / a banheira transborda): confere a rodada
    public void Pronto()
    {
        if (acabou || esperando)
            return;
        esperando = true;
        PararDeDespejar();

        float total = Total();
        float certo = quantidade[salPedido];
        float erro = total - dose;
        bool passou;
        string mensagem;
        Color cor;

        if (total <= 0.001f)
        {
            passou = false;
            mensagem = "Nenhum sal!\n<size=60%>O certo era o " + Sais[salPedido].Nome + "</size>";
            cor = EstiloJogo.CorErro;
        }
        else if (certo <= 0.001f)
        {
            passou = false;
            mensagem = "Sal errado!\n<size=60%>O certo era o " + Sais[salPedido].Nome + "</size>";
            cor = EstiloJogo.CorErro;
        }
        else if (total - certo > limiteMistura)
        {
            passou = false;
            mensagem = "Misturou os sais!\n<size=60%>Era só o " + Sais[salPedido].Nome + "</size>";
            cor = EstiloJogo.CorErro;
        }
        else if (total >= 1f)
        {
            passou = false;
            mensagem = "Transbordou!";
            cor = EstiloJogo.CorErro;
        }
        else if (Mathf.Abs(erro) > margemErroGrande)
        {
            passou = false;
            mensagem = erro > 0f ? "Sal demais!" : "Sal de menos!";
            cor = EstiloJogo.CorErro;
        }
        else if (Mathf.Abs(erro) <= margemCerta)
        {
            passou = true;
            mensagem = "Na medida!";
            cor = EstiloJogo.CorAcerto;
        }
        else
        {
            passou = true;
            mensagem = erro > 0f ? "Passou um pouco!" : "Faltou um pouco!";
            cor = EstiloJogo.CorAlerta;
        }

        if (tempoRestante <= 0f)
            mensagem = "<size=70%>Tempo esgotado!</size>\n" + mensagem;

        if (passou)
            acertos++;
        if (rodada + 1 < rodadas)   // na última rodada quem toca é o som de vitória/derrota
            Sons.Tocar(passou ? "Acerto" : "Erro");
        rosto.sprite = passou ? rostoFeliz : rostoTriste;
        Avisar(mensagem, cor, pausaEntreRodadas);
        StartCoroutine(ProximaRodada());
    }

    // Espera um pouco e vai para a próxima rodada (ou termina, se foi a última)
    IEnumerator ProximaRodada()
    {
        yield return new WaitForSeconds(pausaEntreRodadas);
        rodada++;
        if (rodada < rodadas)
            ComecarRodada();
        else
            Finalizar();
    }

    // Fim das rodadas: registra o resultado e mostra a tela final com os acertos
    void Finalizar()
    {
        acabou = true;
        painelFinal.SetActive(true);

        bool venceu = acertos >= rodadas;
        Terminar(5, venceu);

        string titulo = venceu ? "Cliente relaxada!" : "Cliente insatisfeita!";
        string detalhe = "Acertos: " + acertos + " de " + rodadas;
        if (rostoFinal != null)
            rostoFinal.sprite = venceu ? rostoFeliz : rostoTriste;
        if (textoDetalhe != null)
        {
            textoResultado.text = titulo;
            textoDetalhe.text = detalhe;
        }
        else
            textoResultado.text = titulo + "\n" + detalhe;
        textoAviso.text = "";
    }

    // Mostra um aviso no meio da tela, com uma cor, por alguns segundos
    void Avisar(string texto, Color cor, float duracao)
    {
        textoAviso.text = texto;
        textoAviso.color = cor;
        tempoAviso = duracao;
    }
}
