# Plant Growth

Procedural generation and visualisation of 3D plants in different growth phases, built with
L-systems in Unity. Engineering thesis project.

The user picks a species, watches it grow from a seedling to a mature plant on a timeline,
and can create a custom plant by editing its parameters.

## Features

- Four preset species (tree, bush, herb, weed) stored as data assets
- Custom mode: angle, segment length, trunk width, taper and number of iterations
- Growth animation with play/pause, timeline scrubbing and speed control (x1–x3)
- Stepped growth (one iteration at a time) or smooth growth (new parts grow gradually)
- Stochastic rules with a seed: the same seed always gives the same plant
- Low poly or smooth shading, adjustable number of branch faces, leaves on/off
- Live statistics (segments, vertices, rebuild time) and a benchmark exporting CSV files

## Requirements

- Unity 6.3 LTS (6000.3) with the Universal Render Pipeline
- Windows (the application was developed and tested on Windows)

## Running

1. Open the project folder in Unity Hub.
2. Open `Assets/Scenes/SampleScene`.
3. Press Play.

## Controls

| Action | Input |
| --- | --- |
| Rotate the camera | Right mouse button + drag |
| Zoom | Mouse wheel |
| Play / pause growth | Play button |
| Change growth speed | Speed button (x1 → x1.5 → x2 → x3) |
| Jump to a growth phase | Drag the timeline |

## Architecture

The plant is produced by a pipeline in which every stage only knows its own input and output:

```
PlantSpecies (data) → LSystem → TurtleInterpreter → MeshBuilder → PlantRenderer
                      modules     segments, leaves    mesh          scene
```

| Folder | Namespace | Responsibility |
| --- | --- | --- |
| `Scripts/Core` | `PlantGrowth.Core` | L-system generator, pure C# without Unity |
| `Scripts/Interpretation` | `PlantGrowth.Interpretation` | 3D turtle: modules → segments and leaves |
| `Scripts/Meshing` | `PlantGrowth.Meshing` | One mesh per plant: tapered cylinders and leaves |
| `Scripts/Data` | `PlantGrowth.Data` | Species assets (`ScriptableObject`) |
| `Scripts/Rendering` | `PlantGrowth.Rendering` | Plant renderer, growth animator, camera, ground |
| `Scripts/UI` | `PlantGrowth.UI` | UI Toolkit controller |
| `Scripts/Diagnostics` | `PlantGrowth.Diagnostics` | Performance benchmark |
| `Tests` | | Unit tests of the generator |

## Turtle symbols

| Symbol | Meaning |
| --- | --- |
| `F` | Move forward and draw a segment |
| `f` | Move forward without drawing |
| `L` | Place a leaf |
| `+` / `-` | Turn left / right |
| `&` / `^` | Pitch down / up |
| `\` / `/` | Roll left / right |
| `\|` | Turn around |
| `[` / `]` | Start / end a branch |

Other letters (e.g. `A`, `X`) are ignored by the turtle and used only for rewriting.

Rules intended for smooth growth should place rotations only inside newly created parts and
keep the growth symbol (`A`, `X`) at the end of a branch; rotations inserted between already
grown parts would twist the plant while it grows.

## Adding a species

In the Project window: **Create → PlantGrowth → Plant Species**, fill in the axiom, rules and
parameters, then add the asset to the **Species List** of the `UIController` component.

## Tests

**Window → General → Test Runner → EditMode → Run All.** The tests check the generator against
examples from *The Algorithmic Beauty of Plants*, seed reproducibility, rule probabilities,
the module limit and module ages.

## Benchmark

The **Run benchmark** button measures generation time for every species and iteration and
records frame times of the growth animation in both modes. Results are saved to
`Benchmarks/<date>/` next to the project (or next to the executable in a build),
together with `info.txt` describing the hardware and settings. The benchmark always uses
the same conditions (seed 0, 6 sides, flat shading, leaves on) and restores the user's
settings afterwards. For reliable numbers run the benchmark in a build, not in the editor.

## References

P. Prusinkiewicz, A. Lindenmayer, *The Algorithmic Beauty of Plants*, Springer, 1990.
