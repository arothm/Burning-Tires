# The 54 km² map

Requested on 2026-12-22: a map with an area of 54 km² and the variety of a map like NFS Heat's. That game is a reference for scale and variety only; the layout, regions and names here are our own.

![Proposed layout](map-plan.png)

Status: **built** (December 2026). The sections below are the plan it was built from; "How it is built" at the end says where things are.

## Size

- 54 km² of land, not counting the sea. Today's city is 2.4 × 2.4 km (5.8 km²).
- The regions fit inside the 12 × 12 km terrain the game already has. Today everything outside the city is scenery.

## Regions

| Region | km² | What makes it different |
| --- | --- | --- |
| Downtown | 5.2 | Today's city on a new street plan: towers, a central roundabout, diagonal boulevards, ring roads, the skyway, the river and its bridges |
| Old Town | 2.0 | Narrow brick streets, squares, a market hall, tight corners |
| Beachfront | 1.3 | Hotels, palms, promenade, pier, neon at night |
| Harbour | 2.5 | Container stacks, cranes, warehouses, drift yards |
| Industrial Belt | 7.0 | Factories, tank farms, rail yard, wide truck roads |
| Suburbs | 3.4 | Houses with gardens, curved residential streets, a mall |
| Uptown | 1.9 | Villas on the slope above the city, viewpoints |
| Canyon Hills | 9.3 | Dry rock canyon, hairpins, a lake with a dam |
| Pine Highlands | 7.3 | Forest, fog, tunnels, mountain villages |
| Farmland | 6.1 | Fields, barns, long straights, dirt shortcuts |
| Airfield & Speedway | 8.2 | Old runway for drag races, a proper race circuit |

Main roads: a motorway ring with a link through Downtown, a mountain pass from Canyon Hills to the airfield, and a coast road.

## Road variety

The user's note on today's city: "just square blocks, it needs more road variety". So every region has its own road pattern, and no region is a square grid:

- **Downtown:** boulevards leaving a central roundabout at uneven angles, two ring roads, neighbourhoods turned to different angles, one-way pairs, alleys, underpasses and the skyway.
- **Old Town:** short, narrow, crooked streets and squares. **Suburbs:** loops and closes. **Uptown:** one road winding up the slope.
- **Harbour and Industrial Belt:** wide truck roads, yards to cut through, rail crossings.
- **Outside the city:** hairpins, tunnels, a dam road, dirt shortcuts, long straights, motorway junctions with ramps.

## What has to change in the game

1. **Roads.** The city is a grid of straight lines that is bent afterwards (`CityLayout`). The new regions need a general road network: curved roads with height, junctions, ramps, bridges and tunnels. Traffic, police, races, the minimap and the spawn points all read the grid today and move to the new network. Downtown is laid out again too: the square grid goes.
2. **Loading.** The whole city is one scene that loads at once. A map nine times larger has to load in tiles around the car, with simple versions of far tiles, or it will not fit in a phone's memory.
3. **Terrain.** Finer ground near the roads, the coast and sea, and ground that follows the roads.
4. **Content.** Buildings, plants and props per region, made by the generators.
5. **Game.** Races, dealers, garages and tuning shops spread over the regions; the map screen gets zoom and region names; fast travel between owned garages.

## Order of work

Each stage ends with screenshots for approval.

1. Road network, terrain and coast, driveable without buildings.
2. Tile loading, and moving traffic, police, races and the map screen to the new network.
3. City regions: Old Town, Beachfront, Uptown, Suburbs.
4. Work regions: Harbour, Industrial Belt.
5. Country regions: Canyon Hills, Pine Highlands, Farmland, Airfield & Speedway. This includes point 12 step 4 (trees, plants and ground), so that work is done once.
6. Races and locations spread over the map, then performance on PC and phones.

## How it is built

| What | Where |
| --- | --- |
| Road graph, blocks, places, regions | `WorldPlan`, `WorldPlanGraph` (editor) → `Resources/World/map.bytes` → `CityLayout` (game) |
| Road surfaces, markings, bridges, skyway | `RoadGen` |
| Tunnels, railway and level crossing | `WorksGen` |
| City blocks, yards | `BlockGen`, `YardGen` |
| Houses, farms, cabins, airfield, circuit, beach | `SceneryGen`, `Buildings` |
| Land, trees, grass | `TerrainGen`, `TreeGen` |
| 512 m tiles and the far view | `Tiles` (editor), `WorldStream` (game) |

Tunnels appear by themselves wherever a road runs more than 10 m below the natural land for 56 m or longer.
