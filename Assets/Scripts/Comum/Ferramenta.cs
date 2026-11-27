using UnityEngine;

// A ferramenta que segue o mouse nos minigames 3D (espátula de cera, aerógrafo...).
// Se o minigame tiver um modelo 3D (prefab), usa ele; se não, usa uma esfera colorida.
// Não é um componente: o minigame cria com "new Ferramenta(...)" e move o "objeto".
public class Ferramenta
{
    public GameObject objeto;   // é este que acompanha o mouse

    // Cria a ferramenta: copia o modelo 3D (sem collider) ou, sem modelo, uma esfera colorida
    public Ferramenta(GameObject prefab, Color corDaEsfera, float tamanhoDaEsfera)
    {
        objeto = new GameObject("Ferramenta");

        if (prefab != null)
        {
            GameObject modelo = Object.Instantiate(prefab, objeto.transform);

            // O modelo não pode ter collider, senão atrapalha o mouse
            foreach (Collider c in modelo.GetComponentsInChildren<Collider>())
                Object.Destroy(c);
        }
        else
        {
            GameObject bola = Formas3D.CriarObjCor(PrimitiveType.Sphere, objeto.transform, corDaEsfera);
            bola.transform.localScale = Vector3.one * tamanhoDaEsfera;
        }
    }

    // Apaga a ferramenta da cena
    public void Destruir()
    {
        Object.Destroy(objeto);
    }
}
