using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class ControladorAudio : MonoBehaviour
{
    [SerializeField] private AudioMixer mixer;
    [SerializeField] private TMP_Text musicaTexto;
    [SerializeField] private TMP_Text efeitosTexto;
    [SerializeField] private Slider sliderMusica;
    [SerializeField] private Slider sliderEfeitos;

    // Carrega os volumes salvos (75% se nunca foi mudado) e aplica no mixer
    void Start()
    {
        // Carrega automaticamente o valor o volume da música, com o valor padrão sendo 0,75
        float valorMusica = PlayerPrefs.GetFloat("VolumeMusica", 0.75f);
        sliderMusica.value = valorMusica;
        DefinirVolumeMusica(valorMusica);

        // Carrega automaticamente o valor o volume dos efeitos sonoros, com o valor padrão sendo 0,75
        float valorEfeitos = PlayerPrefs.GetFloat("VolumeEfeitos", 0.75f);
        sliderEfeitos.value = valorEfeitos;
        DefinirVolumeEfeitos(valorEfeitos);
    }

    // Slider da música: converte o volume para decibéis, aplica no mixer e salva
    public void DefinirVolumeMusica(float volume)
    {
        float dB = Mathf.Log10(volume) * 20; // dB -> Decibel(is)
        musicaTexto.text = (volume * 100).ToString() + "%";
        mixer.SetFloat("VolMusica", dB);
        PlayerPrefs.SetFloat("VolumeMusica", volume);
    }
    // Slider dos efeitos: converte o volume para decibéis, aplica no mixer e salva
    public void DefinirVolumeEfeitos(float volume)
    {
        float dB = Mathf.Log10(volume) * 20;
        efeitosTexto.text = (volume * 100).ToString() + "%";
        mixer.SetFloat("VolEfeitos", dB);
        PlayerPrefs.SetFloat("VolumeEfeitos", volume);
    }
}
