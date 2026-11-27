using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Minigame de depilação, em 2 etapas:
//  1. CERA: segurar o mouse e espalhar a cera com a espátula (a cera aparece na pele);
//  2. PUXAR: a cera vira 3 tiras com um paninho em cima. Para cada tira, apertar ESPAÇO
//     quando o marcador estiver na zona verde. Acertou: a tira sai com os pelos.
//     Errou: a cliente sente dor ("Ai!") e perde 25 pontos. A cada tira o marcador fica
//     mais rápido e a zona verde muda de lugar e fica menor.
// No fim aparece o resultado. Os pelos são cilindrinhos criados por código. ESC sai sem terminar.
// A interface é montada pelo menu Ferramentas > Montar Interface Depilação.
public class DepilacaoMinigame : MinigameBase
{
    enum Etapa { EspalharCera, PuxarCera, Concluido }

    [Header("Cena")]
    public Camera camMinigame;
    public Transform areaPele;               // um cubo que representa a pele
    public Color corPele = new Color(0.97f, 0.8f, 0.68f);

    [Header("Pelos")]
    public Vector2 tamanhoArea = new Vector2(1.2f, 0.8f);
    public int colunas = 24;
    public int linhas = 16;
    public float alturaSuperficie = 0.05f;   // metade da altura do cubo da pele

    [Header("Ferramenta (modelos 3D são opcionais)")]
    public float raioFerramenta = 0.09f;
    [Range(0.5f, 1f)] public float necessarioParaPassar = 0.9f;
    public GameObject prefabCera;            // vazio = espátula montada por código

    [Header("Cera")]
    public Color corCera = new Color(0.98f, 0.7f, 0.28f, 0.72f);
    public Material materialCamadaCera;      // material transparente da camada de cera (opcional)
    public Material materialMechas;          // pedacinhos de pelo que caem (opcional)

    [Header("Puxar a cera")]
    public int tiras = 3;
    public float velocidadeBarra = 1.2f;
    public float aumentoPorTira = 0.35f;     // o marcador fica 35% mais rápido a cada tira
    public float zonaMin = 0.4f;             // a largura da zona verde vem daqui (zonaMax - zonaMin)
    public float zonaMax = 0.6f;
    public int pontosParaGanhar = 50;
    public int pontosPorErro = 25;

    [Header("Interface")]
    public TMP_Text textoMensagem;
    public TMP_Text textoPontos;
    public Image preenchimentoBarra;
    public GameObject zonaVerde;
    public RectTransform marcador;
    public Image[] passos = new Image[0];    // indicador das 2 etapas
    public Color corPassoAtual = new Color(0.42f, 0.62f, 0.84f);
    public Color corPassoFeito = new Color(0.30f, 0.72f, 0.55f);
    public Color corPassoFuturo = Color.white;
    public Color corTextoPassoFuturo = new Color(0.5f, 0.57f, 0.66f);

    [Header("Cliente")]
    public Image rostoCliente;
    public Sprite rostoNeutro, rostoDor, rostoFeliz;
    public TMP_Text textoReacao;

    [Header("Resultado")]
    public GameObject painelFinal;
    public TMP_Text textoResultado;
    public TMP_Text textoDetalhe;
    public Image rostoFinal;

    // Estado de cada pelo: 0 = na pele, 1 = com cera, 2 = arrancado
    class Pelo
    {
        public Transform t;
        public Renderer r;
        public Vector3 posicao;
        public float u;          // posição de 0 a 1 na largura da pele (para saber de qual tira é)
        public float altura;
        public int estado;
    }

    const int LarguraCera = 192, AlturaCera = 128;

    readonly List<Pelo> pelos = new List<Pelo>();
    Etapa etapa = Etapa.EspalharCera;
    Ferramenta ferramenta;
    Material materialPelo, materialPeloClaro, materialCeraPelo;
    float tempoBarra, tempoReacao, tremor;
    int pontos = 100;
    int tiraAtual;
    float zonaCentro = 0.5f, zonaLargura = 0.2f;
    bool animandoTira;

    Texture2D texCera;
    Color32[] pixelsCera;
    bool ceraMudou;
    Transform pano;
    ParticleSystem mechas;
    Vector3 posCamera;

    // Prepara a cena: pele, toalha, pelos, camada de cera, pedacinhos e a espátula
    void Start()
    {
        MostrarMouse();
        painelFinal.SetActive(false);
        posCamera = camMinigame.transform.position;
        zonaLargura = zonaMax - zonaMin;

        // Pele cor de pele e uma toalha embaixo
        Renderer pele = areaPele.GetComponent<Renderer>();
        if (pele != null) pele.material.color = corPele;
        GameObject toalha = Formas3D.CriarObjCor(PrimitiveType.Cube, null, new Color(0.97f, 0.98f, 1f));
        toalha.name = "Toalha";
        toalha.transform.SetPositionAndRotation(areaPele.position - areaPele.up * (alturaSuperficie + 0.005f), areaPele.rotation);
        toalha.transform.localScale = new Vector3(tamanhoArea.x + 0.5f, 0.02f, tamanhoArea.y + 0.4f);

        materialPelo = Formas3D.MaterialDaCor(new Color(0.16f, 0.1f, 0.07f));
        materialPeloClaro = Formas3D.MaterialDaCor(new Color(0.26f, 0.17f, 0.11f));
        materialCeraPelo = Formas3D.MaterialDaCor(new Color(corCera.r * 0.85f, corCera.g * 0.8f, corCera.b * 0.7f));
        CriarPelos();
        CriarCamadaCera();
        CriarMechas();
        ferramenta = CriarFerramentaCera();
        Reagir("", null, 0f);
    }

    // Pelos espalhados em cima da pele, cada um de um tamanho e um pouquinho torto
    void CriarPelos()
    {
        Transform pasta = new GameObject("Pelos").transform;

        for (int i = 0; i < colunas; i++)
        {
            for (int j = 0; j < linhas; j++)
            {
                float u = (i + 0.5f + Random.Range(-0.4f, 0.4f)) / colunas;
                float v = (j + 0.5f + Random.Range(-0.4f, 0.4f)) / linhas;
                float x = (u - 0.5f) * tamanhoArea.x;
                float z = (v - 0.5f) * tamanhoArea.y;

                GameObject cilindro = Formas3D.CriarObj(PrimitiveType.Cylinder, pasta, Random.value < 0.5f ? materialPelo : materialPeloClaro);
                cilindro.transform.rotation = areaPele.rotation * Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(0f, 360f), Random.Range(-25f, 25f));

                Pelo pelo = new Pelo
                {
                    t = cilindro.transform,
                    r = cilindro.GetComponent<Renderer>(),
                    posicao = Superficie() + areaPele.right * x + areaPele.forward * z,
                    u = u,
                    altura = Random.Range(0.04f, 0.07f)
                };
                MudarAltura(pelo, pelo.altura);
                pelos.Add(pelo);
            }
        }
    }

    // Uma "folha" transparente logo acima da pele, onde a cera vai sendo pintada
    void CriarCamadaCera()
    {
        texCera = new Texture2D(LarguraCera, AlturaCera, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        pixelsCera = new Color32[LarguraCera * AlturaCera];
        texCera.SetPixels32(pixelsCera);
        texCera.Apply();

        Material mat = materialCamadaCera != null ? new Material(materialCamadaCera) : Formas3D.MaterialDaCor(Color.white);
        mat.mainTexture = texCera;
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", texCera);
        GameObject quad = Formas3D.CriarObj(PrimitiveType.Quad, null, mat);
        quad.name = "Camada de Cera";
        quad.transform.SetPositionAndRotation(Superficie() + areaPele.up * 0.004f, areaPele.rotation * Quaternion.Euler(90f, 0f, 0f));
        quad.transform.localScale = new Vector3(tamanhoArea.x, tamanhoArea.y, 1f);
    }

    // Pedacinhos de pelo que voam quando a tira sai
    void CriarMechas()
    {
        mechas = Formas3D.CriarPedacinhos("Pelinhos", materialMechas, 0.9f, 0.006f, 0.012f, 0.25f, 600);
    }

    // Solta pedacinhos de pelo voando a partir de um ponto
    void SoltarPelinhos(Vector3 onde, int quantidade, float espalhar)
    {
        for (int i = 0; i < quantidade; i++)
        {
            var p = new ParticleSystem.EmitParams
            {
                position = onde + Random.insideUnitSphere * espalhar + areaPele.up * 0.02f,
                velocity = areaPele.up * Random.Range(0.1f, 0.35f) + Random.insideUnitSphere * 0.15f,
                startColor = new Color(0.18f, 0.11f, 0.08f)
            };
            mechas.Emit(p, 1);
        }
    }

    // ESC sai; a espátula segue o mouse; cada etapa (cera, puxar) faz a sua parte;
    // atualiza a textura da cera, a reação da cliente e a interface
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Sair();
            return;
        }

        // A espátula acompanha o mouse enquanto espalha a cera
        bool temPonto = Formas3D.MouseNoPlano(camMinigame, areaPele.up, Superficie(), out Vector3 ponto);
        if (ferramenta != null)
        {
            ferramenta.objeto.SetActive(temPonto);
            ferramenta.objeto.transform.SetPositionAndRotation(ponto + areaPele.up * 0.04f, areaPele.rotation);
        }

        bool segurando = temPonto && Input.GetMouseButton(0);

        switch (etapa)
        {
            case Etapa.EspalharCera:
                if (segurando)
                {
                    Aplicar(ponto, 0, 1);
                    PintarCera(ponto);
                }
                if (Progresso(1) >= necessarioParaPassar)
                {
                    MudarTodos(1);
                    PreencherCera();
                    ferramenta.Destruir();
                    ferramenta = null;
                    ComecarTira();
                    etapa = Etapa.PuxarCera;
                }
                break;

            case Etapa.PuxarCera:
                if (!animandoTira)
                {
                    tempoBarra += Time.deltaTime;
                    if (Input.GetKeyDown(KeyCode.Space))
                        PuxarCera();
                }
                break;
        }

        if (ceraMudou)
        {
            texCera.SetPixels32(pixelsCera);
            texCera.Apply();
            ceraMudou = false;
        }

        AtualizarReacao();
        AtualizarInterface();
    }

    // ---------- Cera ----------

    // Espátula de madeira com cera na ponta (quando não tem modelo 3D)
    Ferramenta CriarFerramentaCera()
    {
        if (prefabCera != null)
            return new Ferramenta(prefabCera, corCera, raioFerramenta * 2f);

        GameObject modelo = new GameObject("Espatula");
        GameObject cabo = Formas3D.CriarObjCor(PrimitiveType.Cube, modelo.transform, new Color(0.85f, 0.7f, 0.5f));
        cabo.transform.localPosition = new Vector3(0.09f, 0.06f, 0f);
        cabo.transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
        cabo.transform.localScale = new Vector3(0.2f, 0.012f, 0.05f);
        GameObject ponta = Formas3D.CriarObjCor(PrimitiveType.Sphere, modelo.transform, new Color(corCera.r, corCera.g, corCera.b));
        ponta.transform.localPosition = new Vector3(0f, 0.01f, 0f);
        ponta.transform.localScale = new Vector3(0.07f, 0.02f, 0.06f);

        Ferramenta f = new Ferramenta(modelo, corCera, raioFerramenta * 2f);
        Destroy(modelo);   // o modelo serviu de molde; a ferramenta já tem a cópia dela
        return f;
    }

    // Converte um ponto da pele para a posição (0 a 1) na textura da cera
    Vector2 NaPele(Vector3 ponto)
    {
        Vector3 d = ponto - Superficie();
        return new Vector2(Vector3.Dot(d, areaPele.right) / tamanhoArea.x + 0.5f,
                           Vector3.Dot(d, areaPele.forward) / tamanhoArea.y + 0.5f);
    }

    // Pinta uma bolinha de cera na textura, no ponto onde a espátula está
    void PintarCera(Vector3 ponto)
    {
        Vector2 uv = NaPele(ponto);
        int cx = (int)(uv.x * LarguraCera), cy = (int)(uv.y * AlturaCera);
        float raio = raioFerramenta / tamanhoArea.x * LarguraCera * 1.15f;
        Color32 cor = corCera;
        for (int y = (int)(cy - raio); y <= cy + raio; y++)
        {
            for (int x = (int)(cx - raio); x <= cx + raio; x++)
            {
                if (x < 0 || y < 0 || x >= LarguraCera || y >= AlturaCera) continue;
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(cx, cy)) / raio;
                if (d > 1f) continue;
                byte a = (byte)(cor.a * Mathf.Clamp01((1f - d) * 3f));
                int i = y * LarguraCera + x;
                if (a > pixelsCera[i].a)
                    pixelsCera[i] = new Color32(cor.r, cor.g, cor.b, a);
            }
        }
        ceraMudou = true;
    }

    // Termina de cobrir tudo (quando a etapa da cera passa de 90%)
    void PreencherCera()
    {
        Color32 cor = corCera;
        for (int i = 0; i < pixelsCera.Length; i++)
            pixelsCera[i] = cor;
        ceraMudou = true;
    }

    // ---------- Puxar ----------

    // Prepara a próxima tira: zona verde nova (menor e em outro lugar) e o pano em cima
    void ComecarTira()
    {
        tempoBarra = 0f;
        float largura = Mathf.Max(0.08f, (zonaMax - zonaMin) * (1f - 0.18f * tiraAtual));
        zonaLargura = largura;
        zonaCentro = tiraAtual == 0 ? (zonaMin + zonaMax) / 2f : Random.Range(largura, 1f - largura);

        // Paninho em cima da tira da vez
        if (pano == null)
        {
            GameObject p = Formas3D.CriarObjCor(PrimitiveType.Cube, null, Color.white);
            p.name = "Pano";
            pano = p.transform;
        }
        float larguraTira = tamanhoArea.x / tiras;
        float x = (-0.5f + (tiraAtual + 0.5f) / tiras) * tamanhoArea.x;
        pano.gameObject.SetActive(true);
        pano.SetPositionAndRotation(Superficie() + areaPele.right * x + areaPele.up * 0.012f, areaPele.rotation);
        pano.localScale = new Vector3(larguraTira * 0.86f, 0.01f, tamanhoArea.y * 1.08f);
    }

    // ESPAÇO: se o marcador está na zona verde, arranca a tira; se não, dói e perde pontos
    void PuxarCera()
    {
        float posicao = PosicaoMarcador();
        if (Mathf.Abs(posicao - zonaCentro) > zonaLargura / 2f)
        {
            pontos = Mathf.Max(0, pontos - pontosPorErro); // puxou na hora errada: dói!
            Reagir("Ai!", rostoDor, 1f);
            Sons.Tocar("Erro");
            tremor = 0.25f;
            if (pontos <= 0)
                Finalizar();   // doeu demais: a cliente desiste
            return;
        }

        Reagir(tiraAtual == tiras - 1 ? "Nem doeu!" : "Isso!", rostoFeliz, 0.9f);
        Sons.Tocar("Acerto");
        StartCoroutine(ArrancarTira(tiraAtual));
    }

    // A tira (pano + cera + pelos) sai voando; depois vem a próxima, ou acaba
    IEnumerator ArrancarTira(int tira)
    {
        animandoTira = true;
        float u0 = (float)tira / tiras, u1 = (float)(tira + 1) / tiras;

        foreach (Pelo pelo in pelos)
            if (pelo.u >= u0 && pelo.u < u1)
                MudarEstado(pelo, 2);
        int x0 = (int)(u0 * LarguraCera), x1 = (int)(u1 * LarguraCera);
        for (int y = 0; y < AlturaCera; y++)
            for (int x = x0; x < x1 && x < LarguraCera; x++)
                pixelsCera[y * LarguraCera + x] = new Color32(0, 0, 0, 0);
        ceraMudou = true;
        SoltarPelinhos(pano.position, 25, tamanhoArea.y * 0.3f);

        // Pano voa para cima, girando a partir da ponta de baixo (como se alguém puxasse)
        Vector3 inicio = pano.position;
        Quaternion rotInicio = pano.rotation;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
        {
            pano.position = inicio + areaPele.up * (t * 0.6f) + areaPele.forward * (t * 0.35f);
            pano.rotation = rotInicio * Quaternion.Euler(-t * 110f, 0f, 0f);
            yield return null;
        }
        pano.gameObject.SetActive(false);

        tiraAtual++;
        if (tiraAtual < tiras)
            ComecarTira();
        else
            Finalizar();
        animandoTira = false;
    }

    // Termina o minigame: tira os pelos que sobraram, registra o resultado e mostra a tela final
    void Finalizar()
    {
        MudarTodos(2);
        if (pano != null) pano.gameObject.SetActive(false);
        etapa = Etapa.Concluido;
        bool venceu = pontos >= pontosParaGanhar;
        Terminar(2, venceu);

        painelFinal.SetActive(true);
        textoResultado.text = venceu ? (pontos == 100 ? "Perfeito!" : "Ficou bom!") : "Doeu demais!";
        textoDetalhe.text = "Nota: " + pontos;
        rostoFinal.sprite = venceu ? rostoFeliz : rostoDor;
    }

    // ---------- Cliente ----------

    // Mostra a reação da cliente ("Ai!", "Isso!") e o rosto dela por alguns segundos
    void Reagir(string texto, Sprite rosto, float duracao)
    {
        textoReacao.text = texto;
        textoReacao.color = rosto == rostoDor ? EstiloJogo.CorErro : EstiloJogo.CorAcerto;
        if (rosto != null) rostoCliente.sprite = rosto;
        tempoReacao = duracao;
    }

    // Some com a reação da cliente depois de um tempo e faz a tela tremer quando dói
    void AtualizarReacao()
    {
        if (tempoReacao > 0f)
        {
            tempoReacao -= Time.deltaTime;
            if (tempoReacao <= 0f && etapa != Etapa.Concluido)
            {
                textoReacao.text = "";
                rostoCliente.sprite = rostoNeutro;
            }
        }

        // A tela treme um pouquinho quando dói
        if (tremor > 0f)
        {
            tremor -= Time.deltaTime;
            camMinigame.transform.position = posCamera + Random.insideUnitSphere * 0.015f * (tremor / 0.25f);
            if (tremor <= 0f) camMinigame.transform.position = posCamera;
        }
    }

    // ---------- Pelos ----------

    // Ponto do meio da pele, na altura da superfície (onde ficam os pelos)
    Vector3 Superficie()
    {
        return areaPele.position + areaPele.up * alturaSuperficie;
    }

    // Os pelos no estado "de" dentro do raio da ferramenta passam para o estado "para"
    void Aplicar(Vector3 ponto, int de, int para)
    {
        foreach (Pelo pelo in pelos)
            if (pelo.estado == de && Vector3.Distance(pelo.posicao, ponto) <= raioFerramenta)
                MudarEstado(pelo, para);
    }

    // Leva todos os pelos até o estado pedido, passando pelos estados do meio
    void MudarTodos(int estado)
    {
        foreach (Pelo pelo in pelos)
            for (int e = pelo.estado + 1; e <= estado; e++)
                MudarEstado(pelo, e);
    }

    // Muda um pelo de estado: com cera (fica amarelo) ou arrancado (some)
    void MudarEstado(Pelo pelo, int novo)
    {
        pelo.estado = novo;
        if (novo == 1) pelo.r.sharedMaterial = materialCeraPelo;
        if (novo == 2) pelo.t.gameObject.SetActive(false);
    }

    // Muda o tamanho de um pelo, mantendo a raiz no mesmo lugar
    void MudarAltura(Pelo pelo, float altura)
    {
        // O cilindro do Unity tem 2 de altura, por isso "altura / 2"
        pelo.t.localScale = new Vector3(0.007f, altura / 2f, 0.007f);
        pelo.t.position = pelo.posicao + pelo.t.up * (altura / 2f);
    }

    // Quantos pelos (de 0 a 1) já chegaram ao estado pedido
    float Progresso(int estado)
    {
        int prontos = 0;
        foreach (Pelo pelo in pelos)
            if (pelo.estado >= estado)
                prontos++;
        return (float)prontos / pelos.Count;
    }

    // O marcador vai e volta na barra: 0 = esquerda, 1 = direita (mais rápido a cada tira)
    float PosicaoMarcador()
    {
        float velocidade = velocidadeBarra * (1f + aumentoPorTira * tiraAtual);
        return Mathf.PingPong(tempoBarra * velocidade, 1f);
    }

    // ---------- Interface ----------

    // Atualiza as etapas lá em cima, a mensagem, a barra e o marcador
    void AtualizarInterface()
    {
        bool puxando = etapa == Etapa.PuxarCera;
        zonaVerde.SetActive(puxando);
        marcador.gameObject.SetActive(puxando);
        textoPontos.gameObject.SetActive(puxando || etapa == Etapa.Concluido);

        // As etapas lá em cima: feita = verde, atual = azul, futura = branca
        for (int i = 0; i < passos.Length; i++)
        {
            bool feito = i < (int)etapa;
            bool atual = i == (int)etapa;
            passos[i].color = feito ? corPassoFeito : atual ? corPassoAtual : corPassoFuturo;
            foreach (TMP_Text t in passos[i].GetComponentsInChildren<TMP_Text>())
                t.color = feito || atual ? Color.white : corTextoPassoFuturo;
        }

        switch (etapa)
        {
            case Etapa.EspalharCera:
                textoMensagem.text = "Segure o mouse e espalhe a cera na pele";
                preenchimentoBarra.fillAmount = Progresso(1) / necessarioParaPassar;
                preenchimentoBarra.color = new Color(corCera.r, corCera.g, corCera.b);
                break;

            case Etapa.PuxarCera:
                textoMensagem.text = "Aperte espaço quando o marcador estiver na zona verde!";
                textoPontos.text = "Tira " + Mathf.Min(tiraAtual + 1, tiras) + "/" + tiras + "   Pontos: " + pontos;
                preenchimentoBarra.fillAmount = 0f;
                RectTransform zona = (RectTransform)zonaVerde.transform;
                zona.anchorMin = new Vector2(zonaCentro - zonaLargura / 2f, zona.anchorMin.y);
                zona.anchorMax = new Vector2(zonaCentro + zonaLargura / 2f, zona.anchorMax.y);
                marcador.anchorMin = new Vector2(PosicaoMarcador(), 0f);
                marcador.anchorMax = new Vector2(PosicaoMarcador(), 1f);
                break;

            case Etapa.Concluido:
                textoMensagem.text = "Pronto! Pontos: " + pontos;
                textoPontos.text = "Pontos: " + pontos;
                preenchimentoBarra.fillAmount = 1f;
                preenchimentoBarra.color = EstiloJogo.CorAcerto;
                break;
        }
    }
}
