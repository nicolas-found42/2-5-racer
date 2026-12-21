# Hood and wheel detail

The Sirion X4 exposed two separate problems. The Power Dome stood proud of the windshield end of the bonnet. Flat rim faces lost still more detail when the shop enlarged a small whole-car sprite. The new dome follows the underlying mesh. The shop now projects the selected axle directly into a bounded close-up.

## Native shop

At 1152 × 720, fit Power Dome, Dish and Plus three to the stock Sirion. These are identical 690 × 480 crops from the Release shop. The earlier version is from `f147d18`.

**Before** — The square vents sit on a box. The nearly uniform spokes obscure the rotor.

![Old hood and grey Dish face in the shop](shop-before.png)

**After** — Two banks of vents follow the hood. The machined edges catch the light above the brake disc.

![Fitted Power Dome and recessed Dish wheel in the shop](shop-after.png)

Buying each part, returning to stock and fitting it again reproduced the first purchase exactly in the 750 × 406 car crop at (158, 118). This check ran through the headless shop controls. The higher resolution increases rasterization work when changing the view. The shop caches the result until the car, camera or projection changes. Frame rate on a physical device was not measured.

## Release renders

The [earlier](before.png) and [revised](after.png) Sirion use the same camera angles, scale and options. The [four other hoods](hoods.png) appear in reading order on a Lancia, Mitsubishi, Audi and Range Rover. The [factory wheel](factory.png) keeps the original mesh and texture, with earlier lighting on the left and revised lighting on the right.

All 16 replacement rims appear below in menu order. These use the same car and Plus three. The wheel generator builds the barrel, lip, spokes and hub around each measured axle.

![All 16 rim styles on the Sirion](styles.png)

## Checks

- The Sirion hood position and the Sirion and Range Rover wheel relief tests failed against `f147d18`. All six current cases in `HoodAndWheelTests` passed. They also cover attachment of all five hood options on three cars and the projected position and shading of a close-up.
- The attachment sweep found zero suspects in 99,280 individual fits across 1,241 cars. The separate wheel audit found zero suspects in 19,856 sets, with maximum centre error of 0.098 voxels. These measurements cannot establish visual blending or clearance.
- The [same 20 cars](../set1.txt) were graded independently with both unchanged rubrics. Each run used three sheets per car and a 0.5 decision boundary. See the [individual grades](grades.jsonl) and [grading commands](../seams/README.md#reproduce). The original run uses the prefix `legacy`. The expanded run uses `round`.

| Pass | Change | Original checks | Expanded checks |
| --- | --- | ---: | ---: |
| 22 | Earlier PR head | 286/380 (75.26%) | 601/760 (79.08%) |
| 23 | Fitted hoods and sculpted wheels | 282/380 (74.21%) | 596/760 (78.42%) |
| 24 | Spinner clearance, swept tri-spokes and stock reflections | 290/380 (76.32%) | 604/760 (79.47%) |
| 25 | Softer factory highlights | 289/380 (76.05%) | 603/760 (79.34%) |

The final expanded run passed rim depth, wheel attachment and wheel fit on all 20 cars. Nine cars missed brake clearance and one missed wheel cleanliness. Both graders still rejected body blending on every car. [Issue #29](https://github.com/nicolas-found42/2-5-racer/issues/29) remains open. This set missed 90% and contributes no fresh sets to the five consecutive 95% target.

## Reproduce the matched views

Run from the repository root with the car data installed.

```sh
dotnet test csharp/Racer.sln -c Release
g=csharp/src/Racer.Game/bin/Release/net10.0/Racer.dll
out=$(mktemp -d)
look=front=1,skirts=4,hood=3,fenders=3,rims=9,rimsize=3,height=3,offset=2
dotnet "$g" --view "$out/side.png" --car gt4_daih0015 --look "$look" --angle .12 --elev .18 --size 1200x720
dotnet "$g" --view "$out/angle.png" --car gt4_daih0015 --look "$look" --angle .68 --elev .3 --size 1200x720
for style in $(seq 1 16); do
  dotnet "$g" --view "$out/rim-$style.png" --car gt4_daih0015 --look "rims=$style,rimsize=3" --angle .12 --elev .18 --size 1200x720
done
dotnet "$g" --wheel-audit
```
