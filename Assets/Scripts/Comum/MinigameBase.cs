using UnityEngine;
using UnityEngine.SceneManagement;

// O que todos os minigames têm em comum. Cada minigame "herda" desta classe
// (ex.: "public class ManicureMinigame : MinigameBase") e ganha estas funções:
//  - mostrar o mouse no começo;
//  - escrever o tempo ("Tempo: 12");
//  - no fim: riscar o procedimento na lista, mudar a aprovação e tocar o som;
//  - o botão SAIR (volta para a clínica).
public abstract class MinigameBase : MonoBehaviour
{
    // A clínica esconde e trava o mouse (para a câmera); nos minigames ele precisa aparecer
    public static void MostrarMouse()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // "Tempo: 12" (nunca mostra número negativo)
    protected static string TextoTempo(float segundos)
    {
        return "Tempo: " + Mathf.Max(0, Mathf.CeilToInt(segundos));
    }

    // Risca o procedimento na lista e muda a aprovação (+10 ou -10).
    // A cliente começa em 50: com 6 procedimentos, cada um conta (6 acertos = 100, 6 erros = 0).
    // O jogador não vê esse número na tela final.
    protected void Terminar(int procedimento, bool venceu)
    {
        int aprovacao = venceu ? 10 : -10;
        Sons.Tocar(venceu ? "Vitoria" : "Derrota");
        Procedimentos.Atualizar(procedimento, aprovacao);
        AprovacaoCliente.Mudar(aprovacao);
    }

    // Chamado pelo botão SAIR (e pelos minigames que voltam sozinhos)
    public void Sair()
    {
        SceneManager.LoadScene("Clinica");
    }
}
