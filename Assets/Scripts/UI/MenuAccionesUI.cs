using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Agrupa los accesos del HUD sin alterar sus ventanas ni su disponibilidad.</summary>
public sealed class MenuAccionesUI : MonoBehaviour
{
    private readonly List<GameObject> grupos = new List<GameObject>();
    private GameObject lienzo;
    private Button boton;
    private RectTransform[] trazos;
    private TensionSystem pesca;
    public bool EstaAbierto { get; private set; }

    public static void Registrar(Component propietario, Button acceso, int posicion)
    {
        var menu = propietario.GetComponent<MenuAccionesUI>();
        if (menu == null) menu = propietario.gameObject.AddComponent<MenuAccionesUI>();
        // Cada acceso conserva el Canvas de su controlador, incluido el que se
        // reconstruye al viajar. El grupo evita competir con sus SetActive.
        var grupo = EstiloExpedicion.Rect(acceso.transform.parent, "Grupo acción " + posicion, 0, 0, 1, 1);
        acceso.transform.SetParent(grupo, false);
        ((RectTransform)acceso.transform).anchoredPosition = new Vector2(24, -90 - posicion * 66);
        menu.grupos.RemoveAll(g => g == null);
        menu.grupos.Add(grupo.gameObject);
        grupo.gameObject.SetActive(menu.EstaAbierto);
    }

    private void Awake()
    {
        pesca = GetComponent<TensionSystem>();
        lienzo = new GameObject("Canvas Menú de acciones", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        lienzo.transform.SetParent(transform, false);
        var canvas = lienzo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 97;
        var escala = lienzo.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1280, 720);
        escala.matchWidthOrHeight = .5f;
        boton = EstiloExpedicion.Accion(lienzo.transform, "Alternar menú de acciones", "", 0, 1, 0, 1, Alternar);
        var rect = (RectTransform)boton.transform;
        rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(24, -24);
        rect.sizeDelta = new Vector2(58, 58);
        trazos = new RectTransform[3];
        for (int i = 0; i < trazos.Length; i++)
        {
            var trazo = EstiloExpedicion.Panel(rect, "Trazo " + i, EstiloExpedicion.Papel, .24f, .5f, .76f, .5f);
            trazo.rectTransform.sizeDelta = new Vector2(0, 3);
            trazos[i] = trazo.rectTransform;
        }
        AplicarEstado();
    }

    private bool Disponible => (pesca == null || pesca.PuedeCambiarCana) &&
        PerfilJugador.IntentarNormalizarNombre(PerfilJugador.NombreJugador, out _);

    private void Update()
    {
        bool disponible = Disponible;
        if (boton.gameObject.activeSelf != disponible) boton.gameObject.SetActive(disponible);
        if (!disponible && EstaAbierto) Cerrar();
    }

    public void Alternar()
    {
        if (!Disponible) return;
        EstaAbierto = !EstaAbierto;
        AplicarEstado();
    }

    public void Cerrar()
    {
        EstaAbierto = false;
        AplicarEstado();
    }

    private void AplicarEstado()
    {
        foreach (var grupo in grupos) if (grupo != null) grupo.SetActive(EstaAbierto);
        for (int i = 0; i < trazos.Length; i++)
        {
            trazos[i].gameObject.SetActive(!EstaAbierto || i != 1);
            trazos[i].anchoredPosition = new Vector2(0, EstaAbierto ? 0 : (1 - i) * 10);
            trazos[i].localRotation = Quaternion.Euler(0, 0, EstaAbierto ? (i == 0 ? 45 : -45) : 0);
        }
    }

    private void OnEnable() { if (lienzo != null) lienzo.SetActive(true); }
    private void OnDisable() { Cerrar(); if (lienzo != null) lienzo.SetActive(false); }
    private void OnDestroy() { if (lienzo != null) Destroy(lienzo); }
}
