# TetrisCraft

TetrisCraft is a Unity 3D sandbox that fuses voxel terrain with falling Tetris pieces. The world is assembled from colourful tetromino blocks that lock into the landscape, letting players explore a living mosaic of Tetris formations.

## Project Layout

- `Assets/Scenes/MainScene.unity` – preconfigured scene with lighting, skybox, player rig, and world manager.
- `Assets/Scripts/WorldGenerator.cs` – builds the initial voxel terrain using tetromino motifs and manages occupied grid cells.
- `Assets/Scripts/BlockSpawner.cs` – periodically drops new tetromino clusters that descend, collide with the terrain, and attach permanently.
- `Assets/Scripts/PlayerController.cs` – first-person controller with sprint, jump, and mouse-look for navigating the voxel world.
- `Assets/Prefabs/` – reserved for reusable block or gameplay prefabs.
- `Assets/Textures/` – placeholder for surface textures or palette atlases.

## Getting Started

1. Open the folder in Unity 2021.3 LTS (or newer).
2. Load `Assets/Scenes/MainScene.unity`.
3. Enter Play mode to watch the generator build the base terrain and spawn falling tetrominoes.

### Optional Tweaks

- Adjust grid dimensions, base layer count, or block size directly on the `World Manager` object.
- Change fall cadence or spawn height padding on the `Block Spawner` component.
- Supply a custom cube prefab in `WorldGenerator.blockPrefab` for stylised visuals (e.g., meshes with emission, normals, or VFX).

## Notes

- The generator auto-creates block materials via runtime shaders; for SRP-specific setups, replace the generated material with your pipeline’s preferred shader.
- Falling pieces create new parents automatically; when everything is locked the terrain becomes part of the static world grid.
- The project ships without custom textures or prefabs to keep the repository lightweight—drop your own assets into the reserved folders.