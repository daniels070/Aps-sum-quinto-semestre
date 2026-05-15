using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Controlador central do jogo local sem Photon.
/// Cria plataforma, câmera, jogadores e toda a UI por código.
/// Adicione este script a um GameObject vazio na cena e pressione Play.
/// </summary>
public class GameController : MonoBehaviour
{
    // ── Configurações ──────────────────────────────────────────────────────
    private readonly Color ColP1       = new Color(0.22f, 0.45f, 1.00f);
    private readonly Color ColP2       = new Color(1.00f, 0.25f, 0.20f);
    private readonly Color ColPlatform = new Color(0.30f, 0.62f, 0.30f);
    private readonly Color ColBorda    = new Color(0.95f, 0.95f, 0.95f);
    private readonly Color ColCeu      = new Color(0.40f, 0.76f, 0.96f);

    private readonly Vector3 Spawn1 = new Vector3(-3.5f, 1.5f, 0f);
    private readonly Vector3 Spawn2 = new Vector3( 3.5f, 1.5f, 0f);
    private const float FallY = -1.2f;
    private const float PlatSize = 9f;

    // ── Estado ─────────────────────────────────────────────────────────────
    private enum Fase { Menu, Jogo, Vitoria }
    private Fase _fase = Fase.Menu;

    private GameObject _p1, _p2;
    private PlayerController _ctrl1, _ctrl2;
    private int _score1, _score2;
    private bool _esperando;

    // ── UI ─────────────────────────────────────────────────────────────────
    private GameObject _menuPanel, _jogoPanel, _vitoriaPanel;
    private Text _txtScore1, _txtScore2;
    private Text _txtVitoria, _txtPlacar;

    // ══════════════════════════════════════════════════════════════════════
    void Start()
    {
        CriaEventSystem();
        ConfiguraCamera();
        ConfiguraLuz();
        CriaPlataforma();
        CriaJogadores();
        CriaUI();
        MostrarMenu();
    }

    // ── Evento system (necessário para botões) ─────────────────────────────
    void CriaEventSystem()
    {
        if (FindObjectOfType<EventSystem>() != null) return;
        var go = new GameObject("EventSystem");
        go.AddComponent<EventSystem>();
        go.AddComponent<StandaloneInputModule>();
    }

    // ── Câmera ─────────────────────────────────────────────────────────────
    void ConfiguraCamera()
    {
        var cam = Camera.main;
        cam.transform.position = new Vector3(0f, 9f, -9f);
        cam.transform.rotation = Quaternion.Euler(38f, 0f, 0f);
        cam.backgroundColor    = ColCeu;
        cam.clearFlags         = CameraClearFlags.SolidColor;
    }

    // ── Iluminação ─────────────────────────────────────────────────────────
    void ConfiguraLuz()
    {
        var luz = FindObjectOfType<Light>();
        if (luz == null) return;
        luz.type      = LightType.Directional;
        luz.intensity = 1.3f;
        luz.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    // ── Plataforma ─────────────────────────────────────────────────────────
    void CriaPlataforma()
    {
        // Base verde
        var plat = CuboPrim("Plataforma", Vector3.zero, new Vector3(PlatSize, 0.5f, PlatSize), ColPlatform);
        plat.layer = 0;

        // Bordas brancas (visuais)
        float h = 0.28f;
        float meio = PlatSize / 2f;
        CuboPrim("B_N", new Vector3(0, h, meio),       new Vector3(PlatSize, 0.05f, 0.15f), ColBorda, false);
        CuboPrim("B_S", new Vector3(0, h, -meio),      new Vector3(PlatSize, 0.05f, 0.15f), ColBorda, false);
        CuboPrim("B_L", new Vector3(meio, h, 0),       new Vector3(0.15f, 0.05f, PlatSize), ColBorda, false);
        CuboPrim("B_O", new Vector3(-meio, h, 0),      new Vector3(0.15f, 0.05f, PlatSize), ColBorda, false);

        // Centro (linha divisória)
        CuboPrim("Centro", new Vector3(0, h, 0), new Vector3(0.08f, 0.05f, PlatSize), new Color(0.9f, 0.85f, 0.7f), false);
    }

    GameObject CuboPrim(string nome, Vector3 pos, Vector3 escala, Color cor, bool colisao = true)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nome;
        go.transform.position   = pos;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().material = MatCor(cor);
        if (!colisao) Destroy(go.GetComponent<Collider>());
        return go;
    }

    Material MatCor(Color cor)
    {
        var m = new Material(Shader.Find("Standard"));
        m.color = cor;
        return m;
    }

    // ── Jogadores ──────────────────────────────────────────────────────────
    void CriaJogadores()
    {
        _p1 = CriaCuboJogador("Jogador1", ColP1, 1);
        _p2 = CriaCuboJogador("Jogador2", ColP2, 2);
        _ctrl1 = _p1.GetComponent<PlayerController>();
        _ctrl2 = _p2.GetComponent<PlayerController>();
        _p1.SetActive(false);
        _p2.SetActive(false);
    }

    GameObject CriaCuboJogador(string nome, Color cor, int id)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nome;
        go.transform.localScale = Vector3.one * 0.75f;
        go.tag = "Player";
        go.GetComponent<Renderer>().material = MatCor(cor);

        var rb = go.AddComponent<Rigidbody>();
        rb.mass = 1f;

        var ctrl = go.AddComponent<PlayerController>();
        ctrl.playerID = id;
        return go;
    }

    void PosicionaJogadores()
    {
        Reposiciona(_p1, Spawn1);
        Reposiciona(_p2, Spawn2);
    }

    void Reposiciona(GameObject p, Vector3 pos)
    {
        var rb = p.GetComponent<Rigidbody>();
        rb.velocity        = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        p.transform.position = pos;
        p.transform.rotation = Quaternion.identity;
    }

    // ── Loop principal ─────────────────────────────────────────────────────
    void Update()
    {
        if (_fase != Fase.Jogo || _esperando) return;

        bool p1Caiu = _p1.transform.position.y < FallY;
        bool p2Caiu = _p2.transform.position.y < FallY;

        if (p1Caiu || p2Caiu)
        {
            _ctrl1.Activate(false);
            _ctrl2.Activate(false);

            if (p1Caiu && !p2Caiu) RegistraVitoria(2);
            else if (p2Caiu && !p1Caiu) RegistraVitoria(1);
            else RegistraVitoria(0); // empate (caíram juntos)
        }
    }

    void RegistraVitoria(int vencedor)
    {
        _esperando = true;
        if (vencedor == 1) _score1++;
        else if (vencedor == 2) _score2++;
        StartCoroutine(MostrarVitoriaDepois(vencedor));
    }

    IEnumerator MostrarVitoriaDepois(int vencedor)
    {
        yield return new WaitForSeconds(0.6f);

        string msg = vencedor == 0
            ? "EMPATE!"
            : $"JOGADOR  {vencedor}  VENCEU!";

        _txtVitoria.text = msg;
        _txtVitoria.color = vencedor == 1 ? ColP1 : (vencedor == 2 ? ColP2 : Color.yellow);
        _txtPlacar.text = $"Placar:   J1 {_score1}  ×  {_score2} J2";

        _fase = Fase.Vitoria;
        _menuPanel.SetActive(false);
        _jogoPanel.SetActive(false);
        _vitoriaPanel.SetActive(true);
    }

    // ── Transições de tela ─────────────────────────────────────────────────
    void MostrarMenu()
    {
        _fase = Fase.Menu;
        _p1.SetActive(false);
        _p2.SetActive(false);
        _menuPanel.SetActive(true);
        _jogoPanel.SetActive(false);
        _vitoriaPanel.SetActive(false);
    }

    void IniciarJogo()
    {
        _score1 = 0;
        _score2 = 0;
        IniciarRodada();
    }

    void IniciarRodada()
    {
        _esperando = false;
        _fase = Fase.Jogo;

        _p1.SetActive(true);
        _p2.SetActive(true);
        PosicionaJogadores();
        _ctrl1.Activate(true);
        _ctrl2.Activate(true);

        _menuPanel.SetActive(false);
        _jogoPanel.SetActive(true);
        _vitoriaPanel.SetActive(false);

        AtualizaHUD();
    }

    void AtualizaHUD()
    {
        _txtScore1.text = $"J1  {_score1}";
        _txtScore2.text = $"{_score2}  J2";
    }

    // ══════════════════════════════════════════════════════════════════════
    // ── UI criada inteiramente por código ─────────────────────────────────
    // ══════════════════════════════════════════════════════════════════════
    void CriaUI()
    {
        // Canvas raiz
        var canvasGo = new GameObject("Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        canvasGo.AddComponent<GraphicRaycaster>();

        _menuPanel    = CriaMenuPanel(canvasGo);
        _jogoPanel    = CriaJogoPanel(canvasGo);
        _vitoriaPanel = CriaVitoriaPanel(canvasGo);
    }

    // ─── MENU ───────────────────────────────────────────────────────────────
    GameObject CriaMenuPanel(GameObject canvas)
    {
        var panel = PainelFundo(canvas, new Color(0f, 0f, 0f, 0.72f));
        panel.name = "MenuPanel";

        // Título
        CriaTxt(panel, "APS  SUMO", 62, FontStyle.Bold, Color.white,
            new Vector2(0f, 130f), new Vector2(700f, 90f));

        // Subtítulo
        CriaTxt(panel, "Jogo de Sumo Local — 2 Jogadores", 22, FontStyle.Italic,
            new Color(0.85f, 0.85f, 0.85f), new Vector2(0f, 55f), new Vector2(700f, 40f));

        // Botão Jogar
        CriaBotao(panel, "JOGAR", new Vector2(0f, -30f), new Vector2(280f, 65f),
            new Color(0.15f, 0.65f, 0.25f), () => IniciarJogo());

        // Controles
        string ctrl =
            "<b>Jogador 1</b>  —  W A S D  |  Espaço: pular  |  Shift Esq: dash\n" +
            "<b>Jogador 2</b>  —  ↑ ↓ ← →  |  Shift Dir: pular  |  Ctrl Dir: dash";
        var txt = CriaTxt(panel, ctrl, 18, FontStyle.Normal,
            new Color(0.75f, 0.75f, 0.75f), new Vector2(0f, -145f), new Vector2(780f, 70f));
        txt.alignment = TextAnchor.MiddleCenter;

        return panel;
    }

    // ─── HUD DO JOGO ────────────────────────────────────────────────────────
    GameObject CriaJogoPanel(GameObject canvas)
    {
        var panel = new GameObject("JogoPanel");
        panel.transform.SetParent(canvas.transform, false);
        var rt = panel.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;

        // Barra de placar no topo
        var barra = PainelFundoRect(panel, new Color(0f, 0f, 0f, 0.55f),
            new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, -60f));

        _txtScore1 = CriaTxt(barra, "J1  0", 28, FontStyle.Bold, ColP1,
            new Vector2(-250f, 0f), new Vector2(260f, 50f));
        _txtScore1.alignment = TextAnchor.MiddleRight;

        CriaTxt(barra, "VS", 22, FontStyle.Bold, Color.white,
            new Vector2(0f, 0f), new Vector2(80f, 50f));

        _txtScore2 = CriaTxt(barra, "0  J2", 28, FontStyle.Bold, ColP2,
            new Vector2(250f, 0f), new Vector2(260f, 50f));
        _txtScore2.alignment = TextAnchor.MiddleLeft;

        // Dica de controles pequena
        string dica = "J1: WASD + Espaço + Shift   |   J2: Setas + Shift Dir + Ctrl Dir";
        var dicaTxt = CriaTxt(panel, dica, 14, FontStyle.Italic, new Color(1,1,1,0.5f),
            new Vector2(0f, -680f), new Vector2(900f, 28f));
        dicaTxt.alignment = TextAnchor.MiddleCenter;

        return panel;
    }

    // ─── VITÓRIA ────────────────────────────────────────────────────────────
    GameObject CriaVitoriaPanel(GameObject canvas)
    {
        var panel = PainelFundo(canvas, new Color(0f, 0f, 0f, 0.78f));
        panel.name = "VitoriaPanel";

        _txtVitoria = CriaTxt(panel, "", 58, FontStyle.Bold, Color.white,
            new Vector2(0f, 100f), new Vector2(850f, 90f));

        _txtPlacar = CriaTxt(panel, "", 30, FontStyle.Normal, new Color(0.9f, 0.9f, 0.9f),
            new Vector2(0f, 10f), new Vector2(600f, 50f));

        CriaBotao(panel, "PRÓXIMA RODADA", new Vector2(0f, -80f), new Vector2(320f, 60f),
            new Color(0.15f, 0.55f, 0.85f), () => IniciarRodada());

        CriaBotao(panel, "MENU PRINCIPAL", new Vector2(0f, -160f), new Vector2(320f, 60f),
            new Color(0.4f, 0.4f, 0.4f), () => MostrarMenu());

        return panel;
    }

    // ─── Helpers de UI ──────────────────────────────────────────────────────
    GameObject PainelFundo(GameObject parent, Color cor)
    {
        var go = new GameObject("Panel");
        go.transform.SetParent(parent.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        var img = go.AddComponent<Image>();
        img.color = cor;
        return go;
    }

    GameObject PainelFundoRect(GameObject parent, Color cor,
        Vector2 anchorMin, Vector2 anchorMax, Vector2 tamanho)
    {
        var go = new GameObject("BarraPanel");
        go.transform.SetParent(parent.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
        rt.sizeDelta = new Vector2(0f, Mathf.Abs(tamanho.y));
        rt.anchoredPosition = new Vector2(0f, tamanho.y / 2f);
        var img = go.AddComponent<Image>();
        img.color = cor;
        return go;
    }

    Text CriaTxt(GameObject parent, string conteudo, int tamanho,
        FontStyle estilo, Color cor, Vector2 pos, Vector2 dim)
    {
        var go = new GameObject("Txt");
        go.transform.SetParent(parent.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = dim;
        var txt = go.AddComponent<Text>();
        txt.text      = conteudo;
        txt.font      = Resources.GetBuiltinResource<Font>("Arial.ttf");
        txt.fontSize  = tamanho;
        txt.fontStyle = estilo;
        txt.color     = cor;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.supportRichText = true;
        return txt;
    }

    void CriaBotao(GameObject parent, string label, Vector2 pos, Vector2 dim,
        Color corFundo, UnityEngine.Events.UnityAction acao)
    {
        var go = new GameObject("Btn_" + label);
        go.transform.SetParent(parent.transform, false);
        var rt = go.AddComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = dim;

        var img = go.AddComponent<Image>();
        img.color = corFundo;

        var btn = go.AddComponent<Button>();
        btn.targetGraphic = img;

        // Efeito hover
        var colors = btn.colors;
        colors.highlightedColor = new Color(
            Mathf.Min(corFundo.r + 0.15f, 1f),
            Mathf.Min(corFundo.g + 0.15f, 1f),
            Mathf.Min(corFundo.b + 0.15f, 1f));
        colors.pressedColor = new Color(
            Mathf.Max(corFundo.r - 0.15f, 0f),
            Mathf.Max(corFundo.g - 0.15f, 0f),
            Mathf.Max(corFundo.b - 0.15f, 0f));
        btn.colors = colors;

        btn.onClick.AddListener(acao);

        // Texto do botão
        CriaTxt(go, label, 22, FontStyle.Bold, Color.white, Vector2.zero, dim);
    }
}
