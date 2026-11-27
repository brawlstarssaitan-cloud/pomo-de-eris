using System.Collections.Generic;
using UnityEngine;

// Guarda quais procedimentos o jogador já concluiu enquanto o jogo troca de cena.
// Por ser "static", não some quando a cena muda (igual ao AprovacaoCliente).
// Cada minigame chama Procedimentos.Atualizar(...) quando termina (pelo Terminar do MinigameBase);
// a lista da clínica e as zonas dos minigames leem daqui.
public static class Procedimentos
{
    public static List<int> listaAprovacao = new List<int>()
    {0, 0, 0, 0, 0, 0, 0}; // Massagem = 0, Manicure = 1; Depilacao = 2; Corte = 3; Bronzeamento = 4; Hidro = 5; Micropigmentacao = 6;

    public static bool[] concluidos = new bool[7];
    public static int ultimo = -1; // o último procedimento feito (a Lana comenta sobre ele)

    // Marca o procedimento como feito e guarda quanto a aprovação mudou nele
    public static void Atualizar(int minigame, int aprovacao)
    {
        // Registra a conclusão e a pontuação do minigame
        concluidos[minigame] = true;
        listaAprovacao[minigame] = aprovacao;
        ultimo = minigame;
    }

    // Zera tudo ao apertar Play no Unity (e quando o jogador volta ao menu no final)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Zerar()
    {
        concluidos = new bool[7];
        ultimo = -1;
        listaAprovacao = new List<int>() { 0, 0, 0, 0, 0, 0, 0 };
    }
}
