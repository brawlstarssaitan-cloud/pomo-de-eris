using UnityEngine;

// Cores e contas de animação usadas pelos scripts do jogo (massagem, diálogo, barra...).
public static class EstiloJogo
{
    public static readonly Color CorTexto = new Color(0.24f, 0.30f, 0.38f);   // cinza-azulado (estilo clean)
    public static readonly Color CorAcerto = new Color(0.30f, 0.72f, 0.55f); // verde menta
    public static readonly Color CorAlerta = new Color(0.93f, 0.66f, 0.25f); // amarelo manteiga
    public static readonly Color CorErro = new Color(0.90f, 0.40f, 0.47f); // coral

    // Efeito "pop": t vai de 0 a 1 e o resultado vai de 0 a 1,
    // passando um pouquinho de 1 no meio do caminho (dá um "quique")
    public static float Pop(float t)
    {
        t = Mathf.Clamp01(t) - 1f;
        return 1f + 2.70158f * t * t * t + 1.70158f * t * t;
    }

    // Cor do tempo: verde (cheio) -> amarelo (metade) -> vermelho (acabando).
    // restante vai de 1 (tempo cheio) a 0 (acabou).
    public static Color CorDoTempo(float restante)
    {
        if (restante > 0.5f)
            return Color.Lerp(CorAlerta, CorAcerto, (restante - 0.5f) * 2f);
        return Color.Lerp(CorErro, CorAlerta, restante * 2f);
    }
}
