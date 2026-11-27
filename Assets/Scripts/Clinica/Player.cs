using UnityEngine;

// Anda com W/A/S/D (ou as setas) para onde a câmera está olhando, com gravidade.
// Se tiver um Animator, manda a velocidade para ele (parâmetro "Velocidade").
[RequireComponent(typeof(CharacterController))]
public class Jogador : MonoBehaviour
{
    public float velocidade = 4f;
    public float gravidade = -20f;

    public Transform cameraTransform;
    public Animator animator;

    CharacterController controller;
    float velocidadeVertical;

    // Pega o CharacterController e a câmera (se não foi escolhida no Inspector)
    void Awake()
    {
        controller = GetComponent<CharacterController>();
        if (cameraTransform == null)
            cameraTransform = Camera.main.transform;
    }

    // Todo quadro: move o jogador
    void Update()
    {
        Mover();
    }
    // Anda na direção da câmera com W/A/S/D, aplica a gravidade e avisa o Animator
    void Mover()
    {
        // Frente e direita da câmera, mas "deitadas" no chão
        Vector3 frente = cameraTransform.forward;
        Vector3 direita = cameraTransform.right;
        frente.y = 0f;
        direita.y = 0f;

        Vector3 direcao = (frente.normalized * Input.GetAxisRaw("Vertical") +
                           direita.normalized * Input.GetAxisRaw("Horizontal")).normalized;

        // Gravidade: no chão fica só um pouquinho para baixo, no ar vai acelerando
        if (controller.isGrounded && velocidadeVertical < 0f)
            velocidadeVertical = -2f;
        velocidadeVertical += gravidade * Time.deltaTime;

        Vector3 movimento = direcao * velocidade;
        movimento.y = velocidadeVertical;
        controller.Move(movimento * Time.deltaTime);

        if (animator != null)
            animator.SetFloat("Velocidade", direcao.magnitude);
    }
}