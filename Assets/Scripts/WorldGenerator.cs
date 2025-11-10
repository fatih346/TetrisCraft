using System;
using System.Collections.Generic;
using UnityEngine;

namespace TetrisCraft
{
    [AddComponentMenu("TetrisCraft/World Generator")]
    public class WorldGenerator : MonoBehaviour
    {
        [Serializable]
        public struct TetrominoShape
        {
            public string name;
            public Vector3Int[] cells;
            public Color color;
        }

        [Header("World Settings")]
        [SerializeField, Min(8)] private int gridWidth = 32;
        [SerializeField, Min(8)] private int gridDepth = 32;
        [SerializeField, Min(1)] private int baseLayers = 4;
        [SerializeField, Min(0.25f)] private float blockSize = 1f;
        [SerializeField] private int randomSeed = 0;

        [Header("References")]
        [SerializeField] private GameObject blockPrefab;
        [SerializeField] private Transform blocksParent;

        [Header("Tetromino Library")]
        [SerializeField] private TetrominoShape[] shapes;

        private readonly Dictionary<Vector3Int, Transform> occupiedCells = new Dictionary<Vector3Int, Transform>();
        private System.Random prng;

        private static readonly int BaseMapColor = Shader.PropertyToID("_BaseColor");

        public int GridWidth => Mathf.Max(1, gridWidth);
        public int GridDepth => Mathf.Max(1, gridDepth);
        public int BaseLayers => Mathf.Max(0, baseLayers);
        public float BlockSize => Mathf.Max(0.1f, blockSize);
        public int ShapeCount => shapes?.Length ?? 0;

        private void Awake()
        {
            EnsureParent();
            EnsureShapes();
            EnsureRandom();
            EnsureBlockPrefab();
        }

        private void Start()
        {
            GenerateWorld();
        }

        private void EnsureParent()
        {
            if (blocksParent != null) return;
            var parent = new GameObject("Generated Blocks");
            parent.transform.SetParent(transform, false);
            blocksParent = parent.transform;
        }

        private void EnsureShapes()
        {
            if (shapes != null && shapes.Length > 0) return;
            shapes = CreateDefaultShapes();
        }

        private void EnsureRandom()
        {
            prng = randomSeed == 0 ? new System.Random(Environment.TickCount) : new System.Random(randomSeed);
        }

        private void EnsureBlockPrefab()
        {
            if (blockPrefab != null) return;

            var temp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            temp.name = "GeneratedBlockPrefab";
            temp.transform.localScale = Vector3.one;

            if (temp.TryGetComponent<Collider>(out var collider))
            {
#if UNITY_EDITOR
                if (Application.isPlaying)
                {
                    Destroy(collider);
                }
                else
                {
                    DestroyImmediate(collider);
                }
#else
                Destroy(collider);
#endif
            }

            var renderer = temp.GetComponent<Renderer>();
            if (renderer != null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("HDRP/Lit");
                }

                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                if (shader != null)
                {
                    renderer.sharedMaterial = new Material(shader);
                }
            }

            temp.hideFlags = HideFlags.HideAndDontSave;
            temp.SetActive(false);
            blockPrefab = temp;
        }

        [ContextMenu("Regenerate World")]
        public void GenerateWorld()
        {
            ClearWorld();
            EnsureRandom();

            if (ShapeCount == 0)
            {
                Debug.LogWarning("WorldGenerator: No tetromino shapes defined.");
                return;
            }

            for (int y = 0; y < BaseLayers; y++)
            {
                int placements = 0;
                int maxAttempts = GridWidth * GridDepth;

                while (placements < maxAttempts)
                {
                    var shape = GetRandomShape();
                    int rotation = prng.Next(0, 4);
                    var origin = new Vector3Int(
                        prng.Next(0, GridWidth),
                        y,
                        prng.Next(0, GridDepth)
                    );

                    if (CanPlace(shape, origin, rotation))
                    {
                        PlaceStaticTetromino(shape, origin, rotation);
                    }

                    placements++;
                }
            }
        }

        public void ClearWorld()
        {
            foreach (var entry in occupiedCells)
            {
                if (entry.Value == null) continue;
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    DestroyImmediate(entry.Value.gameObject);
                    continue;
                }
#endif
                Destroy(entry.Value.gameObject);
            }

            occupiedCells.Clear();

            if (blocksParent == null) return;

            var tempList = new List<Transform>();
            foreach (Transform child in blocksParent)
            {
                tempList.Add(child);
            }

            foreach (var child in tempList)
            {
#if UNITY_EDITOR
                if (!Application.isPlaying)
                {
                    DestroyImmediate(child.gameObject);
                    continue;
                }
#endif
                Destroy(child.gameObject);
            }
        }

        public TetrominoShape GetRandomShape()
        {
            EnsureShapes();
            if (ShapeCount == 0) throw new InvalidOperationException("No tetromino shapes defined.");
            int index = prng?.Next(ShapeCount) ?? UnityEngine.Random.Range(0, ShapeCount);
            return shapes[index];
        }

        public bool CanPlace(TetrominoShape shape, Vector3Int origin, int rotation)
        {
            foreach (var cell in shape.cells)
            {
                var grid = origin + RotateCell(cell, rotation);
                if (grid.x < 0 || grid.x >= GridWidth ||
                    grid.z < 0 || grid.z >= GridDepth ||
                    grid.y < 0)
                {
                    return false;
                }

                if (occupiedCells.ContainsKey(grid))
                {
                    return false;
                }
            }

            return true;
        }

        public Vector3 GridToWorld(Vector3Int gridPosition)
        {
            var offset = Vector3.one * (BlockSize * 0.5f);
            return new Vector3(
                gridPosition.x * BlockSize,
                gridPosition.y * BlockSize,
                gridPosition.z * BlockSize) + offset;
        }

        public Vector3Int WorldToGrid(Vector3 worldPosition)
        {
            return new Vector3Int(
                Mathf.RoundToInt((worldPosition.x - BlockSize * 0.5f) / BlockSize),
                Mathf.RoundToInt((worldPosition.y - BlockSize * 0.5f) / BlockSize),
                Mathf.RoundToInt((worldPosition.z - BlockSize * 0.5f) / BlockSize)
            );
        }

        public Vector3Int RotateCell(Vector3Int cell, int rotation)
        {
            rotation = ((rotation % 4) + 4) % 4;
            switch (rotation)
            {
                case 1: return new Vector3Int(-cell.z, cell.y, cell.x);
                case 2: return new Vector3Int(-cell.x, cell.y, -cell.z);
                case 3: return new Vector3Int(cell.z, cell.y, -cell.x);
                default: return cell;
            }
        }

        public Transform SpawnPreviewBlock(Vector3Int grid, Color color, Transform parent)
        {
            var block = CreateBlockInstance(parent);
            PositionAndTintBlock(block, grid, color);
            return block;
        }

        public void AttachTetromino(TetrominoShape shape, Vector3Int origin, int rotation, IList<Transform> blockInstances)
        {
            if (blockInstances == null) throw new ArgumentNullException(nameof(blockInstances));
            if (blockInstances.Count != shape.cells.Length)
            {
                throw new ArgumentException("Block instance count does not match tetromino cell count.");
            }

            for (int i = 0; i < shape.cells.Length; i++)
            {
                var grid = origin + RotateCell(shape.cells[i], rotation);
                var block = blockInstances[i];
                if (block == null) continue;
                block.SetParent(blocksParent, true);
                PositionAndTintBlock(block, grid, shape.color);
                occupiedCells[grid] = block;
            }
        }

        public int GetTopmostOccupiedHeight()
        {
            int max = 0;
            foreach (var cell in occupiedCells.Keys)
            {
                if (cell.y > max) max = cell.y;
            }

            return Mathf.Max(max, BaseLayers);
        }

        private void PlaceStaticTetromino(TetrominoShape shape, Vector3Int origin, int rotation)
        {
            for (int i = 0; i < shape.cells.Length; i++)
            {
                var grid = origin + RotateCell(shape.cells[i], rotation);
                var block = CreateBlockInstance(blocksParent);
                PositionAndTintBlock(block, grid, shape.color);
                occupiedCells[grid] = block;
            }
        }

        private Transform CreateBlockInstance(Transform parent)
        {
            EnsureBlockPrefab();
            var instance = Instantiate(blockPrefab, parent);
            instance.name = "TetrisBlock";
            instance.SetActive(true);
            return instance.transform;
        }

        private void PositionAndTintBlock(Transform block, Vector3Int grid, Color color)
        {
            block.position = GridToWorld(grid);
            block.localScale = Vector3.one * BlockSize;

            if (block.TryGetComponent<Renderer>(out var renderer))
            {
                if (renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty(BaseMapColor))
                {
                    var runtimeMaterial = renderer.material;
                    runtimeMaterial.SetColor(BaseMapColor, color);
                }
                else
                {
                    renderer.material.color = color;
                }
            }
        }

        private TetrominoShape[] CreateDefaultShapes()
        {
            return new[]
            {
                new TetrominoShape
                {
                    name = "I",
                    color = new Color(0.0f, 0.9f, 0.9f),
                    cells = new[]
                    {
                        new Vector3Int(0, 0, 0),
                        new Vector3Int(1, 0, 0),
                        new Vector3Int(-1, 0, 0),
                        new Vector3Int(-2, 0, 0),
                    }
                },
                new TetrominoShape
                {
                    name = "J",
                    color = new Color(0.2f, 0.3f, 0.9f),
                    cells = new[]
                    {
                        new Vector3Int(0, 0, 0),
                        new Vector3Int(-1, 0, 0),
                        new Vector3Int(1, 0, 0),
                        new Vector3Int(1, 0, 1),
                    }
                },
                new TetrominoShape
                {
                    name = "L",
                    color = new Color(0.9f, 0.5f, 0.1f),
                    cells = new[]
                    {
                        new Vector3Int(0, 0, 0),
                        new Vector3Int(-1, 0, 0),
                        new Vector3Int(1, 0, 0),
                        new Vector3Int(-1, 0, 1),
                    }
                },
                new TetrominoShape
                {
                    name = "O",
                    color = new Color(0.95f, 0.9f, 0.2f),
                    cells = new[]
                    {
                        new Vector3Int(0, 0, 0),
                        new Vector3Int(1, 0, 0),
                        new Vector3Int(0, 0, 1),
                        new Vector3Int(1, 0, 1),
                    }
                },
                new TetrominoShape
                {
                    name = "S",
                    color = new Color(0.3f, 0.9f, 0.3f),
                    cells = new[]
                    {
                        new Vector3Int(0, 0, 0),
                        new Vector3Int(1, 0, 0),
                        new Vector3Int(0, 0, 1),
                        new Vector3Int(-1, 0, 1),
                    }
                },
                new TetrominoShape
                {
                    name = "T",
                    color = new Color(0.7f, 0.2f, 0.8f),
                    cells = new[]
                    {
                        new Vector3Int(0, 0, 0),
                        new Vector3Int(-1, 0, 0),
                        new Vector3Int(1, 0, 0),
                        new Vector3Int(0, 0, 1),
                    }
                },
                new TetrominoShape
                {
                    name = "Z",
                    color = new Color(0.9f, 0.2f, 0.2f),
                    cells = new[]
                    {
                        new Vector3Int(0, 0, 0),
                        new Vector3Int(-1, 0, 0),
                        new Vector3Int(0, 0, 1),
                        new Vector3Int(1, 0, 1),
                    }
                },
                new TetrominoShape
                {
                    name = "Pillar",
                    color = new Color(0.4f, 0.8f, 1f),
                    cells = new[]
                    {
                        new Vector3Int(0, 0, 0),
                        new Vector3Int(0, 1, 0),
                        new Vector3Int(0, 2, 0),
                        new Vector3Int(0, 3, 0),
                    }
                }
            };
        }
    }
}
