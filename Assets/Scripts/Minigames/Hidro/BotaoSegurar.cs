using UnityEngine;
using UnityEngine.EventSystems;

// Coloque num botão que funciona "enquanto estiver apertado" (ex.: DESPEJAR do Hidro).
// O minigame olha o 'segurando' a cada frame.
public class BotaoSegurar : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    public float tamanhoApertado = 0.94f;

    public bool segurando { get; private set; }

    // O botão encolhe um pouco enquanto está apertado e volta quando solta
    void Update()
    {
        float alvo = segurando ? tamanhoApertado : 1f;
        transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * alvo, Time.deltaTime * 15f);
    }

    // O Unity avisa quando aperta, solta ou tira o mouse do botão (e quando o botão some)
    public void OnPointerDown(PointerEventData eventData) { segurando = true; }
    public void OnPointerUp(PointerEventData eventData) { segurando = false; }
    public void OnPointerExit(PointerEventData eventData) { segurando = false; }
    void OnDisable() { segurando = false; }
}
