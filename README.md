# FrostMaw
Juego Final de Game Development

**Echoes of the Frost Maw**: juego 3D de acción, supervivencia y extracción. Se desciende un abismo vertical de 3000 m por capas (Frostpine Hub, Frost Gorge, Weeping Jungle, Scorched Basin, Prism Caverns, Elysian Meadow y The Heartbeat), escalando, gestionando frío, hambre y equipo, y volviendo a la aldea con reliquias.

- Diseño: [`GDD.md`](GDD.md)
- Reglas de código: [`AGENTS.md`](AGENTS.md)
- Avance por batch: [`PROGRESS.md`](PROGRESS.md)

## Requisitos
- Unity **6000.0.85f1** (Unity 6 LTS) con URP.
- [Git LFS](https://git-lfs.com) (modelos, texturas, audio y video van por LFS).
- Paquetes: Input System, Cinemachine, AI Navigation, glTFast, TextMeshPro (se instalan solos desde `Packages/manifest.json`).

## Abrir el proyecto
```bash
git lfs install
git clone --recurse-submodules https://github.com/JimenezRodolfo/FrostMaw.git
```
1. Abrir la carpeta con Unity Hub (6000.0.85f1).
2. Abrir `Assets/_Project/Scenes/Batch7_World.unity` y darle Play.
3. Si falta algo o se cambian los builders: **Tools → Abyss → Build Batch 9 Playable** regenera escenas, prefabs y datos. **Tools → Abyss → Validate Project** revisa referencias.

## Ramas
Cada batch del desarrollo tiene su rama, y `main` las une en orden:

| Rama | Contenido |
|------|-----------|
| `batch-0` | Configuración del proyecto y herramientas |
| `batch-1` | Movimiento, escalada, estamina y greybox jugable |
| `batch-2` | Vitales, inventario, durabilidad, extracción y crafteo |
| `batch-3` | Equipo por ranuras y sistema de temperatura |
| `batch-4` | Las seis capas, clima, campamentos, economía y diálogos |
| `batch-5` | Árbol de habilidades, combate e IA de fauna |
| `batch-6` | Capa 6 (latido y sigilo por vibración), jefe final y final |
| `batch-7` | Arte: modelos low-poly, retratos e íconos (pipeline MCP) |
| `batch-9` | Flujo de juego, tutorial, misiones, progresión y pulido |

El batch 8 del plan original (audio, VFX y build) quedó absorbido por el batch 9.

> El historial se reconstruyó a partir de las fechas de creación de los archivos: cada rama tiene la versión **final** de sus archivos, así que solo `main` (o `batch-9`) compila por sí sola.

## Herramientas
- `.codex/skills/` son submódulos de terceros ([sprite-gen](https://github.com/aldegad/sprite-gen), [spritefusion-pixel-snapper](https://github.com/Hugo-Dz/spritefusion-pixel-snapper)) usados para retratos e íconos.
- Las claves de API (Meshy, etc.) van en archivos locales ignorados por git; nunca se suben.
