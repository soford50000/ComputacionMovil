using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class ValidarPerfilJugador
{
    private const string Sesion = "Perfil.QA";
    private const string Nombre = "RoadToAmazonas.NombreJugador.v1";
    private const string Foto = "RoadToAmazonas.FotoPerfil.v1";
    private const string Id = "__QA_Perfil_Temporal__";
    private static double inicio;
    private static int paso;
    private static PezData pez;
    private static string error;
    private static double capturaDesde;

    static ValidarPerfilJugador()
    {
        if (SessionState.GetBool(Sesion, false)) Registrar();
    }

    public static void Ejecutar()
    {
        if (!Application.isBatchMode) throw new Exception("Ejecutar con Unity en batchmode y el Editor cerrado.");
        foreach (var clave in new[] { Nombre, Foto })
        {
            SessionState.SetBool(Sesion + clave + ".existe", PlayerPrefs.HasKey(clave));
            SessionState.SetString(Sesion + clave, PlayerPrefs.GetString(clave, ""));
        }
        LimpiarPrueba();
        PlayerPrefs.SetString(Nombre, "Pescador QA");
        PlayerPrefs.SetString(Foto, Id);
        PlayerPrefs.Save();
        SessionState.SetBool(Sesion, true);
        EditorSceneManager.OpenScene("Assets/Scenes/MainScene.unity");
        Registrar();
        EditorApplication.EnterPlaymode();
    }

    private static void Registrar()
    {
        inicio = EditorApplication.timeSinceStartup;
        EditorApplication.update -= Verificar;
        EditorApplication.update += Verificar;
        EditorApplication.playModeStateChanged -= CambioModo;
        EditorApplication.playModeStateChanged += CambioModo;
        Application.logMessageReceived += (mensaje, pila, tipo) =>
        {
            if (tipo == LogType.Error || tipo == LogType.Exception || tipo == LogType.Assert) error = mensaje;
        };
    }

    private static void Verificar()
    {
        try
        {
            if (error != null) throw new Exception(error);
            if (EditorApplication.timeSinceStartup - inicio > 90) throw new Exception("Tiempo agotado.");
            if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup - inicio < 3) return;
            var gestor = FisheryManager.Instance;
            if (gestor == null) return;
            var perfil = gestor.GetComponent<PerfilJugador>();
            var pesca = gestor.GetComponent<TensionSystem>();
            var catalogo = gestor.GetComponent<CatalogoManager>();
            if (EditorApplication.timeSinceStartup < capturaDesde) return;
            if (paso++ == 0)
            {
                var acciones = gestor.GetComponent<MenuAccionesUI>();
                string[] accesos = { "Abrir catálogo", "Abrir equipo", "Abrir carnadas", "Abrir perfil" };
                Exigir(acciones != null && !acciones.EstaAbierto &&
                    !gestor.GetComponentsInChildren<Button>().Any(b => accesos.Contains(b.name)), "El menú no empieza plegado.");
                var alternar = gestor.GetComponentsInChildren<Button>().Single(b => b.name == "Alternar menú de acciones");
                alternar.onClick.Invoke();
                Exigir(gestor.GetComponentsInChildren<Button>().Count(b => accesos.Contains(b.name)) == 4, "No despliega las cuatro acciones.");
                alternar.onClick.Invoke();
                Exigir(!gestor.GetComponentsInChildren<Button>().Any(b => accesos.Contains(b.name)), "El segundo clic no oculta las acciones.");
                alternar.onClick.Invoke();
                Debug.Log("MENU QA OK: inicia plegado, despliega cuatro accesos y vuelve a cerrarse con el mismo botón.");
                pez = UnityEngine.Object.Instantiate(gestor.ZonaInicial.especiesDeEstaZona.First(p => p.foto != null));
                pez.name = Id;
                pez.nombreEspecie = "Pez de prueba";
                gestor.todosLosPeces.Add(pez);
                perfil.AbrirPerfil();
                Exigir(perfil.EstaAbierto && !pesca.enabled, "El perfil no bloquea la pesca.");
                Exigir(!perfil.SeleccionarFoto(Id), "Acepta una especie como avatar.");
                Exigir(gestor.GetComponentsInChildren<Image>().Any(i => i.name == "Foto de perfil" && i.sprite != null && i.sprite.name == "Rio"), "No migra el avatar anterior.");
                gestor.GetComponentsInChildren<Button>().Single(b => b.name == "Ver fotos").onClick.Invoke();
                Exigir(gestor.GetComponentsInChildren<Button>().Count(b => b.name.StartsWith("Elegir ")) == 6, "Faltan fotos.");
                var galeria = gestor.GetComponentsInChildren<GridLayoutGroup>().Single(g => g.name == "Catálogo de fotos");
                Exigir(galeria.GetComponentsInChildren<Text>().Length == 0, "Hay rótulos sobre las fotos.");
                Exigir(galeria.GetComponentsInParent<Canvas>().Last().GetComponentsInChildren<Text>(true)
                    .All(t => t.font == EstiloExpedicion.Fuente), "El perfil usa otra fuente.");
                galeria.GetComponentsInChildren<Button>().Single(b => b.name == "Elegir Isla").onClick.Invoke();
                Exigir(!galeria.GetComponentsInChildren<Button>().Single(b => b.name == "Elegir Isla").interactable, "No marca la foto elegida.");
                Exigir(CatalogoManager.CantidadCapturada(pez) == 0, "No inicia en cero.");
                perfil.CerrarPerfil();
                Exigir(pesca.enabled, "No restaura la pesca.");
                Exigir(catalogo.RegistrarCaptura(pez, 1f, out bool record) && !record, "No descubre la primera captura.");
                Exigir(!catalogo.RegistrarCaptura(pez, 2f, out record) && record && CatalogoManager.PesoRecord(pez) == 2f, "Repite el descubrimiento.");
                Exigir(CatalogoManager.CantidadCapturada(pez) == 2 && !CatalogoManager.ConteoEsMinimo(pez), "No cuenta las capturas repetidas.");
                perfil.AbrirPerfil();
                Exigir(gestor.GetComponentsInChildren<Text>().Any(t => t.name == "Récord de peso" && t.text.Contains("2 kg")), "Falta el récord en el perfil.");
                Exigir(PlayerPrefs.GetString(Foto) == "Isla", "No guarda el avatar.");
                perfil.CerrarPerfil();
                perfil.AbrirPerfil();
                Exigir(gestor.GetComponentsInChildren<Text>().Any(t => t.name == "Nombre del pescador" && t.text == "Pescador QA"), "No muestra el nombre.");
                Exigir(gestor.GetComponentsInChildren<Image>().Any(i => i.name == "Foto de perfil" && i.sprite != null && i.sprite.name == "Isla"), "No restaura la foto.");
                gestor.GetComponentsInChildren<Button>().Single(b => b.name == "Capturadas").onClick.Invoke();
                Exigir(gestor.GetComponentsInChildren<Button>().Any(b => b.name == "Capturas " + Id), "Falta la especie capturada.");
                gestor.GetComponentsInChildren<Button>().Single(b => b.name == "Todas").onClick.Invoke();
                var fila = gestor.GetComponentsInChildren<Button>().Single(b => b.name == "Capturas " + Id);
                fila.onClick.Invoke();
                Exigir(fila.GetComponentsInChildren<Text>().Any(t => t.name == "Detalle"), "La tarjeta no muestra su detalle.");
                capturaDesde = EditorApplication.timeSinceStartup + 0.5;
                return;
            }
            ValidarMenusExpedicion.Capturar("perfil-horizontal", 1280, 720, perfil);
            gestor.GetComponentsInChildren<Button>().Single(b => b.name == "Ver fotos").onClick.Invoke();
            ValidarMenusExpedicion.Capturar("fotos-horizontal", 1280, 720, perfil);
            ValidarMenusExpedicion.Capturar("fotos-vertical", 720, 1280, perfil);
            gestor.GetComponentsInChildren<Button>().Single(b => b.name == "Ver récords").onClick.Invoke();
            gestor.GetComponentsInChildren<Button>().Single(b => b.name == "Sin capturar").onClick.Invoke();
            Exigir(!gestor.GetComponentsInChildren<Button>().Any(b => b.name == "Capturas " + Id), "El filtro incluye capturadas.");
            Exigir(gestor.GetComponentsInChildren<Image>().Where(i => i.name == "Pez").All(i => i.sprite != null && (i.sprite.name == "Pez" || i.material.shader.name == "Pesca/UI/SiluetaNogal")), "Falta una silueta.");
            ValidarMenusExpedicion.Capturar("perfil-vertical", 720, 1280, perfil);
            gestor.GetComponentsInChildren<Button>().Single(b => b.name == "Todas").onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            var lista = gestor.GetComponentsInChildren<ScrollRect>().Single(s => s.name == "Capturas por especie");
            Exigir(lista.content.rect.height > lista.viewport.rect.height, "La lista no permite desplazamiento.");
            lista.verticalNormalizedPosition = 0;
            Canvas.ForceUpdateCanvases();
            Exigir(lista.content.anchoredPosition.y > 0, "No se desplaza hasta las últimas especies.");
            Exigir(gestor.GetComponentsInChildren<Text>().Any(t => t.name == "Especie" && t.text == gestor.ZonaSanAndres.especiesDeEstaZona[0].nombreEspecie), "Faltan las especies marinas.");
            perfil.CerrarPerfil();
            string conteo = "RoadToAmazonas.Capturas.v1." + Id;
            PlayerPrefs.DeleteKey(conteo);
            Exigir(CatalogoManager.CantidadCapturada(pez) == 1 && CatalogoManager.ConteoEsMinimo(pez), "No reconoce el historial antiguo.");
            catalogo.RegistrarCaptura(pez);
            Exigir(CatalogoManager.CantidadCapturada(pez) == 2 && CatalogoManager.ConteoEsMinimo(pez), "Pierde el mínimo histórico.");
            perfil.AbrirPerfil();
            var tarjetaCapturas = gestor.GetComponentsInChildren<Text>().Single(t => t.name == "Total Capturas");
            Exigir(!tarjetaCapturas.text.Contains("*") && tarjetaCapturas.transform.parent.Find("Nota historial") == null,
                "La cabecera muestra una marca junto al total de capturas.");
            perfil.enabled = false;
            Exigir(!perfil.EstaAbierto && pesca.enabled, "Deshabilitar deja la pesca bloqueada.");
            perfil.enabled = true;
            perfil.AbrirPerfil();
            Exigir(perfil.EstaAbierto, "No reabre tras habilitar.");
            perfil.CerrarPerfil();
            pesca.IniciarLanzamiento();
            perfil.AbrirPerfil();
            Exigir(!perfil.EstaAbierto, "Abre durante un lanzamiento.");
            Debug.Log("PERFIL QA OK: nombre, seis fotos y selección persistida, récord por especie, conteos repetidos, historial antiguo, ambas zonas, scroll, reapertura y bloqueo de pesca.");
            Terminar(0);
        }
        catch (Exception e) { Debug.LogException(e); Terminar(1); }
    }

    private static void Exigir(bool valor, string mensaje) { if (!valor) throw new Exception(mensaje); }
    private static void Terminar(int codigo)
    {
        EditorApplication.update -= Verificar;
        SessionState.SetInt(Sesion + ".codigo", codigo);
        EditorApplication.ExitPlaymode();
    }
    private static void LimpiarPrueba()
    {
        foreach (var clave in new[] { "RoadToAmazonas.Catalogo.v1." + Id, "RoadToAmazonas.Capturas.v1." + Id, "RoadToAmazonas.Capturas.v1." + Id + ".minimo", "RoadToAmazonas.PesoRecord.v1." + Id })
            PlayerPrefs.DeleteKey(clave);
    }
    private static void CambioModo(PlayModeStateChange estado)
    {
        if (estado != PlayModeStateChange.EnteredEditMode) return;
        foreach (var clave in new[] { Nombre, Foto })
        {
            if (SessionState.GetBool(Sesion + clave + ".existe", false)) PlayerPrefs.SetString(clave, SessionState.GetString(Sesion + clave, ""));
            else PlayerPrefs.DeleteKey(clave);
        }
        LimpiarPrueba();
        PlayerPrefs.Save();
        SessionState.SetBool(Sesion, false);
        Debug.Log("PERFIL QA: preferencias originales restauradas.");
        EditorApplication.Exit(SessionState.GetInt(Sesion + ".codigo", 1));
    }
}
