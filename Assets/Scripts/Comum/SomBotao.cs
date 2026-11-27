using UnityEngine;
using UnityEngine.UI;

// Fica nos botões: toca o som de clique quando o botão é apertado.
[RequireComponent(typeof(Button))]
public class SomBotao : MonoBehaviour
{
    // Liga o som de clique ao OnClick do botão
    void Awake()
    {
        GetComponent<Button>().onClick.AddListener(TocarClique);
    }

    // Toca o som de clique
    void TocarClique()
    {
        Sons.Tocar("Clique");
    }
}
