using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Passa o estilo "cleancore" (ver EstiloClean) nas interfaces de todas as cenas do jogo.
// Menu: Ferramentas > Aplicar Estilo Clean.
// Não muda o layout (posições e tamanhos): só fontes e cores de textos, painéis, botões e fundos.
// Desenhos (rostos, unhas, amostras de cor, bolinhas...) não são mexidos.
// O minigame de corte é refeito pelo montador dele (Ferramentas > Montar Interface Corte).
public static class AplicarEstiloClean
{
    static readonly string[] Cenas =
    {
        "Assets/Scenes/Inicio.unity", "Assets/Scenes/Clinica.unity", "Assets/Scenes/Creditos.unity",
        "Assets/Scenes/Massagem.unity", "Assets/Scenes/Manicure.unity", "Assets/Scenes/Depilacao.unity",
        "Assets/Scenes/Bronzeamento.unity", "Assets/Scenes/Hidro.unity"
    };

    [MenuItem("Ferramentas/Aplicar Estilo Clean")]
    static void Menu()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        if (!EditorUtility.DisplayDialog("Estilo Clean",
                "Isto troca as fontes e as cores das interfaces de todas as cenas e salva as cenas.\nO layout não muda. Continuar?",
                "Continuar", "Cancelar"))
            return;
        Debug.Log(AplicarTudo());
    }

    public static string AplicarTudo()
    {
        GerarGradiente();
        GerarDegradeMenu();
        var relatorio = new System.Text.StringBuilder();
        foreach (string caminho in Cenas)
        {
            if (!File.Exists(caminho)) continue;
            var cena = EditorSceneManager.OpenScene(caminho, OpenSceneMode.Single);
            relatorio.AppendLine(caminho + ": " + AplicarNaCenaAberta());
            EditorSceneManager.MarkSceneDirty(cena);
            EditorSceneManager.SaveScene(cena);
        }
        relatorio.AppendLine(MontarCorte.Montar());
        return relatorio.ToString();
    }

    // ---------- Uma cena ----------
    public static string AplicarNaCenaAberta()
    {
        Sprite arredondado = CriarUI.Arredondado();
        Sprite cartao = EstiloClean.SpriteCartao();
        Sprite pilula = EstiloClean.SpritePilula();
        Sprite circulo = CriarUI.Circulo();

        var acentos = new HashSet<Image>();   // botões e etiquetas coloridas: texto branco em cima
        var veus = new HashSet<Image>();      // camadas de tela cheia por cima do jogo
        int imagens = 0, textos = 0;

        var raizes = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();
        var todasImagens = new List<Image>();
        var todosTextos = new List<TMP_Text>();
        foreach (GameObject r in raizes)
        {
            todasImagens.AddRange(r.GetComponentsInChildren<Image>(true));
            todosTextos.AddRange(r.GetComponentsInChildren<TMP_Text>(true));
        }

        // 1) Imagens
        foreach (Image img in todasImagens)
        {
            Undo.RecordObject(img, "Estilo Clean");
            string nome = img.gameObject.name;
            bool telaCheia = TelaCheia(img.rectTransform);

            if (img.sprite == arredondado || img.sprite == cartao || img.sprite == pilula)
            {
                imagens++;
                if (nome == "Sombra") { img.color = EstiloClean.Sombra; continue; }
                if (nome == "Base" && img.transform.parent != null && img.transform.parent.GetComponent<Button>() != null)
                {
                    Color b = CorDeBotao(img.color, true);
                    img.color = new Color(b.r, b.g, b.b, 0.35f);
                    continue;
                }
                if (img.GetComponent<Mask>() != null) { img.color = EstiloClean.Tubo; continue; }

                bool botao = img.GetComponent<Button>() != null || nome == "Face";
                bool etiquetaColorida = !botao && Saturacao(img.color) > 0.3f && img.color.a > 0.8f
                                        && img.rectTransform.rect.height <= 70f;   // só pílulas pequenas (cartões grandes viram vidro)
                if (botao || etiquetaColorida)
                {
                    // Botões que mudam de cor por script (ferramentas) ficam brancos
                    img.color = botao && Branco(img.color) ? Color.white : CorDeBotao(img.color, false);
                    if (!Branco(img.color)) acentos.Add(img);
                }
                else
                    img.color = DentroDeVeu(img, veus) || (img.color.a > 0.9f && Valor(img.color) < 0.6f)
                        ? EstiloClean.CartaoForte : EstiloClean.CorCartao;
            }
            else if (telaCheia && img.sprite != null && (img.sprite.name == "Background" || img.sprite.name == "UISprite"))
            {
                imagens++;
                img.sprite = null;                               // o sprite padrão do Unity é cinza com borda
                img.color = EstiloClean.FundoCena;               // painel de tela cheia (créditos)
            }
            else if (img.sprite == null && telaCheia)
            {
                if (nome.Contains("Preta")) continue;            // fade preto do menu
                imagens++;
                if (img.color.a >= 0.95f) img.color = EstiloClean.FundoCena;
                else { img.color = EstiloClean.Veu; veus.Add(img); }
            }
            else if (img.sprite != null && img.sprite.name == "Degrade")
            {
                continue;                                        // o degradê do menu continua escuro (pedido do grupo)
            }
            else if (img.sprite == circulo && Branco(img.color) && img.GetComponentInParent<Canvas>() != null && FundoDaImagem(img) != null)
            {
                // Bolinha branca (ex.: cor branca da manicure) em cima de painel branco: ganha um contorno leve
                imagens++;
                Outline contorno = img.GetComponent<Outline>() ?? Undo.AddComponent<Outline>(img.gameObject);
                contorno.effectColor = new Color(EstiloClean.Tinta.r, EstiloClean.Tinta.g, EstiloClean.Tinta.b, 0.3f);
                contorno.effectDistance = new Vector2(1.5f, -1.5f);
            }
            else if (img.sprite == circulo && nome.StartsWith("Borda"))
            {
                imagens++;
                img.color = EstiloClean.Azul;                    // aro em volta dos rostos
            }
            else if (img.sprite == null && Saturacao(img.color) > 0.2f && Matiz(img.color) > 0.72f && Matiz(img.color) < 0.9f && Valor(img.color) < 0.5f)
            {
                imagens++;
                img.color = EstiloClean.Tinta;                   // linhas e marcas roxo-escuras do estilo antigo
            }
        }

        // 2) Botões: cores dos estados (normal, mouse em cima, apertado) neutras, sem tingir de rosa/roxo
        foreach (GameObject r in raizes)
            foreach (Selectable sel in r.GetComponentsInChildren<Selectable>(true))
            {
                Undo.RecordObject(sel, "Estilo Clean");
                ColorBlock cb = sel.colors;
                cb.normalColor = Color.white;
                cb.highlightedColor = new Color(0.96f, 0.97f, 1f);
                cb.selectedColor = new Color(0.96f, 0.97f, 1f);
                cb.pressedColor = new Color(0.88f, 0.9f, 0.94f);
                cb.colorMultiplier = 1f;
                sel.colors = cb;
            }

        // 3) Textos
        foreach (TMP_Text t in todosTextos)
        {
            Undo.RecordObject(t, "Estilo Clean");
            textos++;
            bool eraBangers = t.font != null && t.font.name.Contains("Bangers");
            bool eraContorno = t.fontSharedMaterial != null && t.fontSharedMaterial.name.Contains("Contorno");

            if (eraBangers)
            {
                // A Bangers é estreita: a Quicksand ocupa mais espaço, então diminui um pouco
                t.fontSize *= 0.8f;
                if (t.enableAutoSizing) { t.fontSizeMax *= 0.8f; t.fontSizeMin *= 0.8f; }
            }
            t.font = t.fontSize >= 22f ? EstiloClean.Titulo() : EstiloClean.Corpo();
            if (t.fontSize >= 30f && t.text == t.text.ToUpperInvariant())
                t.characterSpacing = 3f;                          // títulos em caixa alta mais "respirados"

            Image fundo = FundoDoTexto(t);
            bool solto = fundo == null || veus.Contains(fundo);
            t.fontSharedMaterial = solto || (eraContorno && t.font == EstiloClean.Titulo() && fundo == null)
                ? EstiloClean.TituloComContorno() : t.font.material;

            if (fundo != null && acentos.Contains(fundo))
                t.color = Color.white;
            else if (Branco(t.color) || RoxoAntigo(t.color))
                t.color = t.fontSize < 18f ? EstiloClean.TintaSuave : EstiloClean.Tinta;
            else if (Luminancia(t.color) > 0.72f && (fundo == null || !acentos.Contains(fundo)))
                t.color = EstiloClean.TintaSuave;                 // cor clarinha demais para ler no branco
            // outras cores (verde de acerto, rosa de rodada...) continuam
            if (t.text.Contains("#9B3D8F"))
                t.text = t.text.Replace("#9B3D8F", "#5E8FC8");   // destaque roxo escrito no texto vira azul
            EditorUtility.SetDirty(t);
        }

        // Fundo das câmeras dos minigames (cor lisa atrás do jogo) também fica claro
        string cena = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
        if (cena != "Clinica" && cena != "Inicio")
            foreach (GameObject r in raizes)
                foreach (Camera c in r.GetComponentsInChildren<Camera>(true))
                    if (c.clearFlags == CameraClearFlags.SolidColor || c.clearFlags == CameraClearFlags.Skybox)
                    {
                        Undo.RecordObject(c, "Estilo Clean");
                        c.clearFlags = CameraClearFlags.SolidColor;
                        c.backgroundColor = EstiloClean.FundoCena;
                    }

        return imagens + " imagens e " + textos + " textos";
    }

    // ---------- Ajudantes ----------

    // Fundo (degradê) da massagem e das telas de introdução: branco com azul e rosa bem clarinhos
    static void GerarGradiente()
    {
        Color topo = new Color(0.84f, 0.91f, 0.98f);
        Color meio = new Color(0.95f, 0.97f, 0.99f);
        Color baixo = new Color(0.99f, 0.93f, 0.95f);
        Desenho.SalvarSprite(CriarUI.Pasta + "/Gradiente.png", 4, 256, p =>
        {
            float t = p.y / 256f;
            return t < 0.5f ? Color.Lerp(baixo, meio, t * 2f) : Color.Lerp(meio, topo, (t - 0.5f) * 2f);
        }, default, true);
    }

    // Degradê do menu (deixa os botões legíveis em cima da clínica): branco-azulado que some para a direita.
    // O original (roxo escuro) continua em Assets/Sprites/Menu/Degrade.png.
    static Sprite GerarDegradeMenu()
    {
        Color cor = new Color(0.95f, 0.97f, 0.99f);
        return Desenho.SalvarSprite("Assets/Sprites/Menu/Degrade Clean.png", 256, 4, p =>
        {
            float t = p.x / 256f;
            return new Color(cor.r, cor.g, cor.b, Mathf.Lerp(0.92f, 0f, Mathf.SmoothStep(0f, 0.8f, t)));
        });
    }

    static bool TelaCheia(RectTransform rt)
    {
        return rt.anchorMin == Vector2.zero && rt.anchorMax == Vector2.one;
    }

    // A imagem mais próxima "atrás" do texto (um pai com cor visível)
    static Image FundoDoTexto(TMP_Text t)
    {
        Transform p = t.transform.parent;
        while (p != null)
        {
            Image img = p.GetComponent<Image>();
            if (img != null && img.enabled && img.color.a > 0.25f)
                return img;
            p = p.parent;
        }
        return null;
    }

    static Image FundoDaImagem(Image img)
    {
        for (Transform p = img.transform.parent; p != null; p = p.parent)
        {
            Image i = p.GetComponent<Image>();
            if (i != null && i.enabled && i.color.a > 0.25f) return i;
        }
        return null;
    }

    static float Luminancia(Color c) { return 0.3f * c.r + 0.59f * c.g + 0.11f * c.b; }

    static bool DentroDeVeu(Image img, HashSet<Image> veus)
    {
        for (Transform p = img.transform.parent; p != null; p = p.parent)
        {
            Image i = p.GetComponent<Image>();
            if (i != null && veus.Contains(i)) return true;
        }
        return false;
    }

    // Cores quentes (rosa, vermelho, amarelo) viram rosa clean; o resto vira azul
    static Color CorDeBotao(Color antiga, bool escura)
    {
        float h = Matiz(antiga);
        bool quente = Saturacao(antiga) > 0.15f && (h < 0.12f || h > 0.88f);
        if (quente) return escura ? EstiloClean.RosaEscuro : EstiloClean.Rosa;
        return escura ? EstiloClean.AzulEscuro : EstiloClean.Azul;
    }

    static bool Branco(Color c) { return c.r > 0.85f && c.g > 0.85f && c.b > 0.85f; }
    static bool RoxoAntigo(Color c) { float h = Matiz(c); return h > 0.7f && h < 0.92f && Valor(c) < 0.6f; }
    static float Matiz(Color c) { Color.RGBToHSV(c, out float h, out _, out _); return h; }
    static float Saturacao(Color c) { Color.RGBToHSV(c, out _, out float s, out _); return s; }
    static float Valor(Color c) { Color.RGBToHSV(c, out _, out _, out float v); return v; }
}
