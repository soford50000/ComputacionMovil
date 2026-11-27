using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class PerfilJugador
{
    private const string ClaveFoto = "RoadToAmazonas.FotoPerfil.v1";
    private GameObject lienzoPerfil, panelPerfil;
    private Button accesoPerfil;
    private Text nombrePerfil, nombreAcceso, numeroCapturas, numeroEspecies;
    private Image retratoPerfil, retratoAcceso;
    private ScrollRect listaPerfil;
    private readonly List<PezData> especiesPerfil = new List<PezData>();
    private readonly List<Button> opcionesFoto = new List<Button>();
    private enum Filtro { Todas, Capturadas, Pendientes }
    private Filtro filtro;
    private bool viendoFotos, compacto;
    private RectTransform panel, cabecera, identidad, estadisticas, acciones, filtros;
    private Button botonRecords, botonFotos;
    private readonly List<Button> botonesFiltro = new List<Button>();
    private Image filaElegida;
    private Color colorFilaAnterior;
    private Text detalleElegido;
    private Sprite redondo, medallon, pezIcono, libroIcono;
    private static readonly Color Oceano = EstiloExpedicion.Hex("103747"), Mar = EstiloExpedicion.Hex("006C70"),
        Agua = EstiloExpedicion.Hex("E9F3F2"), Tinta = EstiloExpedicion.Hex("133C49"), Secundario = EstiloExpedicion.Hex("465F67"),
        Oro = EstiloExpedicion.Hex("865600"), Bronce = EstiloExpedicion.Hex("F3CD82"), Espuma = EstiloExpedicion.Hex("B2E7DE");
    public bool EstaAbierto => panelPerfil != null && panelPerfil.activeSelf;

    private void Update()
    {
        bool disponible = !pendiente && (pesca == null || pesca.PuedeCambiarCana);
        if (accesoPerfil != null && accesoPerfil.gameObject.activeSelf != disponible)
            accesoPerfil.gameObject.SetActive(disponible);
        if (EstaAbierto && compacto != (panel.rect.width < 790)) DistribuirPerfil();
        if (!disponible && EstaAbierto) CerrarPerfil();
    }

    private void CargarEspeciesPerfil()
    {
        especiesPerfil.Clear();
        var gestor = GetComponent<FisheryManager>();
        if (gestor == null) return;
        AgregarEspecies(gestor.todosLosPeces);
        if (gestor.ZonaInicial != null) AgregarEspecies(gestor.ZonaInicial.especiesDeEstaZona);
        if (gestor.ZonaSanAndres != null) AgregarEspecies(gestor.ZonaSanAndres.especiesDeEstaZona);
        especiesPerfil.Sort((a, b) =>
        {
            bool tieneA = CatalogoManager.CantidadCapturada(a) > 0;
            bool tieneB = CatalogoManager.CantidadCapturada(b) > 0;
            return tieneA != tieneB ? tieneB.CompareTo(tieneA) :
                string.Compare(a.nombreEspecie, b.nombreEspecie, System.StringComparison.CurrentCulture);
        });
    }

    private void AgregarEspecies(IEnumerable<PezData> peces)
    {
        if (peces == null) return;
        foreach (var pez in peces)
            if (pez != null && !especiesPerfil.Exists(p => p.name == pez.name)) especiesPerfil.Add(pez);
    }

    private static readonly string[] Fotos = { "Rio", "Canoa", "Selva", "Arrecife", "Playa", "Isla" };
    private readonly Sprite[] retratos = new Sprite[Fotos.Length];

    public bool SeleccionarFoto(string id)
    {
        int indice = System.Array.IndexOf(Fotos, id);
        if (indice < 0 || retratos[indice] == null) return false;
        PlayerPrefs.SetString(ClaveFoto, id);
        PlayerPrefs.Save();
        ActualizarIdentidad();
        return true;
    }

    private void ActualizarIdentidad()
    {
        nombrePerfil.text = NombreJugador;
        nombreAcceso.text = NombreJugador + "\nMi perfil";
        int indice = Mathf.Max(0, System.Array.IndexOf(Fotos, PlayerPrefs.GetString(ClaveFoto, "")));
        retratoPerfil.sprite = retratoAcceso.sprite = retratos[indice];
        for (int i = 0; i < opcionesFoto.Count; i++)
        {
            opcionesFoto[i].interactable = i != indice;
            opcionesFoto[i].image.color = i == indice ? Bronce : Agua;
        }
    }

    private void LimpiarLista()
    {
        foreach (Transform hijo in listaPerfil.content)
        {
            hijo.gameObject.SetActive(false);
            Destroy(hijo.gameObject);
        }
        opcionesFoto.Clear();
        filaElegida = null;
        detalleElegido = null;
        listaPerfil.StopMovement();
        listaPerfil.verticalNormalizedPosition = 1;
    }

    public void AbrirPerfil()
    {
        if (pendiente || !isActiveAndEnabled || (pesca != null && !pesca.PuedeCambiarCana)) return;
        CargarEspeciesPerfil();
        panelPerfil.SetActive(true);
        filtro = Filtro.Todas;
        CrearFilasPerfil();
        ActualizarIdentidad();
        listaPerfil.verticalNormalizedPosition = 1;
        BloquearPesca();
    }

    public void CerrarPerfil()
    {
        if (!EstaAbierto) return;
        panelPerfil.SetActive(false);
        RestaurarPesca();
    }

    private void ConstruirPerfil()
    {
        lienzoPerfil = new GameObject("Canvas Perfil", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        lienzoPerfil.transform.SetParent(transform, false);
        var canvas = lienzoPerfil.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var escala = lienzoPerfil.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1280, 720);
        escala.matchWidthOrHeight = .5f;
        accesoPerfil = EstiloExpedicion.Accion(lienzoPerfil.transform, "Abrir perfil", "", 0, 1, 0, 1, AbrirPerfil);
        var rect = (RectTransform)accesoPerfil.transform;
        rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(24, -222);
        rect.sizeDelta = new Vector2(250, 58);
        nombreAcceso = accesoPerfil.GetComponentInChildren<Text>();
        nombreAcceso.supportRichText = false;
        EstiloExpedicion.Ubicar(nombreAcceso.rectTransform, .25f, .08f, .97f, .92f);
        retratoAcceso = CrearRetrato(accesoPerfil.transform, "Foto de acceso", .02f, .08f, .24f, .92f);
        accesoPerfil.gameObject.SetActive(!pendiente);
        MenuAccionesUI.Registrar(this, accesoPerfil, 3);

        panelPerfil = EstiloExpedicion.Panel(lienzoPerfil.transform, "Mi perfil", EstiloExpedicion.Velo, 0, 0, 1, 1).gameObject;
        redondo = Recurso("Tarjeta");
        medallon = Recurso("Medallon");
        pezIcono = Recurso("Pez");
        libroIcono = Recurso("Cuaderno");
        var fondo = Superficie(panelPerfil.transform, "Cuaderno del pescador", Agua);
        panel = fondo.rectTransform;
        EstiloExpedicion.Ubicar(panel, .025f, .035f, .975f, .965f);
        EstiloExpedicion.PrepararModal(panelPerfil, panel);
        cabecera = Superficie(panel, "Cabecera", Oceano).rectTransform;
        identidad = EstiloExpedicion.Rect(cabecera, "Identidad", 0, 0, 1, 1);
        var aro = Superficie(identidad, "Medallón de latón", Bronce);
        aro.sprite = medallon;
        aro.type = Image.Type.Simple;
        Fijo(aro.rectTransform, 0, 0, 78, 78);
        var mascara = Superficie(aro.transform, "Recorte circular", Color.white);
        mascara.sprite = medallon;
        mascara.type = Image.Type.Simple;
        Margen(mascara.rectTransform, 3);
        mascara.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        retratoPerfil = CrearRetrato(mascara.transform, "Foto de perfil", 0, 0, 1, 1);
        for (int i = 0; i < Fotos.Length; i++)
            retratos[i] = Resources.Load<Sprite>("FotosPerfil/" + Fotos[i]);
        var titulo = Dato(identidad, "Título", "Mi perfil", 19, Espuma);
        Banda(titulo.rectTransform, 94, 0, 0, 24);
        nombrePerfil = Dato(identidad, "Nombre del pescador", "", 34, Color.white);
        nombrePerfil.supportRichText = false;
        Banda(nombrePerfil.rectTransform, 94, 0, 24, 50);
        var cierre = BotonPerfil(cabecera, "Cerrar perfil", "×", Oceano, Color.white, CerrarPerfil);
        Derecha((RectTransform)cierre.transform, 6, 6, 44, 44);
        cierre.GetComponentInChildren<Text>().fontSize = 32;
        estadisticas = EstiloExpedicion.Rect(cabecera, "Estadísticas", 0, 0, 1, 1);
        numeroCapturas = Estadistica(0, "Capturas", pezIcono);
        numeroEspecies = Estadistica(1, "Especies", libroIcono);

        acciones = EstiloExpedicion.Rect(panel, "Vistas del perfil", 0, 0, 1, 1);
        botonRecords = BotonPerfil(acciones, "Ver récords", "Mis récords", Mar, Color.white, CrearFilasPerfil);
        botonFotos = BotonPerfil(acciones, "Ver fotos", "Cambiar foto", Agua, Tinta, MostrarFotos);
        Fijo((RectTransform)botonRecords.transform, 0, 0, 142, 44);
        Fijo((RectTransform)botonFotos.transform, 150, 0, 146, 44);
        filtros = EstiloExpedicion.Rect(panel, "Filtros de especies", 0, 0, 1, 1);
        string[] nombres = { "Todas", "Capturadas", "Sin capturar" };
        for (int i = 0; i < nombres.Length; i++)
        {
            Filtro valor = (Filtro)i;
            var boton = BotonPerfil(filtros, nombres[i], nombres[i], Agua, Tinta, () => { filtro = valor; CrearFilasPerfil(); });
            EstiloExpedicion.Ubicar((RectTransform)boton.transform, i / 3f + .004f, 0, (i + 1) / 3f - .004f, 1);
            botonesFiltro.Add(boton);
        }

        var area = EstiloExpedicion.Rect(panel, "Capturas por especie", 0, 0, 1, 1);
        area.gameObject.AddComponent<Image>().color = Color.clear;
        listaPerfil = area.gameObject.AddComponent<ScrollRect>();
        listaPerfil.horizontal = false;
        listaPerfil.movementType = ScrollRect.MovementType.Clamped;
        area.gameObject.AddComponent<RectMask2D>();
        listaPerfil.viewport = area;
        var contenido = EstiloExpedicion.Rect(area, "Especies del perfil", 0, 1, 1, 1);
        contenido.pivot = Vector2.up;
        var layout = contenido.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 8;
        layout.childControlHeight = layout.childControlWidth = true;
        layout.childForceExpandHeight = false;
        contenido.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        listaPerfil.content = contenido;
        panelPerfil.SetActive(false);
        ActualizarIdentidad();
    }

    private void DistribuirPerfil()
    {
        compacto = panel.rect.width < 790;
        int altura = compacto ? 190 : 112;
        Banda(cabecera, 12, 12, 12, altura);
        if (compacto)
        {
            Banda(identidad, 16, 54, 10, 78);
            Banda(estadisticas, 16, 16, 98, 80);
        }
        else
        {
            EstiloExpedicion.Ubicar(identidad, 0, .5f, .48f, .5f);
            identidad.offsetMin = new Vector2(20, -39);
            identidad.offsetMax = new Vector2(-10, 39);
            EstiloExpedicion.Ubicar(estadisticas, .48f, .5f, 1, .5f);
            estadisticas.offsetMin = new Vector2(0, -40);
            estadisticas.offsetMax = new Vector2(-60, 40);
        }
        int y = altura + 22;
        Banda(acciones, 18, 18, y, 44);
        if (compacto) Banda(filtros, 18, 18, y + 50, 40);
        else
        {
            filtros.anchorMin = filtros.anchorMax = Vector2.one;
            filtros.pivot = Vector2.one;
            filtros.sizeDelta = new Vector2(355, 44);
            filtros.anchoredPosition = new Vector2(-18, -y);
        }
        var area = listaPerfil.viewport;
        EstiloExpedicion.Ubicar(area, 0, 0, 1, 1);
        area.offsetMin = new Vector2(18, 16);
        area.offsetMax = new Vector2(-18, -(y + (compacto && !viendoFotos ? 99 : 54)));
    }

    private Text Estadistica(int i, string etiqueta, Sprite icono)
    {
        var caja = Superficie(estadisticas, etiqueta, EstiloExpedicion.Hex("1C4B59"));
        EstiloExpedicion.Ubicar(caja.rectTransform, i * .5f + .006f, 0, (i + 1) * .5f - .006f, 1);
        var imagen = CrearRetrato(caja.transform, "Icono " + etiqueta, .05f, .54f, .19f, .91f);
        imagen.sprite = icono;
        imagen.color = Espuma;
        var rotulo = Dato(caja.transform, "Etiqueta", etiqueta, 18, Color.white);
        EstiloExpedicion.Ubicar(rotulo.rectTransform, .22f, .55f, .96f, .97f);
        var numero = Dato(caja.transform, "Total " + etiqueta, "", 27, Color.white);
        numero.fontStyle = FontStyle.Bold;
        EstiloExpedicion.Ubicar(numero.rectTransform, .22f, .21f, .97f, .61f);
        return numero;
    }

    private void ModoFotos(bool fotos)
    {
        viendoFotos = fotos;
        filtros.gameObject.SetActive(!fotos);
        Marcar(botonRecords, !fotos);
        Marcar(botonFotos, fotos);
        DistribuirPerfil();
        LimpiarLista();
    }

    private void MostrarFotos()
    {
        ModoFotos(true);
        var galeria = EstiloExpedicion.Rect(listaPerfil.content, "Catálogo de fotos", 0, 1, 1, 1);
        galeria.gameObject.SetActive(false);
        var grid = galeria.gameObject.AddComponent<GridLayoutGroup>();
        grid.spacing = new Vector2(12, 12);
        grid.childAlignment = TextAnchor.UpperCenter;
        var columnas = galeria.gameObject.AddComponent<CuadriculaExpedicion>();
        columnas.AnchoPreferido = 230;
        columnas.MaximoColumnas = 3;
        columnas.CeldasCuadradas = true;
        for (int i = 0; i < Fotos.Length; i++)
        {
            string id = Fotos[i];
            var tarjeta = Superficie(galeria, "Elegir " + id, Agua);
            var imagen = CrearRetrato(tarjeta.transform, "Vista previa", 0, 0, 1, 1);
            Margen(imagen.rectTransform, 5);
            imagen.sprite = retratos[i];
            var boton = Pulsable(tarjeta);
            boton.onClick.AddListener(() => SeleccionarFoto(id));
            boton.onClick.AddListener(SonidosJuego.PulsarBoton);
            opcionesFoto.Add(boton);
        }
        galeria.gameObject.SetActive(true);
        ActualizarIdentidad();
    }

    private void CrearFilasPerfil()
    {
        ModoFotos(false);
        long total = 0;
        int descubiertas = 0, visibles = 0;
        for (int i = 0; i < botonesFiltro.Count; i++) Marcar(botonesFiltro[i], (int)filtro == i);
        foreach (var pez in especiesPerfil)
        {
            int cantidad = CatalogoManager.CantidadCapturada(pez);
            bool antiguo = CatalogoManager.ConteoEsMinimo(pez);
            total += cantidad;
            if (cantidad > 0) descubiertas++;
            if ((filtro == Filtro.Capturadas && cantidad == 0) || (filtro == Filtro.Pendientes && cantidad > 0)) continue;
            CrearTarjeta(pez, cantidad, antiguo);
            visibles++;
        }
        numeroCapturas.text = total.ToString("N0");
        numeroEspecies.text = descubiertas + " / " + especiesPerfil.Count;
        if (visibles == 0)
        {
            var vacia = Fila("Lista vacía", Color.white);
            var aviso = Dato(vacia.transform, "Estado", filtro == Filtro.Capturadas ? "Tus especies aparecerán aquí al pescar." :
                "Has capturado todas las especies.", 20, Secundario);
            aviso.alignment = TextAnchor.MiddleCenter;
        }
    }

    private void CrearTarjeta(PezData pez, int cantidad, bool minimo)
    {
        bool capturada = cantidad > 0;
        var fila = Fila("Capturas " + pez.name, capturada ? Color.white : EstiloExpedicion.Hex("DCE8E8"));
        var baseFoto = Superficie(fila.transform, "Miniatura", capturada ? Agua : EstiloExpedicion.Hex("D0DFE0"));
        Fijo(baseFoto.rectTransform, 10, 8, 60, 60);
        var imagen = CrearRetrato(baseFoto.transform, "Pez", .06f, .06f, .94f, .94f);
        imagen.sprite = pez.foto != null ? pez.foto : pezIcono;
        if (!capturada && pez.foto != null)
            imagen.material = CatalogoManager.Instance.MaterialSilueta;
        imagen.color = capturada && pez.foto != null ? Color.white : Secundario;
        var especie = Dato(fila.transform, "Especie", pez.nombreEspecie, 23, capturada ? Tinta : Secundario);
        especie.fontStyle = capturada ? FontStyle.Bold : FontStyle.Normal;
        Banda(especie.rectTransform, 84, 142, 6, 37);
        var contador = Dato(fila.transform, "Cantidad", cantidad + (minimo ? "*" : "") + (cantidad == 1 ? " captura" : " capturas"), 18, Secundario);
        Banda(contador.rectTransform, 84, 142, 42, 26);
        float record = CatalogoManager.PesoRecord(pez);
        var marca = Dato(fila.transform, "Récord de peso", record >= 0 ? $"Récord\n{record:0.##} kg" : "Sin marca",
            record >= 0 ? 21 : 18, record >= 0 ? Oro : Secundario);
        marca.alignment = TextAnchor.MiddleRight;
        if (record >= 0) marca.fontStyle = FontStyle.Bold;
        Derecha(marca.rectTransform, 15, 5, 126, 66);
        var detalle = Dato(fila.transform, "Detalle", capturada ? "Hábitat · " + (string.IsNullOrWhiteSpace(pez.habitat) ? "Sin registrar" : pez.habitat) :
            "Captura esta especie para registrar su peso.", 18, Tinta);
        Banda(detalle.rectTransform, 16, 16, 76, 38);
        detalle.gameObject.SetActive(false);
        var boton = Pulsable(fila);
        boton.onClick.AddListener(() => SeleccionarFila(fila, detalle));
    }

    private void SeleccionarFila(Image fila, Text detalle)
    {
        bool cerrar = fila == filaElegida;
        if (filaElegida != null)
        {
            filaElegida.color = colorFilaAnterior;
            filaElegida.GetComponent<LayoutElement>().preferredHeight = 76;
            detalleElegido.gameObject.SetActive(false);
            filaElegida = null;
        }
        if (cerrar) return;
        filaElegida = fila;
        detalleElegido = detalle;
        colorFilaAnterior = fila.color;
        fila.color = Espuma;
        fila.GetComponent<LayoutElement>().preferredHeight = 120;
        detalle.gameObject.SetActive(true);
    }

    private Image Fila(string nombre, Color color)
    {
        var imagen = Superficie(listaPerfil.content, nombre, color);
        imagen.gameObject.AddComponent<LayoutElement>().preferredHeight = 76;
        return imagen;
    }

    private static Sprite Recurso(string nombre) => Resources.Load<Sprite>("Interfaz/Perfil/" + nombre);

    private Image Superficie(Transform padre, string nombre, Color color)
    {
        var imagen = EstiloExpedicion.Rect(padre, nombre, 0, 0, 1, 1).gameObject.AddComponent<Image>();
        imagen.sprite = redondo;
        imagen.type = Image.Type.Sliced;
        imagen.color = color;
        imagen.raycastTarget = false;
        return imagen;
    }

    private Text Dato(Transform padre, string nombre, string valor, int tamano, Color color)
    {
        var t = EstiloExpedicion.Rect(padre, nombre, 0, 0, 1, 1).gameObject.AddComponent<Text>();
        t.font = EstiloExpedicion.Fuente;
        t.fontSize = t.resizeTextMaxSize = tamano;
        t.resizeTextMinSize = 15;
        t.resizeTextForBestFit = true;
        t.color = color;
        t.text = valor;
        t.supportRichText = false;
        t.alignment = TextAnchor.MiddleLeft;
        t.raycastTarget = false;
        return t;
    }

    private static Button Pulsable(Image imagen)
    {
        imagen.raycastTarget = true;
        var b = imagen.gameObject.AddComponent<Button>();
        b.targetGraphic = imagen;
        var colores = ColorBlock.defaultColorBlock;
        colores.pressedColor = new Color(.68f, .84f, .84f);
        colores.disabledColor = Color.white;
        colores.fadeDuration = .1f;
        b.colors = colores;
        return b;
    }

    private Button BotonPerfil(Transform padre, string nombre, string rotulo, Color fondo, Color tinta, UnityEngine.Events.UnityAction pulsar)
    {
        var imagen = Superficie(padre, nombre, fondo);
        var boton = Pulsable(imagen);
        boton.onClick.AddListener(pulsar);
        boton.onClick.AddListener(SonidosJuego.PulsarBoton);
        Dato(imagen.transform, "Etiqueta", rotulo, 20, tinta).alignment = TextAnchor.MiddleCenter;
        return boton;
    }

    private static void Marcar(Button boton, bool activo)
    {
        boton.image.color = activo ? Mar : Agua;
        var texto = boton.GetComponentInChildren<Text>();
        texto.color = activo ? Color.white : Tinta;
        texto.fontStyle = activo ? FontStyle.Bold : FontStyle.Normal;
    }

    private static void Fijo(RectTransform r, float x, float y, float ancho, float alto)
    {
        r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
        r.anchoredPosition = new Vector2(x, -y);
        r.sizeDelta = new Vector2(ancho, alto);
    }

    private static void Derecha(RectTransform r, float x, float y, float ancho, float alto)
    {
        r.anchorMin = r.anchorMax = r.pivot = Vector2.one;
        r.anchoredPosition = new Vector2(-x, -y);
        r.sizeDelta = new Vector2(ancho, alto);
    }

    private static void Banda(RectTransform r, float izquierda, float derecha, float y, float alto)
    {
        r.anchorMin = Vector2.up;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(izquierda, -y - alto);
        r.offsetMax = new Vector2(-derecha, -y);
    }

    private static void Margen(RectTransform r, float margen)
    {
        r.offsetMin = Vector2.one * margen;
        r.offsetMax = -r.offsetMin;
    }

    private static Image CrearRetrato(Transform padre, string nombre, float x0, float y0, float x1, float y1)
    {
        var imagen = EstiloExpedicion.Rect(padre, nombre, x0, y0, x1, y1).gameObject.AddComponent<Image>();
        imagen.preserveAspect = true;
        imagen.raycastTarget = false;
        return imagen;
    }

}
