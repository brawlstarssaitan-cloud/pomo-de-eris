using UnityEngine;
using UnityEngine.EventSystems;

// Coloque num botão: ele cresce um pouquinho quando o mouse passa por cima.
public class BotaoAnimado : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public float tamanhoComMouse = 1.08f;

    bool mouseEmCima;

    // Cresce o botão aos poucos quando o mouse está em cima e volta ao normal quando sai
    void Update()
    {
        float alvo = mouseEmCima ? tamanhoComMouse : 1f;
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * alvo, Time.deltaTime * 12f);
    }

    // O Unity avisa quando o mouse entra e quando sai de cima do botão
    public void OnPointerEnter(PointerEventData eventData) { mouseEmCima = true; }
    public void OnPointerExit(PointerEventData eventData) { mouseEmCima = false; }
}
