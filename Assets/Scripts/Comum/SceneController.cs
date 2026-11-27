using UnityEngine;
using UnityEngine.SceneManagement;

// Usado pelos botões que só trocam de cena (Jogar, Créditos, Voltar).
// No OnClick do botão: escolha SceneController > TrocarCena e escreva o nome da cena.
public class SceneController : MonoBehaviour
{
    // Abre a cena com o nome escrito no OnClick do botão
    public void TrocarCena(string nome)
    {
        SceneManager.LoadScene(nome);
    }
}
