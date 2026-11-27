using System.IO;
using UnityEditor;
using UnityEngine;

// Ferramentas para desenhar imagens simples por código (retrato da cliente, carinhas,
// papel de parede...) e salvar como arquivo PNG no projeto.
//
// Como funciona o desenho: para cada pixel, cada forma diz a que "distância" o pixel
// está dela. Negativo = o pixel está dentro da forma. Positivo = está fora.
// Pintar() usa essa distância para pintar a forma com a borda suave.
public static class Desenho
{
    // ---------- Formas ----------

    // Distância até a borda de uma elipse (negativa = dentro)
    public static float Elipse(Vector2 pixel, Vector2 centro, Vector2 raio)
    {
        Vector2 q = new Vector2((pixel.x - centro.x) / raio.x, (pixel.y - centro.y) / raio.y);
        return (q.magnitude - 1f) * Mathf.Min(raio.x, raio.y);
    }

    // Retângulo com cantos arredondados
    public static float Retangulo(Vector2 pixel, Vector2 centro, Vector2 metadeDoTamanho, float raioCanto)
    {
        Vector2 d = new Vector2(Mathf.Abs(pixel.x - centro.x), Mathf.Abs(pixel.y - centro.y))
                  - metadeDoTamanho + Vector2.one * raioCanto;
        Vector2 fora = new Vector2(Mathf.Max(d.x, 0f), Mathf.Max(d.y, 0f));
        return fora.magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0f) - raioCanto;
    }

    // Meio círculo (uma linha curva): a metade de cima (olho fechado, boca triste)
    // ou a de baixo (sorriso)
    public static float Arco(Vector2 pixel, Vector2 centro, float raio, float espessura, bool metadeDeCima)
    {
        float anel = Mathf.Abs(Vector2.Distance(pixel, centro) - raio) - espessura;
        float corte = metadeDeCima ? centro.y - pixel.y : pixel.y - (centro.y - 6f);
        return Mathf.Max(anel, corte);
    }

    // Gira o pixel em volta de um centro (para desenhar formas inclinadas)
    public static Vector2 Girar(Vector2 pixel, Vector2 centro, float graus)
    {
        float r = graus * Mathf.Deg2Rad;
        Vector2 d = pixel - centro;
        return centro + new Vector2(d.x * Mathf.Cos(r) - d.y * Mathf.Sin(r),
                                    d.x * Mathf.Sin(r) + d.y * Mathf.Cos(r));
    }

    // Número "aleatório" entre 0 e 1 que é sempre o mesmo para os mesmos a e b
    public static float Ruido(int a, int b)
    {
        float s = Mathf.Sin(a * 12.9898f + b * 78.233f) * 43758.5453f;
        return s - Mathf.Floor(s);
    }

    // Pinta a cor por cima do que já tem no pixel, se o pixel estiver dentro da forma
    // (com meio pixel de borda suave para não ficar serrilhado)
    public static void Pintar(ref Color pixel, Color cor, float distancia)
    {
        float a = Mathf.Clamp01(0.5f - distancia) * cor.a;
        if (a <= 0f)
            return;

        float alfa = a + pixel.a * (1f - a);
        Color rgb = (cor * a + pixel * pixel.a * (1f - a)) / alfa;
        pixel = new Color(rgb.r, rgb.g, rgb.b, alfa);
    }

    // ---------- Salvar ----------

    // "corDoPixel" é a função que diz a cor de cada pixel (x, y) da imagem.
    // Só desenha se o arquivo ainda não existir (para não apagar uma arte que o grupo
    // tenha colocado no lugar), a não ser que peça para sobrescrever.
    static bool GerarPng(string caminho, int largura, int altura, System.Func<Vector2, Color> corDoPixel,
                         bool sobrescrever)
    {
        if (File.Exists(caminho) && !sobrescrever)
            return false;

        Directory.CreateDirectory(Path.GetDirectoryName(caminho));

        Texture2D tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
        for (int y = 0; y < altura; y++)
            for (int x = 0; x < largura; x++)
                tex.SetPixel(x, y, corDoPixel(new Vector2(x + 0.5f, y + 0.5f)));

        File.WriteAllBytes(caminho, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(caminho, ImportAssetOptions.ForceUpdate);
        return true;
    }

    // Textura que repete (para materiais 3D, ex.: madeira do banco do bronzeamento)
    public static Texture2D SalvarTextura(string caminho, int largura, int altura, System.Func<Vector2, Color> corDoPixel,
                                          bool sobrescrever = false)
    {
        if (GerarPng(caminho, largura, altura, corDoPixel, sobrescrever))
        {
            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(caminho);
            imp.wrapMode = TextureWrapMode.Repeat;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(caminho);
    }

    // Imagem para a interface (Image do Canvas).
    // "borda" é usada nas imagens arredondadas (Image Type = Sliced).
    public static Sprite SalvarSprite(string caminho, int largura, int altura, System.Func<Vector2, Color> corDoPixel,
                                      Vector4 borda = default, bool sobrescrever = false)
    {
        if (GerarPng(caminho, largura, altura, corDoPixel, sobrescrever))
        {
            TextureImporter imp = (TextureImporter)AssetImporter.GetAtPath(caminho);
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spriteBorder = borda;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.Uncompressed;

            TextureImporterSettings ajustes = new TextureImporterSettings();
            imp.ReadTextureSettings(ajustes);
            ajustes.spriteMeshType = SpriteMeshType.FullRect;
            imp.SetTextureSettings(ajustes);

            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(caminho);
    }
}
