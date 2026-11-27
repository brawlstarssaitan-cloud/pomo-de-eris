using UnityEngine;
using UnityEngine.SceneManagement;

// Menu de pausa da clínica: ESC abre e fecha.
// Pausado, o tempo do jogo para (Time.timeScale = 0) e o mouse aparece para clicar nos botões.
// Botões: CONTINUAR, OPÇÕES (o mesmo cartão de opções do menu inicial) e SAIR (volta ao menu).
public class MenuPausa : MonoBehaviour
{
    public GameObject painel;         // fundo da pausa (com os botões e o cartão dentro)
    public GameObject botoes;         // CONTINUAR / OPÇÕES / SAIR
    public GameObject cartaoOpcoes;

    public static bool Pausado;       // os outros scripts olham isto (ex.: não abrir minigame pausado)

    // Começa sem pausa e com o painel escondido
    void Start()
    {
        Pausado = false;
        painel.SetActive(false);
    }

    // ESC: fecha as opções, ou continua, ou pausa (depende de onde o jogador está)
    void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape))
            return;

        if (cartaoOpcoes.activeSelf) FecharOpcoes();   // ESC nas opções: volta para os botões
        else if (Pausado) Continuar();
        else Pausar();
    }

    // Para o tempo do jogo, mostra o painel com os botões e solta o mouse
    public void Pausar()
    {
        Pausado = true;
        Time.timeScale = 0f;
        Sons.Tocar("Abrir");
        painel.SetActive(true);
        botoes.SetActive(true);
        cartaoOpcoes.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Botão CONTINUAR
    public void Continuar()
    {
        Pausado = false;
        Time.timeScale = 1f;
        painel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Botão OPÇÕES
    public void AbrirOpcoes()
    {
        botoes.SetActive(false);
        cartaoOpcoes.SetActive(true);
    }

    // Botão VOLTAR do cartão de opções
    public void FecharOpcoes()
    {
        cartaoOpcoes.SetActive(false);
        botoes.SetActive(true);
    }

    // Botão SAIR: volta ao menu e começa tudo do zero
    public void SairParaMenu()
    {
        Pausado = false;
        Time.timeScale = 1f;
        Procedimentos.Zerar();
        AprovacaoCliente.Zerar();
        SceneManager.LoadScene("Inicio");
    }
}
