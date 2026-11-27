using UnityEngine;

public class ControladorSensibilidadeMouse : MonoBehaviour
{
    public float sensibilidade = 2.0f;
    
    // Gira o objeto com o mouse, multiplicado pela sensibilidade
    void Update()
    {
        float mouseX = Input.GetAxis("Mouse X") * sensibilidade;
        float mouseY = Input.GetAxis("Mouse Y") * sensibilidade;

        transform.Rotate(Vector3.up, mouseX);
        transform.Rotate(Vector3.left, mouseY);
    }
}
