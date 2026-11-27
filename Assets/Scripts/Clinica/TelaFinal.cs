using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

// Tela do final do jogo, na clínica.
// Quando o jogador volta de um minigame e TODOS os procedimentos da lista já foram feitos,
// a tela aparece aos poucos agradecendo e mostrando os pontos (a aprovação da Lana).
// O botão VOLTAR AO MENU zera tudo, para dar para jogar de novo.
public class TelaFinal : MonoBehaviour
{
    public CanvasGroup tela;
    public TMP_Text textoPontos;          // "80/100"
    public TMP_Text textoMensagem;        // frase de acordo com os pontos
    public TMP_Text textoProcedimentos;   // como foi cada procedimento
    public Image rosto;
    public Sprite rostoTriste, rostoNeutro, rostoFeliz;
    public MonoBehaviour[] desligarNoFinal; // andar e olhar com o mouse (o jogador para)

    // Os procedimentos da lista (números do script Procedimentos; o corte ficou fora do jogo)
    static readonly int[] NaLista = { 0, 1, 2, 4, 5, 6 };
    static readonly string[] Nomes = { "MASSAGEM", "MANICURE", "DEPILAÇÃO", "BRONZEAMENTO", "HIDRO", "MICROPIGMENTAÇÃO" };

    // Esconde a tela final e, se todos os procedimentos já foram feitos, mostra ela
    void Start()
    {
        tela.gameObject.SetActive(false);
        if (TodosFeitos())
            StartCoroutine(Mostrar());
    }

    // Diz se todos os procedimentos da lista já foram concluídos
    bool TodosFeitos()
    {
        foreach (int numero in NaLista)
            if (!Procedimentos.concluidos[numero])
                return false;
        return true;
    }

    // Para o jogador, mostra os pontos, a frase e o resultado de cada procedimento e a tela aparece aos poucos
    IEnumerator Mostrar()
    {
        yield return new WaitForSeconds(2.5f); // deixa a barra de aprovação animar antes

        // O jogador para de andar e o mouse aparece para clicar no botão
        foreach (MonoBehaviour script in desligarNoFinal)
            if (script != null)   // pula se algum script foi trocado/apagado
                script.enabled = false;
        MinigameBase.MostrarMouse();

        // Pontos e rosto da Lana
        int pontos = Mathf.Max(0, AprovacaoCliente.Valor);
        textoPontos.text = pontos + "/100";
        if (pontos >= 67)
        {
            rosto.sprite = rostoFeliz;
            textoMensagem.text = "A LANA AMOU O ATENDIMENTO E JÁ QUER VOLTAR!";
        }
        else if (pontos >= 34)
        {
            rosto.sprite = rostoNeutro;
            textoMensagem.text = "A LANA GOSTOU, MAS ALGUNS PROCEDIMENTOS PODIAM SER MELHORES.";
        }
        else
        {
            rosto.sprite = rostoTriste;
            textoMensagem.text = "A LANA NÃO SAIU MUITO FELIZ... NA PRÓXIMA VAI SER MELHOR!";
        }

        // Como foi cada procedimento (a aprovação de cada um é +10 quando ganha)
        string lista = "";
        for (int i = 0; i < NaLista.Length; i++)
        {
            bool foiBem = Procedimentos.listaAprovacao[NaLista[i]] > 0;
            lista += Nomes[i] + ": " + (foiBem ? "<color=#4CB97A>ÓTIMO!</color>" : "<color=#E0607A>PODIA MELHORAR</color>") + "\n";
        }
        textoProcedimentos.text = lista;

        // A tela aparece aos poucos
        tela.gameObject.SetActive(true);
        for (float t = 0f; t < 1f; t += Time.deltaTime)
        {
            tela.alpha = t;
            yield return null;
        }
        tela.alpha = 1f;
    }

    // Botão VOLTAR AO MENU
    public void VoltarAoMenu()
    {
        Procedimentos.Zerar();
        AprovacaoCliente.Zerar();
        SceneManager.LoadScene("Inicio");
    }
}
