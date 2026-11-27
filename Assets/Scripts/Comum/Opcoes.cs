using UnityEngine;

// As opções do menu e da pausa (volume da música, volume dos efeitos, sensibilidade do mouse, dicas).
// Ficam guardadas no PlayerPrefs: continuam salvas mesmo depois de fechar o jogo.
// O menu muda os valores; a música, a câmera e a tela da Mab leem daqui.
public static class Opcoes
{
    public static float VolumeMusica
    {
        get { return PlayerPrefs.GetFloat("VolumeMusica", 0.7f); }
        set { PlayerPrefs.SetFloat("VolumeMusica", value); }
    }

    public static float VolumeEfeitos
    {
        get { return PlayerPrefs.GetFloat("VolumeEfeitos", 0.8f); }
        set { PlayerPrefs.SetFloat("VolumeEfeitos", value); }
    }

    // 0 = bem devagar, 0.5 = normal, 1 = bem rápido
    public static float SensibilidadeMouse
    {
        get { return PlayerPrefs.GetFloat("SensibilidadeMouse", 0.5f); }
        set { PlayerPrefs.SetFloat("SensibilidadeMouse", value); }
    }

    // Mostrar a tela da Mab (explicação) antes de cada minigame
    public static bool MostrarDicas
    {
        get { return PlayerPrefs.GetInt("MostrarDicas", 1) == 1; }
        set { PlayerPrefs.SetInt("MostrarDicas", value ? 1 : 0); }
    }
}
