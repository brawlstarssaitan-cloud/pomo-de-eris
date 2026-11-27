using UnityEngine;

// Toca os efeitos sonoros do jogo. É só chamar, de qualquer script: Sons.Tocar("Acerto");
// Os sons ficam em Assets/Resources/Sons (Clique, Acerto, Erro, Vitoria, Derrota, Abrir).
// O volume segue a opção EFEITOS SONOROS do menu.
public static class Sons
{
    static AudioSource fonte;

    // Toca um efeito sonoro pelo nome (arquivo em Resources/Sons), no volume das opções
    public static void Tocar(string nome)
    {
        // Um "tocador" só para o jogo todo; ele não some quando a cena muda,
        // assim o som não corta no meio quando o jogador troca de tela
        if (fonte == null)
        {
            GameObject obj = new GameObject("Efeitos Sonoros");
            Object.DontDestroyOnLoad(obj);
            fonte = obj.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fonte.spatialBlend = 0f;   // 2D: o mesmo volume em qualquer lugar
        }

        AudioClip som = Resources.Load<AudioClip>("Sons/" + nome);
        if (som != null)
            fonte.PlayOneShot(som, Opcoes.VolumeEfeitos);
    }
}
