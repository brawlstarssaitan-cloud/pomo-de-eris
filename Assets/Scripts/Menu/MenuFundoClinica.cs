using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

// Fundo do menu inicial: carrega a cena da clínica "por trás" do menu, só como cenário.
// Tira da clínica o que é de jogo (jogador, telas, avisos), deixando só o ambiente.
// Assim, quando a clínica mudar, o fundo do menu muda junto.
public class MenuFundoClinica : MonoBehaviour
{
    string cenaDaClinica = "Clinica";

    [HideInInspector] public bool carregou; // a CameraPasseio espera isso ficar true

    // Começa a carregar a cena da clínica junto com o menu (sem trocar de cena)
    void Start()
    {
        SceneManager.sceneLoaded += AoCarregarCena;
        SceneManager.LoadSceneAsync(cenaDaClinica, LoadSceneMode.Additive); // "Additive" = junto com o menu
    }

    // Para de escutar o carregamento de cenas quando o menu some
    void OnDestroy()
    {
        SceneManager.sceneLoaded -= AoCarregarCena;
    }

    // O Unity chama isto quando a clínica termina de carregar, antes dos scripts dela começarem
    void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        if (cena.name != cenaDaClinica)
            return;

        foreach (GameObject obj in cena.GetRootGameObjects())
        {
            bool ehJogador = obj.CompareTag("Player");                        // tem a câmera do jogo também
            bool temTela = obj.GetComponentInChildren<Canvas>(true) != null; // barra, avisos...
            bool ehEventSystem = obj.GetComponent<EventSystem>() != null;    // o menu já tem um
            bool ehMusica = obj.GetComponent<AudioSource>() != null;         // o menu já toca a música dele
            if (ehJogador || temTela || ehEventSystem || ehMusica)
                obj.SetActive(false);
        }

        // Sem jogador, os scripts de entrar nos minigames não têm o que fazer
        foreach (ZonaMinigame zona in FindObjectsByType<ZonaMinigame>())
            zona.enabled = false;

        carregou = true;
    }
}
