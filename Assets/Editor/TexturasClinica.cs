using UnityEngine;

// Desenhos das texturas da clínica, feitos por código.
// Cada função recebe um pixel (x, y) e devolve a cor dele.
// As imagens prontas ficam em Assets/Clinica/Texturas.
public static class TexturasClinica
{
    // Papel de parede (256 x 1024), de baixo para cima:
    // rodapé branco, lambri lilás com painéis, faixa branca, papel listrado rosa, moldura branca
    public static Color Parede(Vector2 p)
    {
        float u = p.x / 256f; // 0 a 1 na largura
        float v = p.y / 1024f; // 0 a 1 na altura
        Color branco = new Color(0.98f, 0.97f, 0.99f);
        Color sombra = new Color(0.84f, 0.80f, 0.88f);

        if (v < 0.035f) return v > 0.031f ? sombra : branco;               // rodapé
        if (v > 0.975f) return v < 0.979f ? sombra : branco;               // moldura do teto
        if (v >= 0.36f && v < 0.385f) return v < 0.365f ? sombra : branco; // faixa do meio

        if (v < 0.36f)
        {
            // Lambri: um painel em relevo (borda clara em cima/esquerda, escura embaixo/direita)
            bool dentroDoPainel = u > 0.1f && u < 0.9f && v > 0.075f && v < 0.32f;
            if (!dentroDoPainel) return new Color(0.77f, 0.72f, 0.89f);
            if (u < 0.115f || v > 0.305f) return new Color(0.86f, 0.82f, 0.95f);
            if (u > 0.885f || v < 0.09f) return new Color(0.66f, 0.60f, 0.80f);
            return new Color(0.80f, 0.75f, 0.91f);
        }

        // Papel de parede: 4 listras por pedaço, com bolinhas nas listras claras
        float listra = u * 4f - Mathf.Floor(u * 4f); // 0 a 1 dentro de cada listra
        if (listra < 0.02f || Mathf.Abs(listra - 0.5f) < 0.02f)
            return new Color(0.94f, 0.83f, 0.88f); // linha fina entre as listras
        if (listra >= 0.5f)
            return new Color(0.96f, 0.87f, 0.90f);

        Vector2 bolinha = new Vector2((Mathf.Floor(u * 4f) + 0.25f) * 64f, Mathf.Round(p.y / 48f) * 48f);
        if (Vector2.Distance(p, bolinha) < 4f)
            return new Color(0.95f, 0.80f, 0.86f);
        return new Color(0.98f, 0.91f, 0.93f);
    }

    // Piso (512 x 512): 8 fileiras de tábuas de madeira clara, com emendas desencontradas
    public static Color Piso(Vector2 p)
    {
        int fileira = Mathf.FloorToInt(p.y / 64f);
        float yNaFileira = p.y - fileira * 64f;

        float x = p.x + Desenho.Ruido(fileira, 7) * 512f; // cada fileira começa num ponto diferente
        int tabua = Mathf.FloorToInt(x / 256f);
        float xNaTabua = x - tabua * 256f;

        if (yNaFileira < 2f || xNaTabua < 2f)
            return new Color(0.55f, 0.42f, 0.32f); // emenda entre as tábuas

        // Cada tábua com um tom um pouco diferente, e um "veio" ondulado
        float tom = 0.9f + Desenho.Ruido(fileira, tabua) * 0.14f;
        float veio = Mathf.Sin(p.x * 0.08f + Desenho.Ruido(fileira, tabua + 3) * 6f + Mathf.Sin(p.y * 0.3f) * 1.5f) * 0.025f;
        Color madeira = new Color(0.88f, 0.75f, 0.59f) * (tom + veio);
        madeira.a = 1f;
        return madeira;
    }

    // Tapete (512 x 512): bordas creme e rosa, fundo lilás e um medalhão no meio
    public static Color Tapete(Vector2 p)
    {
        Color creme = new Color(0.97f, 0.93f, 0.86f);
        Color rosa = new Color(0.95f, 0.64f, 0.74f);

        float distanciaDaBorda = Mathf.Min(Mathf.Min(p.x, 512f - p.x), Mathf.Min(p.y, 512f - p.y));
        if (distanciaDaBorda < 14f) return creme;
        if (distanciaDaBorda < 40f) return rosa;
        if (distanciaDaBorda < 48f) return creme;

        Vector2 centro = new Vector2(256f, 256f);
        float distanciaDoCentro = Vector2.Distance(p, centro);
        if (distanciaDoCentro > 150f) return new Color(0.70f, 0.60f, 0.86f); // fundo lilás

        // Medalhão: anéis, uma "flor" de 8 pétalas e um miolo creme
        float petala = Mathf.Abs(Mathf.Sin(Mathf.Atan2(p.y - centro.y, p.x - centro.x) * 4f));
        if (distanciaDoCentro < 22f) return creme;
        if (distanciaDoCentro < 80f * (0.6f + 0.4f * petala)) return rosa;
        if (distanciaDoCentro > 135f) return creme;
        if (distanciaDoCentro > 110f) return rosa;
        if (distanciaDoCentro > 100f) return creme;
        return new Color(0.78f, 0.69f, 0.91f);
    }
}
