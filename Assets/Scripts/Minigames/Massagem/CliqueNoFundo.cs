using UnityEngine;
using UnityEngine.EventSystems;

// Fica na área da massagem (o minigame coloca sozinho, no Start).
// Quando o jogador clica no fundo, fora das bolinhas, avisa o minigame (que tira pontos).
// Clicar numa bolinha não chega aqui: a bolinha está na frente e recebe o clique antes.
public class CliqueNoFundo : MonoBehaviour, IPointerClickHandler
{
    public MassagemMinigame gerenciador;

    // Clicou no fundo, fora das bolinhas: avisa o minigame
    public void OnPointerClick(PointerEventData eventData)
    {
        gerenciador.ClicouFora();
    }
}
