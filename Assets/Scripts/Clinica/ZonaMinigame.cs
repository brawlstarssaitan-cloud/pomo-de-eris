using UnityEngine;
using UnityEngine.SceneManagement;

// Coloque no objeto que abre o minigame (ex.: a cama, o armário). Não precisa de collider.
// Quando o jogador (tag Player) chega perto do objeto: mostra o aviso "Aperte E",
// a luz fica mais forte, e apertando a tecla abre a cena do minigame.
// Ao voltar do minigame, o jogador reaparece onde estava.
// Depois de concluído, o minigame não abre mais e a luz e as faíscas apagam.
//  - a 'luz' é OPCIONAL (pode deixar vazio, sem dar erro)
//  - várias zonas podem dividir a MESMA caixinha de aviso sem uma apagar a outra
public class ZonaMinigame : MonoBehaviour
{
    public string cenaDoMinigame;
    public int procedimento;   // número na lista (0 Massagem, 1 Manicure, 2 Depilação, 3 Corte, 4 Bronzeamento, 5 Hidro, 6 Micropigmentação)
    public KeyCode tecla = KeyCode.E;
    public float distanciaParaAparecer = 1.5f;   // quão perto do objeto o jogador precisa chegar

    [Header("Aviso na tela (caixinha \"Aperte E\")")]
    public CanvasGroup aviso;

    [Header("Luz e faíscas (opcionais)")]
    public Light luz;
    public float intensidadeLuzPerto = 3f;
    public GameObject faiscas;

    Bounds tamanhoDoObjeto;   // a "caixa" que envolve o desenho do objeto
    Transform jogador;
    float mostrar;            // 0 = aviso escondido, 1 = aviso aparecendo inteiro
    float intensidadeLuzLonge;
    bool avisoEstavaAtivo;    // para escrever o último frame do fade-out

    // Onde o jogador estava quando entrou no minigame ("static": sobrevive à troca de cena)
    static bool voltandoDoMinigame;
    static Vector3 posicaoDeVolta;
    static Quaternion rotacaoDeVolta;

    // Guarda onde o jogador está, para ele reaparecer aqui quando voltar para a clínica
    // (usado pelas zonas e pelo código secreto)
    public static void GuardarVolta(Transform jogador)
    {
        voltandoDoMinigame = true;
        posicaoDeVolta = jogador.position;
        rotacaoDeVolta = jogador.rotation;
    }

    // Mede o tamanho do objeto, acha o jogador, devolve ele ao lugar certo quando volta
    // de um minigame e desliga a zona se o procedimento já foi feito
    void Start()
    {
        tamanhoDoObjeto = CalcularTamanho();
        jogador = GameObject.FindGameObjectWithTag("Player").transform;
        if (luz != null)
        {
            intensidadeLuzLonge = luz.intensity;
            luz.shadows = LightShadows.None;   // luz só de enfeite: sem sombra o jogo fica bem mais leve
        }
        if (aviso != null) aviso.alpha = 0f;

        if (voltandoDoMinigame)
        {
            voltandoDoMinigame = false;
            // O CharacterController precisa estar desligado para mudar a posição na mão
            CharacterController cc = jogador.GetComponent<CharacterController>();
            cc.enabled = false;
            jogador.SetPositionAndRotation(posicaoDeVolta, rotacaoDeVolta);
            cc.enabled = true;
        }

        // Já fez este minigame? Apaga a luz e as faíscas e desliga a zona (não dá para jogar de novo)
        if (Procedimentos.concluidos[procedimento])
        {
            if (luz != null) luz.enabled = false;
            if (faiscas != null) faiscas.SetActive(false);
            enabled = false;   // o Update para de rodar, então o "Aperte E" não aparece mais
        }
    }

    // Perto do objeto: mostra o "Aperte E" e acende a luz; apertando E, abre o minigame
    void Update()
    {
        bool perto = JogadorDentro();

        if (perto && Input.GetKeyDown(tecla) && !MenuPausa.Pausado)
        {
            GuardarVolta(jogador);
            Sons.Tocar("Abrir");
            SceneManager.LoadScene(cenaDoMinigame);
            return;
        }

        // Aviso e luz aparecem aos poucos quando o jogador chega perto
        mostrar = Mathf.MoveTowards(mostrar, perto ? 1f : 0f, Time.deltaTime * 6f);

        // Só mexe no aviso enquanto ESTA zona está mostrando ou escondendo ele.
        // Assim, várias zonas dividem a mesma caixinha sem uma apagar a outra.
        bool avisoAtivo = perto || mostrar > 0f;
        if (aviso != null && (avisoAtivo || avisoEstavaAtivo))
        {
            aviso.alpha = mostrar;
            aviso.transform.localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, EstiloJogo.Pop(mostrar));
        }
        avisoEstavaAtivo = avisoAtivo;

        if (luz != null)
        {
            float pulso = 1f + Mathf.Sin(Time.time * 2.5f) * 0.15f;
            luz.intensity = Mathf.Lerp(intensidadeLuzLonge, intensidadeLuzPerto, mostrar) * pulso;
        }
    }

    // Junta o tamanho de todas as partes desenhadas do objeto (menos as faíscas, que voam longe)
    // e das caixas de colisão (que seguram o jogador longe do modelo)
    Bounds CalcularTamanho()
    {
        Bounds caixa = new Bounds(transform.position, Vector3.zero);
        foreach (Renderer parte in GetComponentsInChildren<Renderer>())
            if (!(parte is ParticleSystemRenderer))
                caixa.Encapsulate(parte.bounds);
        foreach (Collider colisor in GetComponentsInChildren<Collider>())
            if (!colisor.isTrigger)
                caixa.Encapsulate(colisor.bounds);
        return caixa;
    }

    // O jogador está perto? Mede a distância até a borda do objeto, só no chão
    // (sem contar a altura), então funciona com qualquer modelo, com ou sem collider.
    bool JogadorDentro()
    {
        Vector3 maisPerto = tamanhoDoObjeto.ClosestPoint(jogador.position);
        maisPerto.y = jogador.position.y;
        return Vector3.Distance(maisPerto, jogador.position) < distanciaParaAparecer;
    }
}