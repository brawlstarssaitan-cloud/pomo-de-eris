using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Barra de aprovação da cliente, no canto de cima da clínica.
// Mostra a aprovação (0 a 100) e uma carinha: triste, normal ou feliz.
// Ao voltar de um minigame, a barra anda devagar até o valor novo.
public class BarraAprovacao : MonoBehaviour
{
    public int valorInicial = 50;   // quando o jogo começa

    public RectTransform preenchimento;   // a parte colorida da barra
    public Image imagemPreenchimento;
    public TMP_Text texto;                // "Aprovação da Lana: 50%"
    public Image rosto;
    public Sprite rostoTriste, rostoNormal, rostoFeliz;

    float valorNaTela;   // o número que a barra está mostrando agora

    // Começa mostrando o valor de antes do minigame e dispara a animação até o valor novo
    void Start()
    {
        if (AprovacaoCliente.Valor < 0)
            AprovacaoCliente.Valor = valorInicial;

        // Começa no valor de antes do minigame e anda até o valor novo
        int mudanca = AprovacaoCliente.UltimaMudanca;
        AprovacaoCliente.UltimaMudanca = 0;
        valorNaTela = AprovacaoCliente.Valor - mudanca;
        StartCoroutine(Animar());
    }

    // Espera a cena aparecer e vai andando o número da barra até a aprovação atual
    IEnumerator Animar()
    {
        yield return new WaitForSeconds(0.7f); // espera a cena aparecer
        while (valorNaTela != AprovacaoCliente.Valor)
        {
            valorNaTela = Mathf.MoveTowards(valorNaTela, AprovacaoCliente.Valor, Time.deltaTime * 15f);
            yield return null;
        }
    }

    // Todo quadro: ajusta o tamanho da barra, o texto e a cor/rosto conforme a aprovação
    void Update()
    {
        float fracao = valorNaTela / 100f;
        preenchimento.anchorMax = new Vector2(fracao, 1f);
        texto.text = "Aprovação da Lana: " + Mathf.RoundToInt(valorNaTela) + "%";

        // Vermelho quando está baixa, amarelo no meio, verde quando está alta
        if (valorNaTela < 34)
        {
            imagemPreenchimento.color = new Color(0.9f, 0.35f, 0.35f);
            rosto.sprite = rostoTriste;
        }
        else if (valorNaTela < 67)
        {
            imagemPreenchimento.color = new Color(0.95f, 0.8f, 0.3f);
            rosto.sprite = rostoNormal;
        }
        else
        {
            imagemPreenchimento.color = new Color(0.4f, 0.8f, 0.4f);
            rosto.sprite = rostoFeliz;
        }
    }
}
