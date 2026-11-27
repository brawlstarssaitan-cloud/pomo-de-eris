using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Fica no cartão de OPÇÕES (o do menu inicial e o da pausa dentro do jogo).
// Mostra o que está salvo e salva quando o jogador mexe (quem guarda é o script Opcoes).
public class PainelOpcoes : MonoBehaviour
{
    public Slider sliderMusica;
    public TMP_Text valorMusica;          // "70%"
    public Slider sliderEfeitos;
    public TMP_Text valorEfeitos;
    public Slider sliderSensibilidade;
    public TMP_Text valorSensibilidade;
    public Toggle toggleDicas;

    // Coloca nos controles o que está salvo e liga cada controle à função que salva a mudança
    void Start()
    {
        sliderMusica.value = Opcoes.VolumeMusica;
        sliderEfeitos.value = Opcoes.VolumeEfeitos;
        sliderSensibilidade.value = Opcoes.SensibilidadeMouse;
        toggleDicas.isOn = Opcoes.MostrarDicas;

        sliderMusica.onValueChanged.AddListener(MudarMusica);
        sliderEfeitos.onValueChanged.AddListener(MudarEfeitos);
        sliderSensibilidade.onValueChanged.AddListener(MudarSensibilidade);
        toggleDicas.onValueChanged.AddListener(MudarDicas);
        AtualizarTextos();
    }

    // Cada controle salva o valor novo nas opções (e atualiza a porcentagem na tela)
    void MudarMusica(float valor) { Opcoes.VolumeMusica = valor; AtualizarTextos(); }
    void MudarSensibilidade(float valor) { Opcoes.SensibilidadeMouse = valor; AtualizarTextos(); }
    void MudarDicas(bool ligado) { Opcoes.MostrarDicas = ligado; }

    // Efeitos: toca um "plim" para o jogador ouvir o volume novo
    void MudarEfeitos(float valor)
    {
        Opcoes.VolumeEfeitos = valor;
        AtualizarTextos();
        Sons.Tocar("Clique");
    }

    // Escreve a porcentagem do lado de cada slider
    void AtualizarTextos()
    {
        valorMusica.text = Mathf.RoundToInt(sliderMusica.value * 100f) + "%";
        valorEfeitos.text = Mathf.RoundToInt(sliderEfeitos.value * 100f) + "%";
        valorSensibilidade.text = Mathf.RoundToInt(sliderSensibilidade.value * 100f) + "%";
    }
}
