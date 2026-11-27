using UnityEngine;
using TMPro;

// Lista de itens no lado esquerdo da clínica.
// Clicar com o mouse abre ou fecha a lista. O procedimento concluído aparece riscado.
public class ListaItens : MonoBehaviour
{
    public GameObject painelItens;
    public TMP_Text[] textos;   // mesma ordem do script Procedimentos (vaga vazia = procedimento fora da lista)
    public Color corConcluido = new Color(0.7f, 0.7f, 0.7f);

    // Esconde a lista e risca os procedimentos que já foram feitos
    void Start()
    {
        painelItens.SetActive(false);

        // <s> e </s> são a "tag" do TextMeshPro que risca o texto
        for (int i = 0; i < textos.Length; i++)
        {
            if (textos[i] != null && Procedimentos.concluidos[i])
            {
                textos[i].text = "<s>" + textos[i].text + "</s>";
                textos[i].color = corConcluido;
            }
        }
    }

    // Clique do mouse abre ou fecha a lista (menos com o jogo pausado)
    void Update()
    {
        if (Input.GetMouseButtonDown(0) && !MenuPausa.Pausado)
        {
            painelItens.SetActive(!painelItens.activeSelf);
            Sons.Tocar("Clique");
        }
    }
}
