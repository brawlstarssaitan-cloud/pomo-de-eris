using UnityEngine;

// Ajudantes para os minigames 3D (depilação, corte, bronzeamento):
// criar formas simples por código e descobrir onde o mouse encosta.
public static class Formas3D
{
    // Forma básica do Unity (cubo, cilindro, esfera...) sem collider, para não atrapalhar o mouse
    public static GameObject CriarObj(PrimitiveType tipo, Transform pai, Material material)
    {
        GameObject obj = GameObject.CreatePrimitive(tipo);
        Object.Destroy(obj.GetComponent<Collider>());
        obj.transform.SetParent(pai, false);
        obj.GetComponent<Renderer>().sharedMaterial = material;
        return obj;
    }

    // Igual à de cima, mas com uma cor só dela (dá para mudar a cor de cada uma separado)
    public static GameObject CriarObjCor(PrimitiveType tipo, Transform pai, Color cor)
    {
        GameObject obj = GameObject.CreatePrimitive(tipo);
        Object.Destroy(obj.GetComponent<Collider>());
        obj.transform.SetParent(pai, false);
        obj.GetComponent<Renderer>().material.color = cor;
        return obj;
    }

    // Material de uma cor, copiado do material padrão das formas (funciona no URP)
    public static Material MaterialDaCor(Color cor)
    {
        GameObject temporario = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Material material = new Material(temporario.GetComponent<Renderer>().sharedMaterial) { color = cor };
        Object.Destroy(temporario);
        return material;
    }

    // Onde o mouse encosta num plano (a pele, as costas...). Não precisa de collider:
    // é a conta de onde a "linha" que sai da câmera passando pelo mouse cruza o plano.
    public static bool MouseNoPlano(Camera camera, Vector3 normal, Vector3 pontoDoPlano, out Vector3 ponto)
    {
        Plane plano = new Plane(normal, pontoDoPlano);
        Ray raio = camera.ScreenPointToRay(Input.mousePosition);
        bool cruzou = plano.Raycast(raio, out float distancia);
        ponto = raio.GetPoint(distancia);
        return cruzou;
    }

    // Partículas de "pedacinhos" que caem (pelos, mechas de cabelo...). Não soltam nada sozinhas:
    // o minigame solta cada pedacinho com Emit, onde e quando quiser.
    public static ParticleSystem CriarPedacinhos(string nome, Material material, float vida,
                                                 float tamanhoMin, float tamanhoMax, float gravidade, int maximo)
    {
        GameObject go = new GameObject(nome);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var principal = ps.main;
        principal.playOnAwake = false;
        principal.loop = false;
        principal.startLifetime = vida;
        principal.startSpeed = 0f;
        principal.startSize = new ParticleSystem.MinMaxCurve(tamanhoMin, tamanhoMax);
        principal.gravityModifier = gravidade;
        principal.simulationSpace = ParticleSystemSimulationSpace.World;
        principal.maxParticles = maximo;
        var emissao = ps.emission;
        emissao.enabled = false;
        var forma = ps.shape;
        forma.enabled = false;

        // Esticadas na direção em que voam, parecem fiozinhos
        var rend = go.GetComponent<ParticleSystemRenderer>();
        rend.sharedMaterial = material;
        rend.renderMode = ParticleSystemRenderMode.Stretch;
        rend.lengthScale = 4f;
        ps.Play();
        return ps;
    }
}
