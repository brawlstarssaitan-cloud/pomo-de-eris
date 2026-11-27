using System.Collections.Generic;
using UnityEngine;

// A água da banheira do minigame Hidro.
// Cria por código uma malha redonda (elipse) cheia de pontinhos e mexe esses pontos
// todo frame para fazer ondinhas. Quando o sal cai, nasce uma onda em círculo (respingo).
// A cor da água vai mudando para a cor do sal que foi colocado.
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class AguaBanheira : MonoBehaviour
{
    public Vector2 tamanho = new Vector2(2f, 1f);   // largura (x) e comprimento (z) da elipse
    public Color corAgua = new Color(0.55f, 0.82f, 0.95f, 0.75f);

    [Header("Ondas")]
    public float alturaOnda = 0.01f;
    public float velocidadeOnda = 1.5f;
    public float alturaRespingo = 0.035f;

    const int Aneis = 16;
    const int Fatias = 56;

    struct Respingo
    {
        public Vector2 ponto;   // onde caiu (na água, em coordenadas locais x/z)
        public float inicio;    // quando caiu
    }

    Mesh malha;
    Vector3[] pontos;
    Material material;
    readonly List<Respingo> respingos = new List<Respingo>();
    Color corAtual, corAlvo;

    // Cria a malha da água e coloca a cor inicial
    void Awake()
    {
        CriarMalha();
        material = GetComponent<MeshRenderer>().material;
        corAtual = corAlvo = corAgua;
        material.color = corAgua;
    }

    // Um ponto no meio e vários anéis em volta, cada anel com 'Fatias' pontos
    void CriarMalha()
    {
        pontos = new Vector3[1 + Aneis * Fatias];
        pontos[0] = Vector3.zero;
        for (int a = 1; a <= Aneis; a++)
        {
            float raio = (float)a / Aneis;
            for (int f = 0; f < Fatias; f++)
            {
                float angulo = f * Mathf.PI * 2f / Fatias;
                pontos[Indice(a, f)] = new Vector3(Mathf.Cos(angulo) * raio * tamanho.x / 2f, 0f, Mathf.Sin(angulo) * raio * tamanho.y / 2f);
            }
        }

        var triangulos = new List<int>();
        for (int f = 0; f < Fatias; f++)
        {
            int prox = (f + 1) % Fatias;
            triangulos.AddRange(new[] { 0, Indice(1, prox), Indice(1, f) });
            for (int a = 1; a < Aneis; a++)
            {
                triangulos.AddRange(new[] { Indice(a, f), Indice(a, prox), Indice(a + 1, prox) });
                triangulos.AddRange(new[] { Indice(a, f), Indice(a + 1, prox), Indice(a + 1, f) });
            }
        }

        malha = new Mesh { name = "Agua" };
        malha.vertices = pontos;
        malha.triangles = triangulos.ToArray();
        malha.RecalculateNormals();
        malha.RecalculateBounds();
        GetComponent<MeshFilter>().mesh = malha;
    }

    // Posição do ponto na lista: o 0 é o centro da água, depois vem anel por anel
    static int Indice(int anel, int fatia) { return 1 + (anel - 1) * Fatias + fatia; }

    // Mexe a superfície da água (ondinhas + respingos) e vai mudando a cor aos poucos
    void Update()
    {
        float t = Time.time;
        respingos.RemoveAll(r => t - r.inicio > 3f);

        Vector3[] novos = new Vector3[pontos.Length];
        for (int i = 0; i < pontos.Length; i++)
        {
            Vector3 p = pontos[i];
            // Na borda a água fica parada (encostada na banheira)
            float borda = 1f - Mathf.Pow(Mathf.Clamp01(Mathf.Sqrt(Sq(p.x / (tamanho.x / 2f)) + Sq(p.z / (tamanho.y / 2f)))), 4f);

            float y = alturaOnda * (Mathf.Sin(p.x * 5f + t * velocidadeOnda) + Mathf.Sin(p.z * 7f - t * velocidadeOnda * 1.3f)) * 0.5f;
            foreach (Respingo r in respingos)
            {
                float idade = t - r.inicio;
                float distancia = Vector2.Distance(new Vector2(p.x, p.z), r.ponto);
                float frente = distancia - idade * 0.5f; // a onda vai abrindo em círculo
                y += alturaRespingo * Mathf.Exp(-idade * 1.6f) * Mathf.Exp(-frente * frente * 60f) * Mathf.Cos(frente * 40f);
            }
            novos[i] = new Vector3(p.x, y * borda, p.z);
        }
        malha.vertices = novos;
        malha.RecalculateNormals();

        corAtual = Color.Lerp(corAtual, corAlvo, Time.deltaTime * 2f);
        material.color = corAtual;
    }

    // Número ao quadrado
    static float Sq(float v) { return v * v; }

    // Faz uma onda em círculo onde o sal caiu (ponto no mundo)
    public void Respingar(Vector3 pontoNoMundo)
    {
        if (respingos.Count > 14)
            respingos.RemoveAt(0);
        Vector3 local = transform.InverseTransformPoint(pontoNoMundo);
        respingos.Add(new Respingo { ponto = new Vector2(local.x, local.z), inicio = Time.time });
    }

    // forca: 0 = água limpa, 1 = toda da cor do sal
    public void Tingir(Color corDoSal, float forca)
    {
        Color alvo = new Color(corDoSal.r, corDoSal.g, corDoSal.b, Mathf.Min(1f, corAgua.a + 0.1f));
        corAlvo = Color.Lerp(corAgua, alvo, Mathf.Clamp01(forca));
    }

    // Água nova: volta a cor normal e tira os respingos
    public void Limpar()
    {
        corAlvo = corAgua;
        respingos.Clear();
    }

    // Um ponto da superfície da água bem embaixo de outro ponto
    public Vector3 NaSuperficie(Vector3 ponto)
    {
        return new Vector3(ponto.x, transform.position.y, ponto.z);
    }
}
