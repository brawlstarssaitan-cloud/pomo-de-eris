using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using TMPro;

// Minigame de cortar cabelo:
//  - a cliente pede um corte (raspado, curto ou médio) e o pedido aparece desenhado no cartão;
//  - o cabelo é uma MASSA CONTÍNUA em camadas (como cabelo estilizado de jogo), sem fios soltos:
//    franja reta na testa, o resto caindo liso pelos lados e pelas costas, pontas viradas para dentro;
//  - 3 ferramentas (modelos 3D do projeto): [1] Máquina, [2] Tesoura, [3] Navalha;
//  - a cabeça gira (botões, teclas A/D ou arrastando com o botão direito);
//  - as barras mostram quanto do cabelo está no ponto, ainda longo ou curto demais;
//  - ENTREGAR dá a nota; com nota boa a aprovação sobe, senão desce.
// Fica na cena do minigame e começa sozinho quando a cena carrega.
// A interface é montada pelo menu Ferramentas > Montar Interface Corte.
public class CorteCabeloMinigame : MinigameBase
{
    public enum Estado { Inativo, Cortando, Concluido }
    public Estado estado = Estado.Inativo;

    public enum Ferramenta { Maquininha, Tesoura, Raspar }

    [System.Serializable]
    public class ConfigFerramenta
    {
        public GameObject prefab;          // modelo 3D (opcional; sem ele aparece uma esfera)
        public float tamanho = 0.45f;      // tamanho do modelo na cena (o maior lado), a cabeça tem 1
        public Vector3 offset;             // desloca o modelo para a ponta ficar no cursor
        public Vector3 rotacao;            // gira o modelo (z = inclinação na tela)
        public float escala = 1f;          // multiplica o tamanho do modelo
        public float raioPixels = 50f;     // tamanho da área que corta, em pixels na tela
    }

    [Header("Referências (tudo dentro da cena do minigame)")]
    public Camera camMinigame;     // a câmera desta cena, olhando para a cabeça
    public Transform cabeca;       // uma Sphere (ou o seu modelo de cabeça)

    // Avisa a cena principal que o minigame acabou (quando ela carrega esta cena por cima)
    public static event System.Action AoTerminar;

    [Header("Nota")]
    [Range(0, 100)] public int notaParaGanhar = 70;

    [Header("Cliente")]
    public bool criarRosto = true;         // olhos, bochechas, boca, pescoço e capa
    public Color corPele = new Color(0.98f, 0.8f, 0.68f);
    public Color corCapa = new Color(0.95f, 0.55f, 0.7f);

    [Header("Cabeça e cabelo")]
    public float raioCabeca = 0.5f;        // metade da escala da esfera
    public int colunas = 160;              // resolução ao redor da cabeça (mais = bordas mais suaves)
    public Color corCabelo = new Color(0.28f, 0.16f, 0.08f);
    public float volume = 1f;              // 0 = cabelo colado na cabeça, 2 = bem cheio
    public float gravidade = 3f;           // o quanto o cabelo "cai"
    public float ondulacao = 0.15f;        // 0 = liso como chapinha, 0.4 = ondulado
    public float curvaPontas = 2.5f;       // o quanto as pontas viram para dentro (0 = retas)
    public float velocidadeGiro = 120f;    // graus por segundo (botões ou teclas A/D)
    public float sensibilidadeArrastar = 0.4f; // graus por pixel ao arrastar com o botão direito
    [Tooltip("Marque se o cabelo aparecer escuro/estranho (inverte a iluminação das faces)")]
    public bool inverterFaces = false;

    [Header("Ferramentas (teclas 1, 2 e 3, ou clique nos botões)")]
    public ConfigFerramenta maquininha = new ConfigFerramenta { raioPixels = 60f };
    public ConfigFerramenta tesoura = new ConfigFerramenta { raioPixels = 35f };
    public ConfigFerramenta raspador = new ConfigFerramenta { raioPixels = 50f };
    public Material materialMechas;        // pedacinhos de cabelo que caem ao cortar (opcional)

    [Header("Como cada ferramenta corta")]
    [Range(0.05f, 0.5f)] public float fracMaquininha = 0.15f;      // a máquina nunca deixa menos que essa fração do comprimento
    [Range(0.05f, 0.5f)] public float fracMinimaTesoura = 0.12f;   // a tesoura não corta abaixo dessa fração
    public float velocidadeEncolher = 2.5f;                        // rapidez da animação do cabelo encolhendo

    [Header("Interface: pedido")]
    public TMP_Text textoPedido;
    public TMP_Text textoDescricaoPedido;
    public Image imagemPedido;
    public Sprite[] desenhosPedido = new Sprite[3];   // 0 raspado, 1 curto, 2 médio

    [Header("Interface: progresso")]
    public Image barraCerto, barraLongo, barraDemais;   // Images do tipo Filled
    public TMP_Text textoCerto, textoLongo, textoDemais;

    [Header("Interface: ferramentas e mouse")]
    public Image[] fundosFerramentas = new Image[3];
    public Color corFerramentaNormal = Color.white;
    public Color corFerramentaEscolhida = new Color(0.42f, 0.62f, 0.84f);
    public Color corTextoFerramenta = new Color(0.24f, 0.30f, 0.38f);
    public RectTransform anelMouse;                     // círculo que mostra a área que corta
    public BotaoSegurar girarEsquerda, girarDireita;

    [Header("Interface: resultado")]
    public GameObject painelFinal;
    public TMP_Text textoResultado;
    public TMP_Text textoDetalhe;
    public Image rostoFinal;
    public Sprite rostoFeliz, rostoTriste;

    // Uma "coluna" é um caminho do cabelo, da raiz até a ponta. Entre duas colunas vizinhas
    // fica uma faixa de cabelo; todas as faixas juntas formam a massa de cabelo.
    class Coluna
    {
        public Vector3[] caminho;      // pontos do caminho (espaço da cabeça, com a frente em +Z)
        public float lnat;             // comprimento natural (onde o cabelo termina sem cortar)
        public float comp;             // comprimento atual
        public float alvoComp;         // comprimento para onde está encolhendo
        public float variacao = 1f;    // deixa cada coluna um pouco diferente
        public bool existe;            // falso na região do rosto (sem cabelo)
    }

    const int Linhas = 24;                              // linhas de vértices por faixa
    const int Pontos = 52;                              // pontos do caminho de cada coluna
    const float CompMax = 1.3f;                         // comprimento máximo do caminho
    const float DS = CompMax / Pontos;
    const int VertsPorFaixa = (Linhas + 1) * 4;         // 2 na frente + 2 atrás, por linha
    const float EspacoCouro = 0.012f;                   // afastamento mínimo do cabelo da cabeça
    const float FimY = -0.65f;                          // altura onde o cabelo longo termina (queixo)
    const float BrowY = 0.3f;                           // altura onde a franja termina (sobrancelha)
    const float LinhaCabelo = 0.55f;                    // altura da linha do cabelo na testa
    const float AnguloFranja = 45f;                     // largura da franja (graus para cada lado)

    // Anéis de raízes ao redor da cabeça, do topo (0°) até as laterais (90°)
    static readonly float[] AngulosAnel = { 0f, 18f, 36f, 54f, 72f, 90f };

    static readonly string[] NomesNivel = { "RASPADO", "CURTO", "MÉDIO", "LONGO" };
    static readonly string[] DescricoesNivel =
    {
        "BEM RENTE, QUASE SEM CABELO",
        "ACIMA DAS ORELHAS, BEM BAIXO",
        "NA ALTURA DAS ORELHAS, COM FRANJA"
    };

    Coluna[] cols;
    bool[] faixaSuja;
    Vector3[] verts, normais;
    readonly Vector3[] pa = new Vector3[Linhas + 1];
    readonly Vector3[] pb = new Vector3[Linhas + 1];
    readonly Vector3[] ctr = new Vector3[Linhas + 1];
    readonly Bounds limites = new Bounds(Vector3.zero, Vector3.one * 8f);
    Mesh malha;
    Material[] matCabelo;

    GameObject raiz, rosto;
    Quaternion rotFrente = Quaternion.identity;   // gira o penteado para a frente apontar para a câmera
    readonly GameObject[] contFerr = new GameObject[3];
    readonly Transform[] pivoFerr = new Transform[3];

    ParticleSystem mechas;
    Ferramenta atual = Ferramenta.Maquininha;
    int nivelAlvo, pontos;
    float pctCertos, pctDemais, pctLongos;
    bool arrastando;
    float mouseXAnterior;

    // Começa o corte assim que a cena abre
    void Start() { Iniciar(); }

    // Começa o corte: confere as referências, sorteia o pedido e cria cliente, cabelo e ferramentas
    public void Iniciar()
    {
        if (estado != Estado.Inativo) return;
        if (cabeca == null || camMinigame == null)
        {
            Debug.LogError("CorteCabeloMinigame: preencha 'Cabeca' e 'Cam Minigame' no Inspector.");
            return;
        }

        MostrarMouse();
        if (painelFinal != null) painelFinal.SetActive(false);

        // A frente do penteado aponta para onde a câmera está
        Vector3 paraCam = cabeca.InverseTransformDirection(camMinigame.transform.position - cabeca.position);
        paraCam.y = 0f;
        if (paraCam.sqrMagnitude < 1e-4f) paraCam = Vector3.forward;
        rotFrente = Quaternion.FromToRotation(Vector3.forward, paraCam.normalized);

        CriarMateriais();
        nivelAlvo = Random.Range(0, 3);   // 0 = raspado, 1 = curto, 2 = médio
        MostrarPedido();
        if (criarRosto) CriarCliente();
        GerarCabelo();
        ContarResultado();
        CriarFerramentas();
        CriarMechas();
        EscolherFerramenta(0);

        estado = Estado.Cortando;
    }

    // Mostra o nome, a descrição e o desenho do corte que a cliente pediu
    void MostrarPedido()
    {
        if (textoPedido != null) textoPedido.text = NomesNivel[nivelAlvo];
        if (textoDescricaoPedido != null) textoDescricaoPedido.text = DescricoesNivel[nivelAlvo];
        if (imagemPedido != null && desenhosPedido != null && nivelAlvo < desenhosPedido.Length)
            imagemPedido.sprite = desenhosPedido[nivelAlvo];
    }

    // ----------------------------------------------------------------- cliente

    // Rosto (olhos com brilho, bochechas, nariz, sorriso), pele, pescoço e capa de salão
    void CriarCliente()
    {
        Renderer pele = cabeca.GetComponent<Renderer>();
        if (pele != null)
        {
            Material m = new Material(pele.sharedMaterial) { color = corPele };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
            pele.material = m;
        }

        rosto = new GameObject("Rosto");
        rosto.transform.SetParent(cabeca, false);

        Color branco = Color.white;
        Color olho = new Color(0.22f, 0.13f, 0.1f);
        Color bochecha = new Color(1f, 0.6f, 0.62f);
        Color boca = new Color(0.82f, 0.3f, 0.38f);
        Color nariz = new Color(corPele.r * 0.92f, corPele.g * 0.8f, corPele.b * 0.75f);

        foreach (float lado in new[] { -1f, 1f })
        {
            AddParteRosto(PrimitiveType.Sphere, new Vector3(0.3f * lado, 0.1f, 0.93f), 0f, new Vector3(0.14f, 0.16f, 0.06f), branco);
            AddParteRosto(PrimitiveType.Sphere, new Vector3(0.3f * lado, 0.09f, 0.93f), 0.02f, new Vector3(0.09f, 0.11f, 0.05f), olho);
            AddParteRosto(PrimitiveType.Sphere, new Vector3(0.28f * lado + 0.02f, 0.13f, 0.93f), 0.035f, new Vector3(0.03f, 0.03f, 0.02f), branco);
            AddParteRosto(PrimitiveType.Sphere, new Vector3(0.42f * lado, -0.15f, 0.87f), 0f, new Vector3(0.14f, 0.08f, 0.03f), bochecha);
        }
        AddParteRosto(PrimitiveType.Sphere, new Vector3(0f, -0.06f, 1f), 0.01f, new Vector3(0.07f, 0.06f, 0.06f), nariz);

        // Sorriso: várias bolinhas encostadas em arco formam uma linha curva
        for (int i = 0; i <= 14; i++)
        {
            float a = Mathf.Lerp(-60f, 60f, i / 14f) * Mathf.Deg2Rad;
            Vector3 ponto = new Vector3(Mathf.Sin(a) * 0.14f, -0.28f - Mathf.Cos(a) * 0.06f, 0.94f);
            AddParteRosto(PrimitiveType.Sphere, ponto, 0f, new Vector3(0.026f, 0.026f, 0.02f), boca);
        }

        // Pescoço e capa (presos na cabeça, giram junto)
        AddCorpo(PrimitiveType.Cylinder, new Vector3(0f, -0.55f, 0f), new Vector3(0.36f, 0.22f, 0.36f), corPele);
        AddCorpo(PrimitiveType.Sphere, new Vector3(0f, -0.98f, 0f), new Vector3(1.7f, 0.75f, 1.15f), corCapa);
        AddCorpo(PrimitiveType.Cylinder, new Vector3(0f, -0.66f, 0f), new Vector3(0.44f, 0.05f, 0.44f), Color.white); // golinha
    }

    // Parte do rosto colada na superfície da cabeça. 'afastar' empurra para fora (ex.: pupila na frente do olho)
    void AddParteRosto(PrimitiveType tipo, Vector3 posUnit, float afastar, Vector3 escala, Color cor)
    {
        GameObject g = Formas3D.CriarObjCor(tipo, rosto.transform, cor);
        Vector3 dir = rotFrente * posUnit.normalized;
        g.transform.localPosition = dir * (0.5f + afastar);   // a esfera padrão tem raio local 0.5
        g.transform.localRotation = Quaternion.LookRotation(dir);
        g.transform.localScale = escala;
        Brilho(g);
    }

    // Cria uma parte do corpo (pescoço, capa...) presa na cabeça
    void AddCorpo(PrimitiveType tipo, Vector3 pos, Vector3 escala, Color cor)
    {
        GameObject g = Formas3D.CriarObjCor(tipo, rosto.transform, cor);
        g.transform.localPosition = pos;
        g.transform.localScale = escala;
        Brilho(g);
    }

    // Um brilho leve nas partes do rosto e do corpo
    static void Brilho(GameObject g)
    {
        Material m = g.GetComponent<Renderer>().material;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.3f);
    }

    // ---------------------------------------------------------------- cabelo

    // Cria 3 tons de cor de cabelo, para as mechas não ficarem todas iguais
    void CriarMateriais()
    {
        // 3 tons parecidos, para o cabelo ter mechas mais claras e mais escuras
        float[] fator = { 1f, 1.25f, 0.8f };
        matCabelo = new Material[3];
        for (int g = 0; g < 3; g++)
        {
            Material m = Formas3D.MaterialDaCor(new Color(Mathf.Clamp01(corCabelo.r * fator[g]),
                                Mathf.Clamp01(corCabelo.g * fator[g]),
                                Mathf.Clamp01(corCabelo.b * fator[g]), 1f));
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.4f);
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.4f);
            matCabelo[g] = m;
        }
    }

    // Monta o cabelo inteiro: o caminho de cada coluna de fios e a malha 3D com as faixas
    void GerarCabelo()
    {
        raiz = new GameObject("PelosMinigame");
        SincronizarRaiz();

        int aneis = AngulosAnel.Length;
        cols = new Coluna[aneis * colunas];

        // 1) Os caminhos: cada anel é um círculo de raízes; cada raiz solta uma coluna de cabelo
        for (int r = 0; r < aneis; r++)
        {
            float theta = AngulosAnel[r] * Mathf.Deg2Rad;
            // Quanto mais perto do topo, mais "por cima" fica o cabelo (cobre as camadas de baixo)
            float offset = EspacoCouro + volume * 0.012f * (aneis - 1 - r);

            for (int i = 0; i < colunas; i++)
            {
                float phi = (i / (float)colunas) * Mathf.PI * 2f;   // 0 = frente
                Vector3 d = new Vector3(Mathf.Sin(theta) * Mathf.Sin(phi),
                                        Mathf.Cos(theta),
                                        Mathf.Sin(theta) * Mathf.Cos(phi));

                Coluna c = new Coluna();
                cols[r * colunas + i] = c;

                // sem cabelo no rosto
                c.existe = !(d.z > 0.35f && d.y < LinhaCabelo && Mathf.Abs(d.x) < 0.75f);
                if (!c.existe) continue;

                float phiGraus = Mathf.DeltaAngle(0f, phi * Mathf.Rad2Deg);   // -180 a 180
                bool franja = d.y >= LinhaCabelo && Mathf.Abs(phiGraus) < AnguloFranja;

                c.caminho = GerarCaminho(d, phi, offset, 11f, phi * 3f, franja, out float lnat);
                c.lnat = lnat;
                c.comp = c.alvoComp = lnat;
                c.variacao = Random.Range(0.95f, 1.05f);
            }
        }

        // 2) A malha: uma faixa entre cada par de colunas vizinhas
        int faixas = aneis * colunas;
        verts = new Vector3[faixas * VertsPorFaixa];
        normais = new Vector3[faixas * VertsPorFaixa];
        faixaSuja = new bool[faixas];
        List<int>[] tris = { new List<int>(), new List<int>(), new List<int>() };

        int grupos = (colunas + 2) / 3;
        for (int r = 0; r < aneis; r++)
        {
            // Cada grupo de 3 colunas tem um tom: vira "mechas" mais claras e mais escuras
            int[] tons = new int[grupos];
            for (int g = 0; g < grupos; g++) tons[g] = Random.Range(0, 3);

            for (int i = 0; i < colunas; i++)
            {
                int f = r * colunas + i;
                if (!FaixaExiste(f)) continue;

                AtualizarFaixa(f);

                int o = f * VertsPorFaixa;
                List<int> lista = tris[tons[i / 3]];
                for (int j = 0; j < Linhas; j++)
                {
                    int ul = o + j * 4;          // linha de cima: esquerda, direita
                    int ur = ul + 1;
                    int ll = o + (j + 1) * 4;    // linha de baixo: esquerda, direita
                    int lr = ll + 1;

                    // frente
                    lista.Add(ul); lista.Add(ur); lista.Add(lr);
                    lista.Add(ul); lista.Add(lr); lista.Add(ll);

                    // verso (vértices +2), ordem invertida
                    lista.Add(ul + 2); lista.Add(lr + 2); lista.Add(ur + 2);
                    lista.Add(ul + 2); lista.Add(ll + 2); lista.Add(lr + 2);
                }
            }
        }

        malha = new Mesh { name = "CabeloProcedural" };
        malha.indexFormat = IndexFormat.UInt32;   // passa de 65 mil vértices sem problema
        malha.MarkDynamic();
        malha.vertices = verts;
        malha.normals = normais;
        malha.subMeshCount = 3;
        for (int g = 0; g < 3; g++) malha.SetTriangles(tris[g], g);
        malha.bounds = limites;

        GameObject go = new GameObject("Cabelo");
        go.transform.SetParent(raiz.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = malha;
        MeshRenderer rendCabelo = go.AddComponent<MeshRenderer>();
        rendCabelo.sharedMaterials = matCabelo;
        rendCabelo.shadowCastingMode = ShadowCastingMode.Off;   // senão a franja escurece o rosto todo
    }

    // Diz se a faixa de cabelo entre duas colunas vizinhas ainda existe
    bool FaixaExiste(int f)
    {
        int r = f / colunas, i = f % colunas;
        return cols[r * colunas + i].existe && cols[r * colunas + (i + 1) % colunas].existe;
    }

    // Caminho completo de UMA coluna, e o comprimento natural dela (onde o cabelo termina):
    //  - franja: termina reta na altura da sobrancelha
    //  - resto: termina reto na altura do queixo
    Vector3[] GerarCaminho(Vector3 d, float phi, float offset, float freq, float fase, bool franja, out float lnat)
    {
        Vector3[] c = Simular(d, phi, offset, freq, fase, 0f);

        lnat = franja ? 0.8f : CompMax;
        for (int i = 1; i <= Pontos; i++)
        {
            Vector3 q = c[i];
            if (franja)
            {
                if (q.y < BrowY * raioCabeca && q.z > 0f) { lnat = i * DS; break; }
            }
            else if (q.y < FimY * raioCabeca) { lnat = i * DS; break; }
        }

        // Segunda passada: agora que sabemos onde o cabelo termina, viramos as pontas para dentro
        return Simular(d, phi, offset, freq, fase, lnat);
    }

    // Simula UMA coluna: nasce na cabeça, desliza rente ao couro cabeludo para longe do topo,
    // faz uma onda suave e, depois da altura das orelhas, cai pela gravidade.
    Vector3[] Simular(Vector3 d, float phi, float offset, float freq, float fase, float lnatCurva)
    {
        Vector3[] c = new Vector3[Pontos + 1];
        float distBase = raioCabeca + offset;   // distância mínima do centro da cabeça
        Vector3 pos = d * distBase;
        c[0] = pos;

        // Direção inicial: para longe do topo, no sentido da raiz (frente, lados ou costas)
        float sinT = Mathf.Sqrt(Mathf.Max(0f, 1f - d.y * d.y));
        Vector3 hn = new Vector3(Mathf.Sin(phi), 0f, Mathf.Cos(phi));
        Vector3 t = hn * d.y - Vector3.up * sinT;
        t = (t - d * Vector3.Dot(t, d)).normalized;   // rente à cabeça
        t = (t + d * 0.05f).normalized;               // um pouquinho de volume

        float s = 0f;
        for (int i = 1; i <= Pontos; i++)
        {
            s += DS;
            Vector3 n = pos.normalized;
            Vector3 lat = Vector3.Cross(n, t).normalized;

            t += Vector3.down * (gravidade * DS);                                 // gravidade
            t += lat * (Mathf.Cos(s * freq + fase) * ondulacao * freq * DS);      // onda suave

            // Pontas viram para dentro (em direção ao pescoço), só no último terço do comprimento
            if (lnatCurva > 0f)
            {
                float k = Mathf.Clamp01((s - 0.65f * lnatCurva) / (0.35f * lnatCurva));
                Vector3 nh = new Vector3(pos.x, 0f, pos.z);
                if (nh.sqrMagnitude > 1e-6f) t -= nh.normalized * (curvaPontas * DS * k);
            }

            t.Normalize();
            pos += t * DS;

            // Não atravessa a cabeça (e sobe um pouco ao longo do caminho, para dar volume)
            float dist = pos.magnitude;
            float minimo = distBase + 0.015f * (s / CompMax);
            if (dist < minimo)
            {
                Vector3 nn = pos / dist;
                pos = nn * minimo;
                float dn = Vector3.Dot(t, nn);
                if (dn < 0f) t -= nn * dn;   // tira a parte da direção que entra na cabeça
                t.Normalize();
            }
            c[i] = pos;
        }
        return c;
    }

    // Ponto da coluna a uma certa distância da raiz (o corte só "trunca" o mesmo caminho)
    Vector3 Amostrar(Coluna col, float s)
    {
        float f = Mathf.Clamp(s, 0f, CompMax) / DS;
        int i = Mathf.Min((int)f, Pontos - 1);
        return Vector3.Lerp(col.caminho[i], col.caminho[i + 1], f - i);
    }

    // Recalcula UMA faixa de cabelo (entre a coluna i e a coluna i+1 de um anel)
    void AtualizarFaixa(int f)
    {
        int r = f / colunas, i = f % colunas;
        Coluna a = cols[r * colunas + i];
        Coluna b = cols[r * colunas + (i + 1) % colunas];
        int o = f * VertsPorFaixa;

        float L = Mathf.Min(a.comp, b.comp);   // a faixa vai até onde as DUAS colunas chegam
        float sinal = inverterFaces ? -1f : 1f;

        for (int j = 0; j <= Linhas; j++)
        {
            float s = L * j / Linhas;
            pa[j] = Amostrar(a, s);
            pb[j] = Amostrar(b, s);
            ctr[j] = (pa[j] + pb[j]) * 0.5f;
        }

        for (int j = 0; j <= Linhas; j++)
        {
            Vector3 T = ctr[Mathf.Min(j + 1, Linhas)] - ctr[Mathf.Max(j - 1, 0)];
            if (T.sqrMagnitude < 1e-10f) T = a.caminho[1] - a.caminho[0];
            T.Normalize();

            // Normal = "para fora da cabeça", sem a parte que aponta ao longo do cabelo
            Vector3 radial = ctr[j].normalized;
            Vector3 N = radial - T * Vector3.Dot(radial, T);
            N = N.sqrMagnitude < 1e-6f ? radial : N.normalized;
            N *= sinal;

            // Vista de fora, a coluna i+1 fica à ESQUERDA da coluna i
            int v = o + j * 4;
            verts[v] = pb[j]; normais[v] = N;      // frente, esquerda
            verts[v + 1] = pa[j]; normais[v + 1] = N;  // frente, direita
            verts[v + 2] = pb[j]; normais[v + 2] = -N; // verso, esquerda
            verts[v + 3] = pa[j]; normais[v + 3] = -N; // verso, direita
        }
    }

    // Manda os pontos e normais atualizados para a malha do cabelo (redesenha o corte)
    void EnviarMalha()
    {
        malha.vertices = verts;
        malha.normals = normais;
        malha.bounds = limites;
    }

    // O container do cabelo acompanha a cabeça quando ela gira
    void SincronizarRaiz()
    {
        raiz.transform.position = cabeca.position;
        raiz.transform.rotation = cabeca.rotation * rotFrente;
    }

    // ------------------------------------------------------------ ferramentas

    // Devolve as configurações (raio, força, modelo...) da ferramenta pedida
    ConfigFerramenta Config(Ferramenta f)
    {
        switch (f)
        {
            case Ferramenta.Maquininha: return maquininha;
            case Ferramenta.Tesoura: return tesoura;
            default: return raspador;
        }
    }

    // Cada ferramenta: container (segue o mouse) > pivô (offset/rotação/escala do Inspector) > modelo.
    // O modelo é centralizado e redimensionado sozinho, então qualquer .fbx funciona.
    void CriarFerramentas()
    {
        Color[] cores =
        {
            new Color(0.55f, 0.6f, 0.65f),   // máquina: cinza
            new Color(0.85f, 0.85f, 0.9f),   // tesoura: prata
            new Color(0.3f, 0.5f, 0.9f)      // navalha: azul
        };

        for (int i = 0; i < 3; i++)
        {
            ConfigFerramenta cfg = Config((Ferramenta)i);
            GameObject cont = new GameObject("Ferramenta" + i);
            Transform pivo = new GameObject("Pivo").transform;
            pivo.SetParent(cont.transform, false);

            GameObject vis;
            if (cfg.prefab != null)
            {
                vis = Instantiate(cfg.prefab, pivo);
                foreach (Collider c in vis.GetComponentsInChildren<Collider>())
                    Destroy(c);

                // Centraliza e deixa do tamanho pedido
                Bounds b = Tamanho(vis);
                float maior = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maior > 0f)
                {
                    float fator = cfg.tamanho / maior;
                    vis.transform.localScale *= fator;
                    b = Tamanho(vis);
                    vis.transform.position -= b.center - pivo.position;
                }
            }
            else
            {
                // Sem modelo: uma esfera de teste, de cor diferente para cada ferramenta
                vis = Formas3D.CriarObjCor(PrimitiveType.Sphere, pivo, cores[i]);
                vis.transform.localScale = Vector3.one * 0.1f;
            }

            contFerr[i] = cont;
            pivoFerr[i] = pivo;
            cont.SetActive(false);
            AtualizarVisualFerramenta(i);
        }
    }

    // Calcula a caixa que envolve todas as partes desenhadas de um objeto
    static Bounds Tamanho(GameObject obj)
    {
        Renderer[] partes = obj.GetComponentsInChildren<Renderer>();
        if (partes.Length == 0) return new Bounds(obj.transform.position, Vector3.zero);
        Bounds b = partes[0].bounds;
        foreach (Renderer r in partes) b.Encapsulate(r.bounds);
        return b;
    }

    // Aplica posição, inclinação e tamanho no modelo da ferramenta
    void AtualizarVisualFerramenta(int i)
    {
        ConfigFerramenta cfg = Config((Ferramenta)i);
        Transform t = pivoFerr[i];
        t.localPosition = cfg.offset;
        // x e y viram o modelo; z inclina na tela (aplicado por último, fica fácil de ajustar)
        t.localRotation = Quaternion.Euler(0f, 0f, cfg.rotacao.z) * Quaternion.Euler(cfg.rotacao.x, cfg.rotacao.y, 0f);
        t.localScale = Vector3.one * cfg.escala;
    }

    // A ferramenta segue o mouse, encostada na cabeça (ou flutuando perto dela),
    // sempre "olhando" para a câmera para dar para ver o modelo
    void PosicionarFerramenta(Transform t)
    {
        Ray ray = camMinigame.ScreenPointToRay(Input.mousePosition);
        Vector3 pos, normal;

        if (RaioNaEsfera(ray, out pos))
            normal = (pos - cabeca.position).normalized;
        else
        {
            Plane plano = new Plane(-camMinigame.transform.forward, cabeca.position);
            if (!plano.Raycast(ray, out float d)) return;
            pos = ray.GetPoint(d);
            normal = -camMinigame.transform.forward;
        }

        t.position = pos + normal * 0.06f;
        t.rotation = Quaternion.LookRotation(-camMinigame.transform.forward, camMinigame.transform.up);
    }

    // Onde o mouse toca a esfera da cabeça (matemática do raio, não precisa de collider)
    bool RaioNaEsfera(Ray ray, out Vector3 ponto)
    {
        ponto = Vector3.zero;
        Vector3 oc = ray.origin - cabeca.position;
        float b = Vector3.Dot(oc, ray.direction);
        float c = Vector3.Dot(oc, oc) - raioCabeca * raioCabeca;
        float disc = b * b - c;
        if (disc < 0f) return false;

        float t = -b - Mathf.Sqrt(disc);
        if (t < 0f) return false;

        ponto = ray.origin + ray.direction * t;
        return true;
    }

    // Botões das ferramentas (o número fica no OnClick de cada botão) e teclas 1, 2, 3
    public void EscolherFerramenta(int numero)
    {
        atual = (Ferramenta)numero;
        for (int i = 0; i < fundosFerramentas.Length; i++)
        {
            if (fundosFerramentas[i] == null) continue;
            bool escolhida = i == numero;
            fundosFerramentas[i].color = escolhida ? corFerramentaEscolhida : corFerramentaNormal;
            foreach (TMP_Text t in fundosFerramentas[i].GetComponentsInChildren<TMP_Text>())
                t.color = escolhida ? Color.white : corTextoFerramenta;
        }
    }

    // Pedacinhos de cabelo que caem quando corta
    void CriarMechas()
    {
        if (materialMechas != null)
            mechas = Formas3D.CriarPedacinhos("Mechas Cortadas", materialMechas, 1.4f, 0.012f, 0.022f, 0.6f, 800);
    }

    // Solta pedacinhos de cabelo caindo da ferramenta, com as cores do cabelo
    void SoltarMechas(int quantidade)
    {
        if (mechas == null) return;
        Vector3 origem = contFerr[(int)atual].transform.position;
        for (int i = 0; i < quantidade; i++)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = origem + Random.insideUnitSphere * 0.05f,
                velocity = new Vector3(Random.Range(-0.25f, 0.25f), Random.Range(0f, 0.2f), Random.Range(-0.25f, 0.25f)),
                startColor = matCabelo[Random.Range(0, matCabelo.Length)].color
            };
            mechas.Emit(p, 1);
        }
    }

    // ----------------------------------------------------------------- jogo

    // Teclas 1, 2, 3 e ESC, girar a cabeça, mover a ferramenta com o mouse e cortar segurando o clique
    void Update()
    {
        if (estado != Estado.Cortando) return;
        if (Input.GetKeyDown(KeyCode.Escape)) { Encerrar(); return; }

        if (Input.GetKeyDown(KeyCode.Alpha1)) EscolherFerramenta(0);
        if (Input.GetKeyDown(KeyCode.Alpha2)) EscolherFerramenta(1);
        if (Input.GetKeyDown(KeyCode.Alpha3)) EscolherFerramenta(2);

        Girar();

        bool naInterface = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
        int idx = (int)atual;
        for (int i = 0; i < 3; i++)
            contFerr[i].SetActive(!naInterface && !arrastando && i == idx);

        if (anelMouse != null)
        {
            anelMouse.gameObject.SetActive(!naInterface && !arrastando);
            anelMouse.position = Input.mousePosition;
            float escalaCanvas = anelMouse.lossyScale.x > 0f ? anelMouse.lossyScale.x : 1f;
            float diametro = Config(atual).raioPixels * 2f / escalaCanvas;
            anelMouse.sizeDelta = new Vector2(diametro, diametro);
        }

        if (!naInterface && !arrastando)
        {
            PosicionarFerramenta(contFerr[idx].transform);
            AtualizarVisualFerramenta(idx);   // permite ajustar offset/rotação/escala ao vivo
            if (Input.GetMouseButton(0)) Cortar();
        }

        Encolher();
        AtualizarBarras();

        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            Entregar();
    }

    // Gira a cabeça: botões na tela, teclas A/D (ou setas), ou arrastando com o botão direito
    void Girar()
    {
        float h = Input.GetAxisRaw("Horizontal");
        if (girarEsquerda != null && girarEsquerda.segurando) h -= 1f;
        if (girarDireita != null && girarDireita.segurando) h += 1f;
        float graus = -h * velocidadeGiro * Time.deltaTime;

        if (Input.GetMouseButtonDown(1)) { arrastando = true; mouseXAnterior = Input.mousePosition.x; }
        if (!Input.GetMouseButton(1)) arrastando = false;
        if (arrastando)
        {
            graus -= (Input.mousePosition.x - mouseXAnterior) * sensibilidadeArrastar;
            mouseXAnterior = Input.mousePosition.x;
        }

        if (graus != 0f)
            cabeca.Rotate(0f, graus, 0f, Space.World);
        SincronizarRaiz();
    }

    // Atualiza as três barras do progresso (no ponto, ainda longo, curto demais)
    void AtualizarBarras()
    {
        Barra(barraCerto, textoCerto, pctCertos);
        Barra(barraLongo, textoLongo, pctLongos);
        Barra(barraDemais, textoDemais, pctDemais);
    }

    // Enche uma barra devagar até o valor e escreve a porcentagem
    static void Barra(Image barra, TMP_Text texto, float valor)
    {
        if (barra != null) barra.fillAmount = Mathf.Lerp(barra.fillAmount, valor, Time.deltaTime * 10f);
        if (texto != null) texto.text = Mathf.RoundToInt(valor * 100f) + "%";
    }

    // ----------------------------------------------------------------- corte

    // Decide, para cada coluna de cabelo sob o mouse, até onde ela deve ser cortada.
    // Só a parte selecionada é cortada: o que fica ANTES do círculo (do lado da raiz) continua lá.
    void Cortar()
    {
        ConfigFerramenta cfg = Config(atual);
        Vector2 mouse = Input.mousePosition;
        float r2 = cfg.raioPixels * cfg.raioPixels;
        Vector3 camPos = camMinigame.transform.position;
        Vector3 centro = cabeca.position;
        const float passo = 0.06f;   // de quanto em quanto testamos ao longo de cada coluna
        int cortadas = 0;

        for (int k = 0; k < cols.Length; k++)
        {
            Coluna c = cols[k];
            if (!c.existe) continue;

            // O menor comprimento que essa ferramenta deixa (proporcional ao comprimento natural)
            float minimo = atual == Ferramenta.Maquininha ? fracMaquininha * c.lnat * c.variacao :
                           atual == Ferramenta.Tesoura ? fracMinimaTesoura * c.lnat : 0f;
            if (c.alvoComp <= minimo + 0.0005f) continue;

            if (!ColunaSobMouse(c, mouse, r2, camPos, centro, passo, out float sPerto, out float sEntrada))
                continue;

            float novoAlvo;
            if (atual == Ferramenta.Tesoura)
            {
                // a tesoura corta exatamente no ponto mais perto do mouse
                novoAlvo = sPerto;
            }
            else
            {
                // máquina e navalha limpam o círculo: cortam onde o círculo começa nessa coluna.
                // Se o círculo pega o começo do fio, vai até a raiz.
                novoAlvo = sEntrada <= passo * 1.01f ? 0f : sEntrada - 0.03f;
            }
            novoAlvo = Mathf.Max(minimo, novoAlvo);

            if (novoAlvo >= c.alvoComp - 0.0005f) continue;

            c.alvoComp = novoAlvo;
            cortadas++;
        }

        if (cortadas > 0)
        {
            ContarResultado();
            SoltarMechas(Mathf.Clamp(cortadas / 2, 2, 25));
        }
    }

    // Essa coluna passa por dentro do círculo do mouse? (testa na tela, só o que está virado para a câmera)
    //  sPerto   = distância, ao longo da coluna, do ponto mais perto do centro do mouse
    //  sEntrada = distância, ao longo da coluna, de onde ela ENTRA no círculo (o ponto mais perto da raiz)
    bool ColunaSobMouse(Coluna col, Vector2 mouse, float r2, Vector3 camPos, Vector3 centro, float passo,
                        out float sPerto, out float sEntrada)
    {
        sPerto = 0f;
        sEntrada = float.MaxValue;
        float melhor = float.MaxValue;
        bool achou = false;

        float L = Mathf.Max(col.comp, 0.02f);
        int n = Mathf.CeilToInt(L / passo);

        for (int k = 1; k <= n; k++)
        {
            float s = Mathf.Min(k * passo, L);
            Vector3 w = raiz.transform.TransformPoint(Amostrar(col, s));

            // ignora o que está do outro lado da cabeça
            if (Vector3.Dot((w - centro).normalized, (camPos - w).normalized) < -0.2f) continue;

            Vector3 sp = camMinigame.WorldToScreenPoint(w);
            if (sp.z <= 0f) continue;

            float dx = sp.x - mouse.x, dy = sp.y - mouse.y;
            float d2 = dx * dx + dy * dy;
            if (d2 > r2) continue;

            achou = true;
            if (s < sEntrada) sEntrada = s;
            if (d2 < melhor) { melhor = d2; sPerto = s; }
        }
        return achou;
    }

    // Animação: o cabelo encolhe até o comprimento novo
    void Encolher()
    {
        bool mudou = false;
        for (int k = 0; k < cols.Length; k++)
        {
            Coluna c = cols[k];
            if (!c.existe || c.comp <= c.alvoComp) continue;

            c.comp = Mathf.MoveTowards(c.comp, c.alvoComp, velocidadeEncolher * Time.deltaTime);

            // Essa coluna mexe nas duas faixas ao lado dela
            int r = k / colunas, i = k % colunas;
            faixaSuja[r * colunas + i] = true;
            faixaSuja[r * colunas + (i - 1 + colunas) % colunas] = true;
            mudou = true;
        }
        if (!mudou) return;

        for (int f = 0; f < faixaSuja.Length; f++)
        {
            if (!faixaSuja[f]) continue;
            faixaSuja[f] = false;
            if (FaixaExiste(f)) AtualizarFaixa(f);
        }
        EnviarMalha();   // sobe a malha uma única vez por frame
    }

    // Nível pela fração do comprimento natural que sobrou:
    // 0 = raspado, 1 = curto, 2 = médio, 3 = longo
    static int NivelDe(float fracao)
    {
        if (fracao < 0.02f) return 0;
        if (fracao < 0.35f) return 1;
        if (fracao < 0.8f) return 2;
        return 3;
    }

    // Quanto do cabelo está no comprimento pedido, quanto foi cortado demais e quanto ainda está longo
    void ContarResultado()
    {
        int certos = 0, demais = 0, longos = 0, total = 0;
        for (int k = 0; k < cols.Length; k++)
        {
            Coluna c = cols[k];
            if (!c.existe) continue;

            total++;
            int nv = NivelDe(c.alvoComp / c.lnat);
            if (nv == nivelAlvo) certos++;
            else if (nv < nivelAlvo) demais++;
            else longos++;
        }
        float t = Mathf.Max(1, total);
        pctCertos = certos / t;
        pctDemais = demais / t;
        pctLongos = longos / t;
    }

    // ----------------------------------------------------------------- fim

    // Botão ENTREGAR (ou tecla Enter): dá a nota, muda a aprovação e mostra o resultado
    public void Entregar()
    {
        if (estado != Estado.Cortando) return;
        estado = Estado.Concluido;

        ContarResultado();
        pontos = Mathf.Clamp(Mathf.RoundToInt(100f * (pctCertos - 0.5f * pctDemais)), 0, 100);
        bool venceu = pontos >= notaParaGanhar;
        Terminar(3, venceu);   // 3 = Corte: risca na lista e muda a aprovação

        for (int i = 0; i < 3; i++) contFerr[i].SetActive(false);
        if (anelMouse != null) anelMouse.gameObject.SetActive(false);

        if (painelFinal == null)
        {
            Encerrar();
            return;
        }
        painelFinal.SetActive(true);
        if (textoResultado != null)
            textoResultado.text = venceu ? "FICOU LINDO!" : (pctDemais > pctLongos ? "CORTOU DEMAIS!" : "AINDA FICOU LONGO!");
        if (textoDetalhe != null)
            textoDetalhe.text = "NOTA: " + pontos;
        if (rostoFinal != null)
            rostoFinal.sprite = venceu ? rostoFeliz : rostoTriste;
    }

    // Botão SAIR (e tecla Esc): limpa tudo e volta para a clínica
    public void Encerrar()
    {
        if (raiz != null) Destroy(raiz);
        if (rosto != null) Destroy(rosto);
        if (mechas != null) Destroy(mechas.gameObject);
        for (int i = 0; i < 3; i++) if (contFerr[i] != null) Destroy(contFerr[i]);
        if (malha != null) Destroy(malha);
        if (matCabelo != null) foreach (Material m in matCabelo) if (m != null) Destroy(m);

        estado = Estado.Inativo;

        if (AoTerminar != null)
            AoTerminar.Invoke();                    // carregado por cima da cena principal
        else
            Sair();                                 // volta para a clínica (MinigameBase)
    }
}
