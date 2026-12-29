# Invasion Level Workshop

Open **Tools > Invasion > Level Editor**. The window contains a Unity Scene View beside the tool panel. Choose **Levels** to edit Twin Crossings or **+ New** for an empty draft. The workshop edits the active scene. Save before switching levels.

## Build a playable map

1. Under **Settings > Level & grid**, name the level and set columns, rows, cell size and the height of one elevation step. Return to **Paint** and choose **Top** for a top-down view or **Iso** for an angled view. The grid is on the XZ plane with (0, 0) at the southwest corner.
2. Select a brush to start painting in the embedded Scene View. Pick HiveMind, then click a starting cell. Place CrystalMain and optional secondary crystals. Structures stamp a flat platform at the brush height. They replace terrain inside the footprint. Leave enough room for the full footprint.
3. Drag the **Path** brush to connect platforms. Each stroke paints a single-cell-wide route with automatic turns, ends and junctions. Connect by edges, not diagonals. Platforms can form larger walkable islands. Bridges cross voids. Ground is scenery. Empty space has no navigation.
4. For a ramp or staircase, set the brush to the lower elevation and point it toward the higher end. Place one slope cell between two tiles exactly one height step apart. North increases Z. Only the highest layer can be walkable. Bridges cannot cross above a second playable route.
5. Use **Inspect** on a tower for its radii. Green represents deployment, yellow guard range and red weapon range. The tower tool controls the footprint and balance for every use of a prefab. Erase a structure to move it. Its platform stays until erased separately.
6. Set start position with the **Camera** brush. **Settings > Game camera** controls yaw, distance multiplier and automatic or custom bounds. Custom bounds use grid coordinates.
7. **Validate + bake** checks connectivity, structures and actual NavMesh reachability and saves the scene. **Play level** does the same and enters Play Mode. Stop to return to editing. **Settings > Thumbnail** captures the map for the campaign list.
8. **Settings > Add to build** publishes the draft. **Levels** supports copy, reorder, edit and deletion. Each level owns one scene, a generated navigation cache, and optionally a PNG under Assets/Scenes/Levels. Use the workshop to copy or delete levels so campaign paths and IDs stay consistent.

## Terrain layers and materials

In **Paint > Tile set**, choose **Grotto**, **Drain**, **Neon** or **Classic**. The six terrain icons show the selected set at the current grid scale. They preview standalone tiles in their default orientation. Selection affects new strokes, including structure platforms. Mix sets freely on one board. Existing scenes default to Classic. Each new set includes ground, path, platform, bridge, ramp and stairs. Straight paths align with their neighbors and intersections use an open floor.

1. Paint **Ground** at elevation 0, press **E** and paint the same square again. The second ground block sits on top. Each layer retains its own tile set. Use **Top** for precise alignment.
2. Place a **Path** or **Platform** one step higher for a walkable cap. Painting at the same elevation replaces that layer. The brush places individual blocks, so fill any gaps manually.
3. Use **Q / E** to choose an elevation before inspecting or erasing. Erasing targets just that layer. At the structure elevation, erase the structure first and then its platform. Moving a walkable surface to another height replaces the previous walkable surface. Lower ground stays in place.
4. Validate and bake after editing. The editor and game apply the shared Surface material when they combine the meshes. See [the model sheet](Tools/Tiles/Kit.png) and [source notes](Tools/Tiles/README.md).

## Scene View controls

| Input | Action |
| --- | --- |
| P / Escape | Toggle painting / leave painting |
| Left click or drag | Apply the current brush |
| Q / E | Lower / raise the brush |
| A / D | Rotate the slope or structure in quarter turns |
| X | Select eraser |
| Ctrl+Z / Ctrl+Y | Undo / redo paint strokes |
| Alt + mouse | Normal Scene View navigation |

## Territory and progression

A destroyed secondary opens its radius and its navigation route from the HiveMind. To change ownership, select a secondary in **Deployment ownership**, choose **Assign route** and paint the relevant path, bridge or slope cells. Only that tower being down unlocks those cells. **Restore automatic** removes the override. Platform radii, energy bonuses and the shared rebuild timer use the global rules.

Each campaign entry has a permanent numeric ID. Reordering changes sequence without rewriting saved clears. Published levels can require the preceding published level, another level ID and an event. Avoid circular prerequisites. The main menu starts the first available uncleared level, then falls back to the first available level. There is no player-facing level picker yet.

Checking a card in **Progression** sets its global clear requirement to the current ID. A card can also specify an unlock event in **Tools > Invasion > Monsters**. Either condition unlocks it. An event without a level is a secret-only card. Neither requirement means a starter card. Keep at least one starter monster. A level can grant an event on victory. Gameplay code can grant the same key with `SiegeCampaign.GrantEvent("hidden_nest")`. Events are saved locally.

## Shared assets

- **Data/Resources/SiegeRules.asset** holds the global energy economy, deck, soldier prefabs, materials, skybox, deployment and rebuild rules.
- **Prefabs/SiegeWorld.prefab** supplies the shared camera rig, lights, audio, HUD and managers.
- **Data/Resources/SiegeCampaign.asset** holds order, metadata, build membership and progression.
- **Tools > Invasion > Towers** and **Monsters** edit shared assets. After footprint changes, reopen and validate affected maps. The generated preview is disposable. Save layout changes through the level workshop.

## Model previews

Open **Tools > Invasion > Monsters** or **Towers**. Search the left library, select an asset and edit its properties on the right. Drag the center preview to orbit, Shift-drag to pan and scroll to zoom. **Rotate** toggles automatic rotation. Double-click or use **Fit** to reset the view. **Visuals** edits shared renderer materials. Use **Reload** to pick up external prefab edits. The viewer renders static mesh and skinned mesh geometry without running gameplay scripts, particles or animations.
