using TMPro;
using UnityEngine;

// A Lana, a cliente, fica na clínica esperando.
// Quando o jogador chega perto, ela vira para ele, dá um tchauzinho e fala uma frase num balão.
// A frase depende do último procedimento: se o jogador foi bem ela elogia, se foi mal ela reclama.
// Assim o jogador sabe como a cliente está se sentindo, sem ver número nenhum.
public class ClienteLana : MonoBehaviour
{
    public Transform jogador;
    public Transform modelo;           // o modelo do Blender (filho deste objeto)
    public TextMeshPro balao;         // texto 3D em cima da cabeça (sem Canvas)
    public float distanciaConversa = 4f;

    // Uma frase boa e uma ruim para cada procedimento (mesma ordem do Procedimentos)
    string[] frasesBoas =
    {
        "Minhas costas estão novinhas!",          // 0 Massagem
        "Amei as unhas! Olha que lindas!",        // 1 Manicure
        "Lisinha e quase não doeu!",              // 2 Depilação
        "",                                       // 3 Corte (não usado)
        "Que cor maravilhosa!",                   // 4 Bronzeamento
        "Que banho relaxante, nossa!",            // 5 Hidro
        "Minhas sobrancelhas estão perfeitas!",   // 6 Micropigmentação
    };
    string[] frasesRuins =
    {
        "Ai... ainda estou toda travada.",
        "Hmm... as unhas ficaram meio tortas.",
        "Ai ai, isso doeu demais...",
        "",
        "Acho que fiquei meio manchada...",
        "A água estava estranha...",
        "Uma sobrancelha ficou diferente da outra!",
    };

    Transform braco, antebraco;          // braço direito (para o tchauzinho)
    Quaternion poseBraco, poseAntebraco;
    const float DuracaoTchau = 1.6f;
    float tempoTchau;          // > 0 enquanto está acenando
    bool conversando;

    // Acha os ossos do braço direito, guarda a pose deles e prepara o balão com a frase
    void Start()
    {
        foreach (Transform t in modelo.GetComponentsInChildren<Transform>())
        {
            if (t.name == "braco1.r") braco = t;
            if (t.name == "braco2.r") antebraco = t;
        }
        poseBraco = braco.localRotation;
        poseAntebraco = antebraco.localRotation;

        balao.text = Frase();
        balao.gameObject.SetActive(false);
    }

    // Roda depois da animação: vira a Lana para o jogador, mostra o balão,
    // faz ela "respirar" e acenar quando o jogador chega perto
    void LateUpdate()
    {
        Vector3 paraJogador = jogador.position - transform.position;
        paraJogador.y = 0f;
        bool perto = paraJogador.magnitude < distanciaConversa;

        // Chegou perto agora: mostra o balão e acena
        if (perto && !conversando)
            tempoTchau = DuracaoTchau;
        conversando = perto;
        balao.gameObject.SetActive(perto);

        // Vira o corpo devagar para o jogador
        if (perto)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(paraJogador), Time.deltaTime * 4f);

        // O balão sempre de frente para a câmera
        balao.transform.rotation = Camera.main.transform.rotation;

        // "Respira": sobe e desce bem pouquinho
        float respira = Mathf.Sin(Time.time * 2f) * 0.01f;
        modelo.localPosition = new Vector3(0f, respira, 0f);

        // Tchauzinho: abre o braço até a altura do ombro, dobra o cotovelo para cima
        // e balança só o antebraço, de um lado para o outro
        braco.localRotation = poseBraco;
        antebraco.localRotation = poseAntebraco;
        if (tempoTchau > 0f)
        {
            tempoTchau -= Time.deltaTime;
            float subir = Mathf.Clamp01((DuracaoTchau - tempoTchau) * 5f);   // sobe rápido no começo
            float descer = Mathf.Clamp01(tempoTchau * 4f);                    // e abaixa no finalzinho
            float levantar = Mathf.SmoothStep(0f, 1f, Mathf.Min(subir, descer));
            float balanco = Mathf.Sin(Time.time * 12f) * 25f;
            braco.rotation = Quaternion.AngleAxis(95f * levantar, transform.forward) * braco.rotation;
            antebraco.rotation = Quaternion.AngleAxis((75f + balanco) * levantar, transform.forward) * antebraco.rotation;
        }
    }

    // Escolhe a frase do balão: um oi no começo, ou um elogio/reclamação do último procedimento
    string Frase()
    {
        int ultimo = Procedimentos.ultimo;
        if (ultimo < 0)
            return "Oi! Hoje é meu dia de beleza!\nPor onde a gente começa?";

        bool foiBem = Procedimentos.listaAprovacao[ultimo] > 0;
        return foiBem ? frasesBoas[ultimo] : frasesRuins[ultimo];
    }
}
