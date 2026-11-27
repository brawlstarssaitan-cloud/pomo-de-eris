using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Caixa de ferramentas dos montadores: cria e posiciona objetos de interface.
// Só é usada no editor, para montar as cenas. Os scripts do jogo não usam este arquivo.
// (As cores, fontes e o visual dos cartões e botões ficam no EstiloClean.)
public static class CriarUI
{
    public const string Pasta = "Assets/Resources/Massagem";

    // Retângulo arredondado (usado com Image Type = Sliced)
    public static Sprite Arredondado()
    {
        return AssetDatabase.LoadAssetAtPath<Sprite>(Pasta + "/Arredondado.png");
    }

    // Círculo branco liso (128 x 128). Se o arquivo ainda não existir, ele é desenhado por código.
    public static Sprite Circulo()
    {
        return Desenho.SalvarSprite(Pasta + "/Circulo.png", 128, 128, p =>
            new Color(1f, 1f, 1f, Mathf.Clamp01((1f - Vector2.Distance(p, new Vector2(64f, 64f)) / 64f) * 64f)));
    }

    // ---------- Criar objetos de interface ----------

    // Cria um objeto de interface vazio (com RectTransform) dentro do pai
    public static RectTransform Objeto(Transform pai, string nome)
    {
        GameObject obj = new GameObject(nome, typeof(RectTransform));
        obj.layer = 5; // camada UI
        obj.transform.SetParent(pai, false);
        return (RectTransform)obj.transform;
    }

    // Cria uma imagem de interface com o sprite e a cor pedidos
    public static Image Imagem(Transform pai, string nome, Sprite sprite, Color cor)
    {
        Image img = Objeto(pai, nome).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = cor;
        img.raycastTarget = false;
        return img;
    }

    // Canvas que ocupa a tela toda e acompanha o tamanho dela (base 1280x720)
    public static Transform Canvas(string nome, int ordem)
    {
        RectTransform rt = Objeto(null, nome);
        Canvas canvas = rt.gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ordem;
        CanvasScaler scaler = rt.gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        rt.gameObject.AddComponent<GraphicRaycaster>();
        return rt;
    }

    // ---------- Posicionar ----------

    // Ocupa o pai inteiro, menos uma margem em cada lado
    public static void Esticar(RectTransform rt, float margem = 0f)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(margem, margem);
        rt.offsetMax = new Vector2(-margem, -margem);
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    // Prende num ponto do pai. Ex.: ancora (0, 1) = canto de cima à esquerda.
    public static void Ancorar(RectTransform rt, Vector2 ancora, Vector2 posicao, Vector2 tamanho)
    {
        rt.anchorMin = ancora;
        rt.anchorMax = ancora;
        rt.pivot = ancora;
        rt.anchoredPosition = posicao;
        rt.sizeDelta = tamanho;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
    }

    // ---------- Cena ----------

    // true = não pergunta (usado quando os menus são rodados por automação, sem ninguém para clicar)
    public static bool naoPerguntar;

    // Pergunta antes de refazer algo na cena (as edições feitas à mão nessa parte se perdem)
    public static bool Confirmar(string oQueVaiRefazer)
    {
        if (naoPerguntar)
            return true;
        return EditorUtility.DisplayDialog("Montar na cena",
            "Isto vai refazer " + oQueVaiRefazer + " e salvar a cena.\n\n" +
            "O que vocês editaram à mão nessa parte vai ser substituído. Continuar?",
            "Continuar", "Cancelar");
    }

    // Apaga o filho com esse nome (se existir)
    public static void ApagarFilho(Transform pai, string nome)
    {
        Transform filho = pai.Find(nome);
        if (filho != null)
            Object.DestroyImmediate(filho.gameObject);
    }

    // Apaga todos os filhos do objeto
    public static void ApagarFilhos(Transform pai)
    {
        foreach (Transform filho in pai.Cast<Transform>().ToArray())
            Object.DestroyImmediate(filho.gameObject);
    }

    // Tira todas as funções ligadas no OnClick (para ligar as novas)
    public static void LimparCliques(UnityEventBase evento)
    {
        for (int i = evento.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(evento, i);
    }
}
