using UnityEngine;

// Câmera do menu inicial: passeia pela clínica.
// Em cada lugar ela desliza devagar de "de" até "para", sempre olhando para "olharPara".
// A cada X segundos a tela escurece e a câmera troca de lugar.
// Os lugares ficam na lista "Lugares" no Inspector (posições da cena tccgame).
public class CameraPasseio : MonoBehaviour
{
    [System.Serializable]
    public class Lugar
    {
        public string nome;
        public Vector3 de;
        public Vector3 para;
        public Vector3 olharPara;
    }

    public Lugar[] lugares;
    public float segundosPorLugar = 5f;
    public float segundosEscurecendo = 0.6f;
    public CanvasGroup telaPreta;       // imagem preta na frente da clínica (atrás do menu)
    public MenuFundoClinica fundo;

    int atual;
    float tempo;

    // Desliza a câmera pelo lugar da vez, troca de lugar a cada X segundos
    // e escurece a tela no começo e no fim de cada lugar
    void Update()
    {
        // Enquanto a clínica não carrega, a tela fica preta
        if (!fundo.carregou)
        {
            telaPreta.alpha = 1f;
            return;
        }

        tempo += Time.deltaTime;
        if (tempo >= segundosPorLugar)
        {
            tempo = 0f;
            atual = (atual + 1) % lugares.Length; // depois do último, volta para o primeiro
        }

        // Desliza devagar e olha para o ponto escolhido
        Lugar lugar = lugares[atual];
        transform.position = Vector3.Lerp(lugar.de, lugar.para, tempo / segundosPorLugar);
        transform.LookAt(lugar.olharPara);

        // Escurece no começo e no fim de cada lugar, para a troca não ficar seca
        float clareandoNoInicio = 1f - tempo / segundosEscurecendo;
        float escurecendoNoFim = 1f - (segundosPorLugar - tempo) / segundosEscurecendo;
        telaPreta.alpha = Mathf.Clamp01(Mathf.Max(clareandoNoInicio, escurecendoNoFim));
    }
}
