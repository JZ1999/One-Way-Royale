# Ready Dash (antes One Way Royale): checklist Google Play (revisado 2026-12-16; nombre y package 2026-12-22)

Lo publica **Joseph (JZ1999) en su cuenta de Play**. Alejandro lo confirmó el 2026-12-16. Package, keystore y cuenta son de Joseph: no se cambian desde aquí.
✅ hecho · ❌ falta · ❓ hay que preguntarle a Joseph

## Ficha
- ✅ **Icono 512**: tema Ready Games, variante B "Dash" (la mascota robot-arcade en voxel 3D corriendo por la pista; sin corona desde el 2026-12-17), elegida por Alejandro el 2026-12-17. Está en `docs/store/graphics/ready/final/owr_icon_512.png`, más el adaptive 432 con la zona segura de 264. Reemplaza los PNG de `Assets/GameAssets/Images/Icons/` con los mismos nombres y GUIDs, así que Player Settings no cambia. Fuentes: `docs/store/graphics/src/ready_mascot.py`, `compose_ready_icons.py` y `make_ready_final.py`. Ready Games dio permiso para usar la mascota. El icono A anterior (personaje MMMM) quedó en `docs/store/graphics/final/`.
- ❓ **Feature graphic 1024x500**: no está en el repo. `Assets/GameAssets/Images/cover.png` mide 1024x1536, no sirve como feature graphic.
- ❌ **≥2 capturas de teléfono**: no están en el repo.
- ❌ **Descripción corta (≤80) y larga**: no están en el repo.
- ⚠️ `Assets/GameAssets/Images/VoxRunStoreIcon.png` ("Voxel Runner") es de otro juego: no usarlo en la ficha.

## Políticas
- ❓ **Política de privacidad (URL pública)**: no hay. El juego hace falta que la tenga: usa Photon (online), el backend en Heroku (leaderboard) y anuncios.
- ❓ **Data safety**: no está hecho. Declarar: anuncios (Advertising ID), nombre de jugador y puntajes (backend), datos de red de Photon.
- ❓ **IARC**: no hay evidencia. Es multijugador online, así que el cuestionario pregunta por interacción entre usuarios.

## Build y firma
- ✅ **Package**: `com.Joseph.ReadyDash` (ProjectSettings, build profile y AndroidResolverDependencies; Joseph 2026-12-21: app nueva). Joseph debe dar de alta el package nuevo donde use el viejo (anuncios, etc.).
- ❓ **Keystore**: `Keys/oneway.keystore`, alias `one way`, está en `.gitignore` y **no está en esta PC**. Solo está `Keys/upload_certificate.pem`. La key la tiene Joseph; hay que confirmar que tiene backup.
- ❌ **AAB firmado**: hace falta el keystore de Joseph. ✅ Build de comprobación 2026-12-16: `Builds/owr_check.apk` (APK firmado con debug, target 36, con el adaptive icon) compila con Unity 6000.3.29f1. Para que pasara hubo que sacar `jcenter()` de `Assets/Plugins/Android/mainTemplate.gradle`, porque el Gradle de Unity 6.3 ya no lo soporta.
- ✅ **Target SDK 36**: ProjectSettings pasó de 30 a 36 (2026-12-16). Falta subirlo también en el build profile `Google Playstore.asset`, que está en 35.
- ❓ **versionCode**: ProjectSettings tiene 4 (0.7) y el profile 7 (0.8). Si Joseph ya subió builds, el próximo tiene que ser mayor que el último que subió.
- ⚠️ Unity del repo: `ProjectVersion.txt` 6000.3.29f1, con cambios locales sin commitear (git status).

## Monetización
- ⚠️ **Anuncios**: `Assets/Scripts/MainMenu.cs` usa `UnityEngine.Advertisements` (Unity Ads legacy), y `Packages/manifest.json` trae `com.unity.services.mediation`, que Unity deprecó (el reemplazo es LevelPlay). Hay que revisar que compile y migrar a LevelPlay. En la ficha: "Contiene anuncios" = sí.
- ✅ **IAP**: no hay (no aparece en scripts ni paquetes).

## Cuenta y pruebas
- ❓ **Cuenta Play**: es la de Joseph. Si es personal y nueva: prueba cerrada con 12 testers durante 14 días antes de producción.
- ❓ El commit `8131879` ("Settings for android and playstore builds", 2025-09) y el versionCode 7 dan a entender que Joseph ya subió builds. Preguntarle en qué estado está la app en su consola.

## Licencias de arte
- ❓ Los personajes son de "Mini Mike's Metro Minis" (Mike Judge, `Assets/mmmm`). Según el repo original es CC-BY 4.0, lo que pide atribución (créditos en el juego o en la ficha); hay que verificarlo. `LICENSE.txt` está vacío y el README es una plantilla.
- ❓ Polyperfect Low Poly Icon Pack (Asset Store): la licencia de Asset Store permite usarlo en juegos.
