using UnityEngine;

// Faz o robô "andar": quando o jogador se mexe, balança as pernas e os braços.
// O robô já veio do Blender com ossos (o esqueleto "rig"); aqui só giramos alguns deles por código,
// sem precisar de animação pronta. Parado, ele volta para a pose normal.
public class AnimacaoRobo : MonoBehaviour
{
    public CharacterController jogador;
    public float velocidadePasso = 9f;    // quão rápido as pernas balançam
    public float anguloPerna = 28f;       // quanto a perna vai para frente e para trás
    public float anguloJoelho = 35f;      // quanto o joelho dobra
    public float anguloBraco = 22f;       // quanto o braço balança
    public float bracosParaBaixo = 65f;   // o modelo vem de braços abertos: aqui eles abaixam

    Transform coxaE, coxaD, canelaE, canelaD, bracoE, bracoD;
    Transform[] ossos;
    Quaternion[] poseNormal;
    float fase;          // em que ponto do passo o robô está
    float andando;       // 0 = parado, 1 = andando (muda aos poucos)

    // Acha os ossos das pernas e dos braços no modelo e guarda a pose original de cada um
    void Start()
    {
        coxaE = Achar("DEF-thigh.L");
        coxaD = Achar("DEF-thigh.R");
        canelaE = Achar("DEF-shin.L");
        canelaD = Achar("DEF-shin.R");
        bracoE = Achar("DEF-upper_arm.L");
        bracoD = Achar("DEF-upper_arm.R");

        // Guarda a pose original de cada osso
        ossos = new[] { coxaE, coxaD, canelaE, canelaD, bracoE, bracoD };
        poseNormal = new Quaternion[ossos.Length];
        for (int i = 0; i < ossos.Length; i++)
            poseNormal[i] = ossos[i].localRotation;
    }

    // LateUpdate: roda depois do movimento do jogador
    void LateUpdate()
    {
        Vector3 velocidade = jogador.velocity;
        velocidade.y = 0f;
        andando = Mathf.MoveTowards(andando, velocidade.magnitude > 0.5f ? 1f : 0f, Time.deltaTime * 4f);
        fase += Time.deltaTime * velocidadePasso * andando;
        float passo = Mathf.Sin(fase) * andando;   // vai de -1 a 1: perna esquerda na frente / direita na frente

        // Começa sempre da pose original
        for (int i = 0; i < ossos.Length; i++)
            ossos[i].localRotation = poseNormal[i];

        Vector3 lado = transform.right;     // girar em volta deste eixo = balançar para frente e para trás
        Vector3 frente = transform.forward; // girar em volta deste eixo = abrir e fechar os braços

        // Braços abaixados
        Girar(bracoE, frente, bracosParaBaixo);
        Girar(bracoD, frente, -bracosParaBaixo);

        // Pernas: uma vai para frente enquanto a outra vai para trás
        Girar(coxaE, lado, -anguloPerna * passo);
        Girar(coxaD, lado, anguloPerna * passo);
        // O joelho dobra quando a perna está indo para trás
        Girar(canelaE, lado, anguloJoelho * Mathf.Max(0f, passo));
        Girar(canelaD, lado, anguloJoelho * Mathf.Max(0f, -passo));

        // Braços balançam ao contrário das pernas
        Girar(bracoE, lado, anguloBraco * passo);
        Girar(bracoD, lado, -anguloBraco * passo);
    }

    // Gira um osso em volta de um eixo (em graus), a partir da rotação que ele já tem
    void Girar(Transform osso, Vector3 eixo, float graus)
    {
        osso.rotation = Quaternion.AngleAxis(graus, eixo) * osso.rotation;
    }

    // Procura um osso pelo nome dentro do modelo (avisa no Console se não achar)
    Transform Achar(string nome)
    {
        foreach (Transform t in GetComponentsInChildren<Transform>(true))
            if (t.name == nome)
                return t;
        Debug.LogWarning("Osso não encontrado: " + nome);
        return null;
    }
}
