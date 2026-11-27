using UnityEngine;

// Fica na câmera do jogador: o mouse gira a câmera para cima/baixo e o jogador para os lados.
// Também esconde e trava o mouse no meio da tela.
public class MouseLook : MonoBehaviour
{
    public float sensibilidade = 150f;
    public Transform jogador;

    float rotacaoVertical;

    // Esconde e trava o mouse no meio da tela
    void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Gira a câmera para cima/baixo e o jogador para os lados com o mouse
    void Update()
    {
        // A opção do menu vai de 0 a 1: 0,5 = normal (x1), 0 = metade, 1 = uma vez e meia mais rápido
        float velocidade = sensibilidade * Mathf.Lerp(0.5f, 1.5f, Opcoes.SensibilidadeMouse);
        float mouseX = Input.GetAxis("Mouse X") * velocidade * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * velocidade * Time.deltaTime;

        // Olhar para cima e para baixo, sem passar de 80 graus (senão a câmera "vira de ponta-cabeça")
        rotacaoVertical = Mathf.Clamp(rotacaoVertical - mouseY, -80f, 80f);
        transform.localRotation = Quaternion.Euler(rotacaoVertical, 0f, 0f);

        jogador.Rotate(Vector3.up * mouseX);
    }
}
