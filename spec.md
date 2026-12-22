# FilmRecipe Lab

## Versión vigente
- Versión de la aplicación: `1.3.2`.
- La versión del ejecutable se define en `FilmRecipeLab.Presentation.csproj`; la etiqueta de release correspondiente es `v1.3.2`.

## Objetivo
- Aplicación de escritorio para gestionar y editar recetas de la Fujifilm X-T50.
- Las recetas se almacenan en archivos XML `.FP1` de Fujifilm RAW Studio.
- Permite importar perfiles existentes, editarlos y exportarlos conservando la estructura del perfil.
- Permitirá importar recetas desde capturas de pantalla mediante OCR en una fase posterior.

## Alcance implementado en la versión 1.3
- Aplicación de escritorio para Windows 11 mediante WPF sobre C#/.NET.
- Carga de uno o varios perfiles `.FP1` de la Fujifilm X-T50.
- Creación de recetas X-T50 desde cero y guardado del borrador como un nuevo perfil `.FP1`.
- Modelo de receta tipado para los parámetros definidos.
- Edición del balance de blancos, temperatura Kelvin y desplazamientos rojo/azul desde una sección agrupada.
- Edición de `Color Chrome FX` y `Color Chrome FX Blue` mediante selectores de nivel.
- Exportación de perfiles modificados a `.FP1`.
- Conservación de propiedades XML que todavía no forman parte del modelo editable.
- Validación manual realizada: el XML generado se abre correctamente en Fujifilm RAW Studio.

## Fuera de alcance
- Importación de recetas desde capturas de pantalla mediante OCR.

## Reglas y restricciones
- Rendimiento aceptable
- Seguridad , 100% offline
- Compatibilidad, Windows 11 mediante binarios compilados
- Cámara soportada, exclusivamente Fujifilm X-T50
- No se requiere compatibilidad genérica con otras cámaras Fujifilm
- Framework previsto, WPF sobre C#/.NET
- Arquitectura, separación Model-View-ViewModel con servicios independientes por funcionalidad

## Estado actual

- Lector `.FP1` implementado para cargar perfiles desde streams o rutas de archivo.
- Carga múltiple implementada mediante `ReadMany`.
- Modelo `XT50Recipe` implementado con propiedades tipadas para la X-T50.
- Escritor `.FP1` implementado para streams o rutas de archivo.
- Conversión de `ExposureBias` implementada entre valores decimales y códigos FP1, por ejemplo `0.67` <-> `P0P67` y `-2` <-> `M2P00`.
- Conversión de temperatura implementada entre Kelvin y el formato XML, por ejemplo `9000` <-> `9000K`.
- `DigitalTeleConv` se fuerza siempre a `OFF` durante la exportación.
- Las propiedades XML desconocidas se conservan durante la exportación.
- El XML generado ha sido probado manualmente y funciona correctamente en Fujifilm RAW Studio.
- Pruebas automatizadas de lector y escritor implementadas.

## Modelo de receta
Los metadatos identificativos del archivo se conservan durante la importación y exportación, pero no forman parte de la receta editable:

| Campo XML | Descripción | Editable |
|---|---|---|
| `device` | Modelo de cámara. Debe ser `X-T50` | No |
| `version` | Versión del perfil de la cámara | No |
| `label` | Nombre de la receta | Sí |
| `SerialNumber` | Número de serie de la cámara | No |
| `IOPCode` | Identificador interno del perfil | No |
| `TetherRAWConditonCode` | Código de condiciones RAW | No |

Parámetros editables de la receta:

| Campo XML | Tipo | Rango u opciones | Paso | Valor inicial | Notas |
|---|---|---|---|---|---|
| `FilmSimulation` | Código/opción | `Provia`,`Velvia`,`Astia`,`Classic`,`Reala`,`NEGAhi`,`NEGAStd`,`ClassicNEGA`,`NostalgicNEGA`,`Eterna`,`BleachBypass`,`Acros`,`AcrosYe`,`AcrosG`,`AcrosR`,`BW`,`BR`,`BYe`,`BG`,`Sepia` | - | `Provia` | Se guarda el código interno en XML; la interfaz presenta la etiqueta visible correspondiente. |
| `DynamicRange` | Entero/opción | `100`,`200`,`400` | - | `400` | Valores observados en los perfiles. `AUTO` queda pendiente de confirmar en el XML. |
| `WideDRange` | Entero/opción | Pendiente | Pendiente | `0` | Rango dinámico ampliado (no lo veo en la camara )|
| `ExposureBias` | Código/número | `-2` a `+3` | `1/3` | `0` | Rango visible en la X-T50. El XML codifica el signo y el valor como texto: `P0P00` = `0`, `P0P33` = `+1/3`, `P0P67` = `+2/3`, `P1P00` = `+1`, `P1P33` = `+1 1/3`, `P3P00` = `+3`, `M0P67` = `-2/3` y `M2P00` = `-2`. La conversión de lectura y escritura está implementada. |
| `HighlightTone` | Número | `-2`,`4` | `0,5`  | `0` | Tono de altas luces |
| `ShadowTone` | Número | `-2`,`4` | `0,5`  | `0` | Tono de sombras |
| `Color` | Número | `-4`,`4` | `1` | `0` | Saturación/color |
| `Sharpness` | Número | `-4`,`4` | `1` | `0` | Nitidez |
| `NoisReduction` | Número | `-4`,`4` | `1` | `0` | Mantener el nombre original del XML |
| `Clarity` | Número | `-5`,`5` | `1` | `0` | Claridad |
| `WhiteBalance` | Código/opción | `INVALID`,`Auto`,`Auto_Ambience`,`Auto_White`,`Custom1`,`Custom2`,`Custom3`,`Daylight`,`FLight1`,`FLight2`,`FLight3`,`Incand`,`Shade`,`Temperature`,`UWater` | - | `INVALID` | Códigos internos observados en los perfiles. `Temperature` se presenta como `Kelvin fijo (Fixed Kelvin)` en la interfaz. |
| `WBShiftR` | Número | `-9`,`9` | `1` | `0` | Ajuste de balance hacia rojo; se muestra como `WB Shift R` junto al balance de blancos. |
| `WBShiftB` | Número | `-9`,`9` | `1` | `0` | Ajuste de balance hacia azul; se muestra como `WB Shift B` junto al balance de blancos. |
| `WBColorTemp` | Temperatura (Kelvin) | `0K` o de `2500K` a `10000K` | `100K` | `0K` | Temperatura de la luz cuando `WhiteBalance` es `Temperature`; en otro caso se utiliza `0K`. La conversión de lectura y escritura está implementada. |
| `GrainEffect` | Opción | `OFF`,`STRONG`,`WEAK` | - | `OFF` | Valores observados en los perfiles. |
| `GrainEffectSize` | Opción | `LARGE`,`SMALL` | - | `SMALL` | Tamaño del grano |
| `ChromeEffect` | Opción | `OFF`,`STRONG`,`WEAK` | - | `OFF` | Se muestra como `Color Chrome FX`; el selector permite los tres niveles. |
| `ColorChromeBlue` | Opción | `OFF`,`STRONG`,`WEAK` | - | `OFF` | Se muestra como `Color Chrome FX Blue`; valores observados en los perfiles. |
| `SmoothSkinEffect` | Opción | `OFF` | - | `OFF` | Solo aparece `OFF` en los ejemplos; valores activos quedan pendientes. |
| `BlackImageTone` | Número | `-18`,`18` | 1 | `0` | Tono monocromático (solo vale en peliculas especificas) |
| `MonochromaticColor_RG` | Número | `-18`,`18` | 1 | `0` | Color monocromático (solo vale en peliculas especificas ) |
| `LensModulationOpt` | Opción | Pendiente | - | `ON` | Optimización de modulación del objetivo (no lo veo en la camara ) |
| `ColorSpace` | Código/opción | `AdobeRGB`,`sRGB` | - | `sRGB` | El XML usa `AdobeRGB`, sin espacio. |

Parámetros de captura conservados en el perfil, pero inicialmente fuera del editor de recetas:

| Campo XML | Valor observado | Editable inicialmente |
|---|---|---|
| `FileType` | `JPG` | No |
| `ImageSize` | `L3x2` | No |
| `ImageQuality` | `Fine` | No |
| `ShootingCondition` | `OFF` | No |
| `WBShootCond` | `ON` | No |
| `DigitalTeleConv` | `OFF` | No |

`DigitalTeleConv` se conserva en el XML por compatibilidad, pero la aplicación lo fuerza siempre a `OFF` y no lo muestra como un parámetro editable.

## Opciones para `color monocormatico`
- `BlackImageTone` en algunas webs aparece como `WC`  (Warm Cool , Calido frio)
- `MonochromaticColor_RG` en algunas webs aparece como `MG`  (Magenta Green , Magenta Verde)
-Películas que aceptan `BlackImageTone` y `MonochromaticColor_RG` según los perfiles aportados:
`Acros`,`AcrosYe`,`AcrosG`,`AcrosR`,`BW`,`BYe`,`BG`,`Sepia`

### Nombres de recetas observados

El atributo XML `label` contiene el nombre personalizado de la receta, no la simulación de película. En los perfiles de ejemplo aparecen:

`Classic Retro`, `DisparoOriginalDr400%`, `loco1` a `loco24`, `Mio 1`, `Ninh Van Bay`, `Pro neg`, `Shibuya` y `ZL Portra 400 bis`.

Estos nombres deben tratarse como datos de usuario y no como valores cerrados del modelo. La simulación se obtiene exclusivamente de `FilmSimulation`.

### Etiquetas visibles de simulación

El selector muestra nombres de cámara y mantiene el código interno de `FilmSimulation` en el modelo/XML:

| Código interno | Etiqueta en la interfaz |
|---|---|
| `Provia` | Provia (Standard) |
| `Velvia` | Velvia (Vivid) |
| `Astia` | Astia (Soft) |
| `Classic` | Classic Chrome |
| `Reala` | Reala Ace |
| `ClassicNEGA` | Classic Negative |
| `NostalgicNEGA` | Nostalgic Neg. |
| `Eterna` | Eterna (Cinema) |
| `BleachBypass` | Eterna Bleach Bypass |
| `NEGAhi` | PRO Neg. Hi |
| `NEGAStd` | PRO Neg. Std |
| `Acros` | Acros (Standard) |
| `AcrosR` | Acros Red |
| `AcrosYe` | Acros Yellow |
| `AcrosG` | Acros Green |
| `BW` | Monochrome (Standard) |
| `BR` | Monochrome Red |
| `BYe` | Monochrome Yellow |
| `BG` | Monochrome Green |
| `Sepia` | Sepia |


# Orden de opciones en el menu de la xt50 
- simulacion pelicula 
- color monocormatico (wc , mg)
- efecto granulado
- efecto color chrome
- color azul xf cromo
- efecto piel suave (casi siempre en "no") - no lo suelo usar
- equilibrio blanco
- rango dinamico
- prioridad rango dinamico (casi siempre en "no") - no lo suelen mencionar
- Cruva de tono ( Highlight , Shadow  )
- color 
- nitidez
- reduccion de ruido iso alto
- claridad

# ejemplo receta fujix weekely
Name : Pushed Analog
Film Simulation: Reala Ace
Dynamic Range: DR200
Grain Effect: Strong, Small
Color Chrome Effect: Strong
Color Chrome FX Blue: Strong
White Balance: Fluorescent 1, -3 Red & -2 Blue
Highlight: +1.5
Shadow: +2
Color: +4
Sharpness: -1
High ISO NR: -4
Clarity: -3
ISO: Auto, up to ISO 6400
Exposure Compensation: +1/3 to +2/3 (typically)

# ejemplo receta Filmrecipebase.com
Camera settings
Film Simulation	Acros
Dynamic Range	400
Grain Effect	Weak
Grain Size	0
Color Chrome FX	—
Color Chrome FX Blue	—
White Balance	Auto
WB Kelvin	—
WB Shift Red	4
WB Shift Blue	9
Highlight	-1
Shadow	0
Color	0
Sharpness	0
Clarity	-2
High ISO NR	-4

# ejemplo receta film.recipes
Fujicolor Daily Film Recipe Settings
Film Simulation	Classic Negative
Grain Effect	Weak, Small
Col. Chr. Effect	Weak
Col. Chr. Blue	Off
White Balance	Auto, +4 Red, ‑5 Blue
Dynamic Range	DR400
Highlights	0.5
Shadows	‑2
Colour	2
Sharpness	‑2
ISO N.R.	‑4
Clarity	0
EV Comp.	0
