# Ready Dash (One-Way-Royale): reglas para trabajar en equipo

Dos personas trabajan este repo a la vez, cada una con su Claude.
Prioridad: que nadie espere a nadie y que `main` siempre abra y compile en Unity.

- Partidas en línea: lea `docs/MULTIPLAYER.md` antes de tocar `Assets/Scripts/Online/`.
- Publicación en Android: `docs/PLAY_STORE_CHECKLIST.md`.
- El repo y sus issues son públicos: nunca escriba claves ni datos privados.

## Antes de empezar
1. `git pull --rebase`
2. `git lfs locks` para ver qué tiene reservado el otro.
3. `gh issue list` y asígnese una tarea: `gh issue edit N --add-assignee @me`.
   Si ya tiene dueño, elija otra.

## Quién toca qué
| Zona | Encargado |
|---|---|
| `Assets/Scripts/Online/`, `Assets/Scripts/Ads/` | Alejandro |
| El resto de `Assets/Scripts/` | Joseph |
| `Assets/Scenes/`, `Assets/Prefabs/` | quien tenga el candado |
| `ProjectSettings/`, `Packages/` | quien tenga el candado |

Fuera de su zona haga solo cambios pequeños y súbalos de inmediato.

## Archivos que se reservan
`.unity`, `.prefab`, `.asset`, `.mat`, `.controller`, `ProjectSettings/*`, `Packages/*`.
- Reserve ANTES de editar: `git lfs lock "Assets/Scenes/MainMenu.unity"`
- Si lo tiene el otro, NO lo edite. Haga el trabajo en un prefab o script nuevo
  y deje una nota en el issue.
- Suelte DESPUÉS del push: `git lfs unlock "Assets/Scenes/MainMenu.unity"`
- No quite un candado ajeno (`--force`) sin permiso de su dueño.
- No deje candados de un día para otro.

## Commits y push
- Commits pequeños, una idea por commit. Suba cada vez que algo funcione,
  como máximo cada 1 o 2 horas.
- Agregue los archivos por nombre. No use `git add -A`, `git add .` ni `git commit -a`:
  Unity cambia ajustes por su cuenta y se cuelan.
- Cada archivo de `Assets/` va con su `.meta`.
- Antes de subir: `git pull --rebase` y Unity compila sin errores.
- En la computadora de Joseph, Claude puede hacer push normal a `main` sin preguntar
  cada vez. Alejandro decide la regla para la suya.
- Pushes forzados y borrar ramas: siempre preguntar.
- Use una rama solo si el cambio rompe el juego por más de unas horas. Máximo 2 días.

## Unity
- Versión exacta: la de `ProjectSettings/ProjectVersion.txt`. Avise al otro ANTES de cambiar
  la versión de Unity o de un paquete.
- Un solo Unity abierto por computadora, y una sola sesión de Claude lo maneja.
  Las demás sesiones tocan solo código.
- Cambie escenas y prefabs desde Unity, no editando el texto a mano.
- Lo nuevo va como prefab propio; la escena solo lo coloca.
- Salga de Play Mode antes de sincronizar.
- En Windows use el git de Windows, no el de WSL: es mucho más lento y ve cambios falsos.
- Para comprobar que compila, con el editor cerrado:
  `Unity.exe -batchmode -quit -projectPath . -logFile compile.log`
  Debe terminar con código 0 y sin `error CS` en el log. Borre el log después.
  Hace falta el módulo de Android instalado.

## Conflictos
- Código: conserve la intención de los dos.
- Escenas y prefabs: `git mergetool`, luego ábralos en Unity y revise.
- Si no está claro, deténgase y pregunte. No descarte el trabajo del otro.

## Al terminar
Todo subido, candados sueltos, issue cerrado o con nota de lo que falta.
