using UnityEngine;
using TMPro;

// Tela que aparece antes de todo minigame: o instrutor (Mab) explica o procedimento
// (como jogar, para que serve e como fazer com segurança) num balão de fala,
// e do lado tem uma mostra do minigame com um "dedo" mostrando o que fazer.
// O minigame só começa quando o jogador aperta COMEÇAR.
public class TelaIntroducao : MonoBehaviour
{
    public MonoBehaviour minigame;      // o script do minigame (fica desligado até apertar COMEÇAR)
    public TMP_Text textoFala;          // o texto do balão (escrito no Inspector)
    public float letrasPorSegundo = 45f;

    [Header("Mostra do minigame")]
    public RectTransform dedo;          // a bolinha que mostra onde clicar
    public Vector2[] caminho;           // os pontos por onde o dedo passa (em loop)
    public float segundosPorPonto = 1f;

    float tempo;

    // Desliga o minigame até o jogador apertar COMEÇAR, mostra o mouse e esconde o texto
    void Awake()
    {
        // Opção "MOSTRAR DICAS" desligada no menu: pula esta tela e o minigame começa direto
        if (!Opcoes.MostrarDicas)
        {
            gameObject.SetActive(false);
            return;
        }

        // Desligado, o script do minigame não roda o Start nem o Update: o jogo fica esperando
        minigame.enabled = false;
        MinigameBase.MostrarMouse();
        textoFala.maxVisibleCharacters = 0;
    }

    // Escreve o texto letra por letra e anda o "dedo" da mostra pelos pontos do caminho
    void Update()
    {
        tempo += Time.deltaTime;

        // O texto vai aparecendo letra por letra, como se ela estivesse falando
        textoFala.maxVisibleCharacters = (int)(tempo * letrasPorSegundo);

        // O dedo anda de um ponto para o outro e "aperta" (encolhe) quando chega
        if (caminho.Length > 1)
        {
            float passo = tempo / segundosPorPonto;
            int atual = (int)passo % caminho.Length;
            int proximo = (atual + 1) % caminho.Length;
            float t = Mathf.Clamp01((passo % 1f) * 1.5f);   // anda e fica um pouquinho parado
            dedo.anchoredPosition = Vector2.Lerp(caminho[atual], caminho[proximo], t);
            dedo.localScale = Vector3.one * (t >= 1f ? 0.75f : 1f);
        }
    }

    // Botão COMEÇAR (no OnClick do Inspector)
    public void Comecar()
    {
        // Se clicar antes do texto terminar, primeiro mostra o texto todo
        int totalDeLetras = textoFala.textInfo.characterCount;
        if (textoFala.maxVisibleCharacters < totalDeLetras)
        {
            tempo = totalDeLetras / letrasPorSegundo;
            return;
        }
        gameObject.SetActive(false);
        minigame.enabled = true;
    }
}
