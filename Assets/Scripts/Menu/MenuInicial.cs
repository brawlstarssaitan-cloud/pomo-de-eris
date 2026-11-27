using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// Botões do menu inicial: jogar (com a tela de boas-vindas), abrir/fechar as opções e sair do jogo.
// (Créditos usa o SceneController, direto no botão.)
public class MenuInicial : MonoBehaviour
{
    public Button botaoOpcoes;
    public Button botaoSair;

    [Header("Boas-vindas (aparece depois de JOGAR)")]
    public CanvasGroup telaBoasVindas;
    public TMP_Text textoBoasVindas;
    public CanvasGroup escurecer;          // imagem preta (dentro da tela de boas-vindas) que escurece antes da clínica
    public float letrasPorSegundo = 40f;

    [Header("Opções (os controles ficam no script PainelOpcoes, no cartão)")]
    public CanvasGroup painelOpcoes;
    public RectTransform cartaoOpcoes;
    public Button botaoVoltar;

    // Liga os botões às funções e esconde as opções e a tela de boas-vindas
    void Start()
    {
        botaoOpcoes.onClick.AddListener(AbrirOpcoes);
        botaoVoltar.onClick.AddListener(FecharOpcoes);
        botaoSair.onClick.AddListener(Sair);
        painelOpcoes.gameObject.SetActive(false);
        telaBoasVindas.gameObject.SetActive(false);
    }

    // Botão JOGAR: a tela de boas-vindas aparece aos poucos e o texto vai sendo escrito
    public void Jogar()
    {
        telaBoasVindas.gameObject.SetActive(true);
        StartCoroutine(MostrarBoasVindas());
    }

    // A tela de boas-vindas aparece aos poucos e o texto é escrito letra por letra
    IEnumerator MostrarBoasVindas()
    {
        textoBoasVindas.maxVisibleCharacters = 0;
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            telaBoasVindas.alpha = t / 0.8f;
            yield return null;
        }
        telaBoasVindas.alpha = 1f;

        for (float t = 0f; textoBoasVindas.maxVisibleCharacters < textoBoasVindas.textInfo.characterCount; t += Time.deltaTime)
        {
            textoBoasVindas.maxVisibleCharacters = (int)(t * letrasPorSegundo);
            yield return null;
        }
    }

    // Botão COMEÇAR da tela de boas-vindas: 1º clique mostra o texto todo, 2º vai para a clínica
    public void ComecarJogo()
    {
        if (textoBoasVindas.maxVisibleCharacters < textoBoasVindas.textInfo.characterCount)
        {
            StopAllCoroutines();
            telaBoasVindas.alpha = 1f;
            textoBoasVindas.maxVisibleCharacters = 99999;
            return;
        }
        StartCoroutine(IrParaClinica());
    }

    // A tela escurece devagar e depois a clínica carrega
    IEnumerator IrParaClinica()
    {
        for (float t = 0f; t < 0.8f; t += Time.deltaTime)
        {
            escurecer.alpha = t / 0.8f;
            yield return null;
        }
        escurecer.alpha = 1f;
        SceneManager.LoadScene("Clinica");
    }

    // Botão OPÇÕES: mostra o painel de opções com animação
    public void AbrirOpcoes()
    {
        painelOpcoes.gameObject.SetActive(true);
        StartCoroutine(AnimarPainel());
    }

    // Botão VOLTAR: esconde o painel de opções
    void FecharOpcoes()
    {
        painelOpcoes.gameObject.SetActive(false);
    }

    // A tela escurece e o cartão das opções aparece com "pop"
    IEnumerator AnimarPainel()
    {
        for (float t = 0f; t < 0.3f; t += Time.deltaTime)
        {
            painelOpcoes.alpha = t / 0.3f;
            cartaoOpcoes.localScale = Vector3.one * EstiloJogo.Pop(t / 0.3f);
            yield return null;
        }
        painelOpcoes.alpha = 1f;
        cartaoOpcoes.localScale = Vector3.one;
    }

    // Botão SAIR: fecha o jogo (no editor, só para o Play)
    void Sair()
    {
        Application.Quit(); // fecha o jogo (só funciona no jogo exportado)
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // no editor, só para o Play
#endif
    }
}
