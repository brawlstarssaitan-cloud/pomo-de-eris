using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Troca o minigame do carrinho "cadeira" na Clínica para o Bronzeamento
// e dá a ele uma textura de madeira cor de caramelo (combina com o tema do bronze).
public static class MontarBancoBronzeamento
{
    const string CaminhoTextura = "Assets/Clinica/Texturas/Madeira Caramelo.png";
    const string CaminhoMaterial = "Assets/Clinica/Materiais/Madeira Caramelo.mat";

    [MenuItem("Ferramentas/Banco do Bronzeamento")]
    public static void Montar()
    {
        GameObject banco = GameObject.Find("cadeira");
        if (banco == null) { Debug.LogWarning("Abra a cena Clinica: objeto 'cadeira' não encontrado."); return; }

        // 1) Zona: agora abre o Bronzeamento
        ZonaMinigame zona = banco.GetComponent<ZonaMinigame>();
        Undo.RecordObject(zona, "Banco do Bronzeamento");
        zona.cenaDoMinigame = "Bronzeamento";
        zona.procedimento = 4;
        EditorUtility.SetDirty(zona);

        // 2) Textura e material
        Texture2D textura = Desenho.SalvarTextura(CaminhoTextura, 256, 256, MadeiraCaramelo);
        Material material = AssetDatabase.LoadAssetAtPath<Material>(CaminhoMaterial);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, CaminhoMaterial);
        }
        material.SetTexture("_BaseMap", textura);
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", 0.35f);
        material.SetFloat("_Metallic", 0f);
        material.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
        EditorUtility.SetDirty(material);
        AssetDatabase.SaveAssets();

        foreach (MeshRenderer parte in banco.GetComponentsInChildren<MeshRenderer>())
        {
            Undo.RecordObject(parte, "Banco do Bronzeamento");
            Material[] lista = parte.sharedMaterials;
            for (int i = 0; i < lista.Length; i++) lista[i] = material;
            parte.sharedMaterials = lista;
        }

        EditorSceneManager.MarkSceneDirty(banco.scene);
        Debug.Log("Banco do Bronzeamento pronto.");
    }

    // Madeira (256 x 256, repete sem emenda): veios ondulados no sentido vertical
    static Color MadeiraCaramelo(Vector2 p)
    {
        const float dois_pi = Mathf.PI * 2f;
        float u = p.x / 256f, v = p.y / 256f;

        // Todas as frequências são números inteiros, então a imagem repete sem emenda
        float onda = Mathf.Sin(dois_pi * v * 2f) * 0.35f + Mathf.Sin(dois_pi * (v * 3f + u)) * 0.15f;
        float veio = Mathf.Sin(dois_pi * (u * 7f + onda));
        float veioFino = Mathf.Sin(dois_pi * (u * 23f + onda * 1.5f));

        // Fiapos: cada coluna de 4 pixels com um tom um pouco diferente
        float fiapo = Desenho.Ruido(Mathf.FloorToInt(p.x / 4f), 11) - 0.5f;

        float tom = 1f + veio * 0.06f + veioFino * 0.025f + fiapo * 0.05f;
        if (veio > 0.92f) tom -= 0.08f; // linha escura do anel

        Color madeira = new Color(0.90f, 0.70f, 0.50f) * tom;
        madeira.a = 1f;
        return madeira;
    }
}
