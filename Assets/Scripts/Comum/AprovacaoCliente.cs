using UnityEngine;

// Guarda a aprovação da cliente (0 a 100) enquanto o jogo troca de cena.
// Por ser "static", o valor não some quando a cena muda.
// Os minigames chamam Mudar(+10) ou Mudar(-10); a barra na cena principal mostra o valor.
public static class AprovacaoCliente
{
    public static int Valor = -1;        // -1 = o jogo ainda não começou (a barra coloca o valor inicial)
    public static int UltimaMudanca = 0; // a barra anima essa mudança (+10 / -10) e depois zera

    // Soma (ou tira) da aprovação, sem passar de 0 a 100, e guarda a mudança para a barra animar
    public static void Mudar(int quanto)
    {
        if (Valor < 0)
            Valor = 50;

        int antes = Valor;
        Valor = Mathf.Clamp(Valor + quanto, 0, 100);
        UltimaMudanca += Valor - antes;
    }

    // Zera tudo ao apertar Play no Unity (e quando o jogador volta ao menu no final)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Zerar()
    {
        Valor = -1;
        UltimaMudanca = 0;
    }
}
