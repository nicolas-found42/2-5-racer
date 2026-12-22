# UI and HUD: what we found and what we chose

2026-12-21. Based on seven research reports and a direct probe of the game discs. Where a report has a "Corrections after review" section, that section wins. Paths starting with `scratch/` were temporary files and were not kept. Paths starting with `../` are other checkouts beside this repository. The `images/` folder is large and is not in git.

## What was wrong

- Two visual languages: slanted neon on some screens, plain panels on others.
- Four typefaces, including a pixel font and a system font. Labels as small as 9 points.
- Speed was the smallest number on the race screen.
- The minimap showed the whole city, so the road ahead was a few pixels.
- 1,262 cars could only be stepped through one at a time.
- Buying a car took the money with no confirmation.

## What we chose

One idea: road paint on asphalt. Near-black plates, paint-white text, one yellow. Yellow means "you are here" or "go this way" and nothing else. Red is a loss, a rival or a destructive action. Green is a gain.

| Area | Choice | Evidence |
|---|---|---|
| Race HUD | Place top left, large. Next gate top centre. Time top right. Minimap bottom left. Speed bottom right, largest. | Forza 4 and Midnight Club 3 layouts; `hud-shots.md` |
| Plates | Small text always sits on a dark plate. | Bare text washes out in Forza Horizon shots |
| Minimap | Local, turns with the camera, route on top, rivals as red dots. | Midnight Club 3 map art |
| City map | City dimmed, route bright, event list at the side. | Midnight Club 3, NFS Heat, NFS Unbound |
| Menus | Title at top left, list on the left, key prompts along the foot, on every screen. | Forza 4, NFS Unbound, Crew Motorfest |
| Focus | One filled yellow row. Mouse, keys and pad all move the same focus. | Crew Motorfest, NFS Heat; `standards.md` |
| Dealer | Searchable, sortable list beside one large preview. | GT4 garage table |
| Buying | One confirm panel: item, price, balance after. | GT4 quote dialog, FM7 sheet |
| Results | Finishing place large, then standings, prize and next step together. | FM7, NFS Underground 2 |
| Size | Everything scales with the window. Body text 18 units, nothing under 13. | `standards.md` |

## Left out

- A delta bar, because the game keeps no ghost or split data.
- Remapping controls.
- Any art or layout file copied from a disc.
