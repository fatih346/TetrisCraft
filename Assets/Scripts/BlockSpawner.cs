using System.Collections.Generic;
using UnityEngine;

namespace TetrisCraft
{
    [AddComponentMenu("TetrisCraft/Block Spawner")]
    [RequireComponent(typeof(WorldGenerator))]
    public class BlockSpawner : MonoBehaviour
    {
        [SerializeField] private WorldGenerator worldGenerator;
        [SerializeField, Min(0.05f)] private float dropInterval = 0.5f;
        [SerializeField, Min(1)] private int spawnHeightPadding = 12;
        [SerializeField] private Transform activePiecesParent;

        private FallingTetromino activeTetromino;
        private float dropTimer;

        private class FallingTetromino
        {
            public WorldGenerator.TetrominoShape shape;
            public List<Transform> blocks;
            public Vector3Int origin;
            public int rotation;
        }

        private void Awake()
        {
            if (worldGenerator == null)
            {
                worldGenerator = GetComponent<WorldGenerator>();
            }

            if (activePiecesParent == null)
            {
                var parent = new GameObject("Active Tetrominoes");
                parent.transform.SetParent(transform, false);
                activePiecesParent = parent.transform;
            }
        }

        private void Update()
        {
            if (worldGenerator == null || worldGenerator.ShapeCount == 0)
            {
                return;
            }

            if (activeTetromino == null)
            {
                SpawnTetromino();
                return;
            }

            dropTimer += Time.deltaTime;
            if (dropTimer >= dropInterval)
            {
                dropTimer = 0f;
                StepDown();
            }
        }

        private void SpawnTetromino()
        {
            var shape = worldGenerator.GetRandomShape();
            int rotation = Random.Range(0, 4);

            int spawnY = Mathf.Max(worldGenerator.GetTopmostOccupiedHeight() + spawnHeightPadding, worldGenerator.BaseLayers + spawnHeightPadding);
            var origin = new Vector3Int(worldGenerator.GridWidth / 2, spawnY, worldGenerator.GridDepth / 2);

            if (!FindValidSpawnOrigin(ref origin, shape, rotation))
            {
                Debug.LogWarning("BlockSpawner: Unable to find space to spawn new tetromino.");
                activeTetromino = null;
                return;
            }

            var falling = new FallingTetromino
            {
                shape = shape,
                origin = origin,
                rotation = rotation,
                blocks = new List<Transform>(shape.cells.Length)
            };

            foreach (var cell in shape.cells)
            {
                var grid = origin + worldGenerator.RotateCell(cell, rotation);
                var block = worldGenerator.SpawnPreviewBlock(grid, shape.color, activePiecesParent);
                falling.blocks.Add(block);
            }

            UpdateBlockPositions(falling);
            activeTetromino = falling;
        }

        private bool FindValidSpawnOrigin(ref Vector3Int origin, WorldGenerator.TetrominoShape shape, int rotation)
        {
            const int maxIterations = 64;
            var candidate = origin;
            for (int i = 0; i < maxIterations; i++)
            {
                if (worldGenerator.CanPlace(shape, candidate, rotation))
                {
                    origin = candidate;
                    return true;
                }

                candidate += Vector3Int.up;
            }

            return false;
        }

        private void StepDown()
        {
            if (activeTetromino == null) return;

            var falling = activeTetromino;
            var nextOrigin = falling.origin + Vector3Int.down;

            if (worldGenerator.CanPlace(falling.shape, nextOrigin, falling.rotation))
            {
                falling.origin = nextOrigin;
                UpdateBlockPositions(falling);
            }
            else
            {
                FinaliseFallingTetromino(falling);
            }
        }

        private void FinaliseFallingTetromino(FallingTetromino falling)
        {
            worldGenerator.AttachTetromino(falling.shape, falling.origin, falling.rotation, falling.blocks);
            activeTetromino = null;
            dropTimer = 0f;
        }

        private void UpdateBlockPositions(FallingTetromino falling)
        {
            for (int i = 0; i < falling.shape.cells.Length; i++)
            {
                var grid = falling.origin + worldGenerator.RotateCell(falling.shape.cells[i], falling.rotation);
                var block = falling.blocks[i];
                if (block == null) continue;
                block.position = worldGenerator.GridToWorld(grid);
                block.localScale = Vector3.one * worldGenerator.BlockSize;
            }
        }
    }
}
