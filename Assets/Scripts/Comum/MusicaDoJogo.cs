using UnityEngine;

// Fica no objeto "Musica" de cada cena (junto com o Audio Source).
// Deixa o volume da música igual ao que o jogador escolheu nas opções do menu.
[RequireComponent(typeof(AudioSource))]
public class MusicaDoJogo : MonoBehaviour
{
    public float volumeBase = 0.4f;   // volume com a opção de música em 100%

    AudioSource som;

    // Pega o Audio Source e já coloca o volume escolhido nas opções
    void Awake()
    {
        som = GetComponent<AudioSource>();
        som.volume = volumeBase * Opcoes.VolumeMusica;
    }

    // Atualiza sempre: se o jogador mexer no volume no menu, muda na hora
    void Update()
    {
        som.volume = volumeBase * Opcoes.VolumeMusica;
    }
}
