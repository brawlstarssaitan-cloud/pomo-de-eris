using UnityEngine;

// Um pote de sal do minigame Hidro (os mesmos frascos do armário da clínica).
// Fica na bancada; quando o mouse passa por cima ele sobe um pouquinho.
// Escolhido, ele voa até em cima da banheira; despejando, ele inclina e os grãos caem.
// O objeto deste script é o "suporte" do pote (no centro dele); o modelo 3D é filho.
public class PoteDeSal : MonoBehaviour
{
    public int numeroSal;           // posição na lista HidroMinigame.Sais
    public ParticleSystem graos;    // fica na boca do pote
    public float alturaPote = 0.5f;

    Vector3 posCasa;
    Quaternion rotCasa;
    Transform destino;              // null = está na bancada
    bool despejando;
    float subida;                   // 0 a 1, quando o mouse está em cima

    public bool MouseEmCima { get; set; }

    // Guarda o lugar do pote no armário e começa sem despejar
    void Awake()
    {
        posCasa = transform.position;
        rotCasa = transform.rotation;
        Despejar(false);
    }

    // Sobe um pouco com o mouse em cima; escolhido, voa até a banheira e inclina para despejar
    void Update()
    {
        subida = Mathf.MoveTowards(subida, MouseEmCima && destino == null ? 1f : 0f, Time.deltaTime * 6f);

        Vector3 posAlvo;
        Quaternion rotAlvo;
        if (destino == null)
        {
            posAlvo = posCasa + Vector3.up * (alturaPote * 0.25f * EstiloJogo.Pop(subida));
            rotAlvo = rotCasa;
        }
        else
        {
            posAlvo = destino.position;
            // Pronto para despejar fica meio deitado; despejando, quase de cabeça para baixo
            rotAlvo = destino.rotation * Quaternion.Euler(0f, 0f, despejando ? 125f : 35f);
        }

        transform.position = Vector3.Lerp(transform.position, posAlvo, Time.deltaTime * 8f);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotAlvo, Time.deltaTime * 8f);
    }

    // Manda o pote voar até o ponto de despejo, em cima da banheira
    public void IrPara(Transform pontoDeDespejo) { destino = pontoDeDespejo; }

    // Manda o pote de volta para o armário
    public void Voltar()
    {
        destino = null;
        Despejar(false);
    }

    // Só despeja de verdade quando já está inclinado (senão o sal sairia na bancada)
    public bool Inclinado => destino != null && Vector3.Angle(transform.up, Vector3.up) > 90f;

    // Liga ou desliga os grãos caindo (só caem com o pote inclinado)
    public void Despejar(bool sim)
    {
        despejando = sim;
        if (graos == null)
            return;
        ParticleSystem.EmissionModule emissao = graos.emission;
        emissao.enabled = sim && Inclinado;
    }

    // Prepara as partículas dos grãos (cor do sal, caem até a água e somem)
    public void PrepararGraos(Color cor, Material material, Transform agua)
    {
        var principal = graos.main;
        principal.startColor = cor;
        principal.startLifetime = 2f;
        principal.startSpeed = 0.5f;
        principal.startSize = new ParticleSystem.MinMaxCurve(0.025f, 0.05f);
        principal.gravityModifier = 1f;
        principal.simulationSpace = ParticleSystemSimulationSpace.World;
        principal.maxParticles = 600;

        var emissao = graos.emission;
        emissao.rateOverTime = 140f;
        emissao.enabled = false;

        var forma = graos.shape;
        forma.shapeType = ParticleSystemShapeType.Cone;
        forma.angle = 10f;
        forma.radius = alturaPote * 0.12f;

        // Os grãos somem quando encostam na água
        var colisao = graos.collision;
        colisao.enabled = true;
        colisao.type = ParticleSystemCollisionType.Planes;
        colisao.SetPlane(0, agua);
        colisao.lifetimeLoss = 1f;
        colisao.bounce = 0f;

        graos.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        graos.Play();
    }
}
