# Perfil del pescador

El acceso «Mi perfil» aparece debajo de Carnadas cuando la pesca está lista. Usa el nombre registrado al iniciar la partida y muestra la foto elegida. La ventana reúne las especies de Amazonas y San Andrés en una lista desplazable, con el número de capturas de cada una (incluido cero).

«Cambiar foto» ofrece seis fotografías desde el inicio. Los perfiles con un avatar antiguo muestran el río hasta elegir otra foto. La selección se guarda automáticamente y se conserva al volver a abrir el juego. Mientras el perfil está abierto se bloquea la pesca; al cerrarlo se restaura el estado anterior. No requiere cambios en la escena ni asignaciones en el Inspector: amplía el componente PerfilJugador existente.

CatalogoManager registra todas las capturas exitosas, incluso las repetidas, y mantiene su respuesta de primer descubrimiento para el aviso «¡Nueva especie!». Abrir la ventana de resultado, recogerla o elegir una foto no añade capturas. ResolverIntentoCaptura rechaza otro intento mientras existe un resultado pendiente.

## Guardado compatible

- Nombre: RoadToAmazonas.NombreJugador.v1 (existente).
- Foto: RoadToAmazonas.FotoPerfil.v1 (nombre estable del asset).
- Récord de peso por especie: RoadToAmazonas.PesoRecord.v1. + nombre del asset escapado como URI. La primera captura medida fija la marca. Superarla activa un aviso en el resultado. La ficha y el perfil muestran la mejor marca en kg.
- Cantidad: RoadToAmazonas.Capturas.v1. + nombre del asset escapado como URI.
- Historial incompleto: misma clave de cantidad con sufijo .minimo.

El guardado anterior solo indicaba si una especie estaba descubierta. Esas especies se muestran con un mínimo de 1 y un asterisco. Las nuevas capturas incrementan ese mínimo sin presentarlo como un total histórico exacto. Las especies capturadas por primera vez después de esta actualización tienen un conteo exacto.

Resetear progreso elimina conteos, marcas históricas y foto junto al catálogo; conserva el nombre. Se mantiene un único perfil local por partida, sin cuentas ni servicio externo.

## Validación

Con el Editor cerrado:

```text
Unity.exe -batchmode -projectPath "RUTA_DEL_PROYECTO" -executeMethod ValidarPerfilJugador.Ejecutar -logFile "RUTA_DEL_PROYECTO/Logs/PerfilQA/unity.log"
```

La prueba en Play Mode verifica nombre, seis fotos, récord de peso, guardado de foto, capturas repetidas, migración de descubrimientos antiguos, especies de ambas zonas, desplazamiento y bloqueo/restauración de pesca. Usa una especie temporal y restaura el nombre y la foto originales al terminar. No ejecutar simultáneamente con una partida.
