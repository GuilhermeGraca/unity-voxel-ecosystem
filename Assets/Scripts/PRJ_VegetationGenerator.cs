using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Gerador de vegetação
/// Coloca árvores e cactos com espaçamento com ruído
/// </summary>
public static class PRJ_VegetationGenerator
{
    /// <summary>
    /// Analisa a superfície e planta vegetação
    /// Usa a matriz de alturas para evitar recalcular
    /// </summary>
    public static void GenerateVegetation(PRJ_Chunk chunk, int[,] surfaceHeights)
    {
        // Listas locais para evitar que árvores nasçam coladas umas às outras dentro do mesmo ciclo de geração
        List<Vector2Int> treePositions = new List<Vector2Int>();
        List<Vector2Int> cactusPositions = new List<Vector2Int>();

        for (int x = 0; x < PRJ_Chunk.chunkSize; x++)
        {
            for (int z = 0; z < PRJ_Chunk.chunkSize; z++)
            {
                // Converte para coordenadas de mapa globais para alimentar a consistência do Ruído Perlin (FBM)
                float globalX = chunk.worldOffset.x * PRJ_Chunk.chunkSize + x;
                float globalZ = chunk.worldOffset.y * PRJ_Chunk.chunkSize + z;

                // Usa ruído fractal pseudo-aleatório com sementes de descolamento fixas (12345/54321), para colocar vegetação apenas quando o ruído for baixo
                float candidateNoise = NoiseUtils.FBm(globalX + 12345f, globalZ + 54321f, 2, 0.08f);

                // Se o ruído da coordenada for superior ao limiar de densidade do chunk, ignora o spawn
                if (candidateNoise > chunk.vegetationDensity) continue;

                // Recupera instantaneamente da cache a altura da superfície previamente calculada (otimização)
                int surfaceHeight = surfaceHeights[x, z];
                if (surfaceHeight < 0 || surfaceHeight >= chunk.chunkHeight) continue;

                Vector2Int currentPos = new Vector2Int(x, z);

                PRJ_Block.BlockType surfaceBlock = chunk.chunkData[x, surfaceHeight, z].blockType;

                if (surfaceBlock == PRJ_Block.BlockType.GRASS)
                {
                    if (chunk.chunkData[x, surfaceHeight, z].blockType == PRJ_Block.BlockType.GRASS)
                    {
                        bool canPlaceTree = true;
                        // Validação de distância: Verifica se o ponto atual viola a distância mínima entre árvores
                        foreach (Vector2Int existingTree in treePositions)
                        {
                            if (Vector2Int.Distance(currentPos, existingTree) < chunk.minTreeSpacing)
                            {
                                canPlaceTree = false; break;
                            }
                        }

                        if (canPlaceTree)
                        {
                            treePositions.Add(currentPos);
                            // O tronco começa a crescer 1 bloco acima da relva (surfaceHeight + 1)
                            GenerateTree(chunk, x, surfaceHeight + 1, z, globalX, globalZ);
                        }
                    }
                }
                else if (surfaceBlock == PRJ_Block.BlockType.SAND || surfaceBlock == PRJ_Block.BlockType.SANDSTONE)
                {
                    if (chunk.chunkData[x, surfaceHeight, z].blockType == PRJ_Block.BlockType.SAND)
                    {
                        bool canPlaceCactus = true;
                        // Validação de distância estrita para cactos
                        foreach (Vector2Int existingCactus in cactusPositions)
                        {
                            if (Vector2Int.Distance(currentPos, existingCactus) < chunk.minCactusSpacing)
                            {
                                canPlaceCactus = false; break;
                            }
                        }

                        if (canPlaceCactus)
                        {
                            cactusPositions.Add(currentPos);
                            GenerateCactus(chunk, x, surfaceHeight + 1, z, globalX, globalZ);
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Cria uma árvore com folhas e tronco
    /// A altura varia consoante um ruído
    /// As folhas têm as esquinas cortadas para arredondar a copa
    /// O tipo de madeira e folha é aleatório
    /// </summary>
    public static void GenerateTree(PRJ_Chunk chunk, int x, int startY, int z, float globalX, float globalZ)
    {
        // Determinação da altura da árvore via ruído matemático interpolado (Lerp)
        float heightNoise = NoiseUtils.FBm(globalX + 30000f, globalZ + 30000f, 1, 0.1f);
        int treeHeight = Mathf.RoundToInt(Mathf.Lerp(chunk.minTreeHeight, chunk.maxTreeHeight, heightNoise));

        // Determinar o tipo da árvore (Oak, Birch, Dark Oak) com uma probabilidade de 1/3 para cada
        int treeType = Random.Range(0, 3);
        PRJ_Block.BlockType woodType;
        PRJ_Block.BlockType leavesType;

        if (treeType == 0)
        {
            woodType = PRJ_Block.BlockType.OAK_WOOD;
            leavesType = PRJ_Block.BlockType.OAK_LEAVES;
        }
        else if (treeType == 1)
        {
            woodType = PRJ_Block.BlockType.BIRCH_WOOD;
            leavesType = PRJ_Block.BlockType.BIRCH_LEAVES;
        }
        else
        {
            woodType = PRJ_Block.BlockType.DARK_OAK_WOOD;
            leavesType = PRJ_Block.BlockType.DARK_OAK_LEAVES;
        }

        // Aborta se a árvore ultrapassar o limite do céu do mapa (altura)
        if (startY + treeHeight + 2 >= chunk.chunkHeight) return;

        // Criação do Tronco
        for (int y = 0; y < treeHeight; y++)
        {
            int blockY = startY + y;
            if (blockY < chunk.chunkHeight)
            {
                chunk.chunkData[x, blockY, z] = new PRJ_Block(woodType, new Vector3(x, blockY, z));
                // Acopla colliders fantasmas para que os agentes ML-Agents não batam contra os troncos
                CreateWallCollider(chunk, new Vector3(x, blockY, z));
            }
        }

        // Criação das Folhas
        int leafTop = startY + treeHeight;
        int leafBottom = leafTop - 3; // Folhas começam 3 blocos abaixo do topo do tronco

        // Itera verticalmente através das camadas da copa (vai até 1 bloco acima do topo do tronco)
        for (int ly = leafBottom; ly <= leafTop + 1; ly++)
        {
            int dy = ly - leafTop; // Varia de -3 até +1
            // Estética voxel: O topo da árvore é mais estreito (raio 1 bloco), a base é mais larga (raio 2)
            int currentRadius = (dy == 0 || dy == 1) ? 1 : 2;

            // Varre a área quadrada de geração de folhas (X e Z)
            for (int lx = x - currentRadius; lx <= x + currentRadius; lx++)
            {
                for (int lz = z - currentRadius; lz <= z + currentRadius; lz++)
                {
                    int dx = Mathf.Abs(lx - x);
                    int dz = Mathf.Abs(lz - z);

                    // Algoritmo de suavização dos cantos: corta as esquinas do quadrado para arredondar a copa
                    if (dx == currentRadius && dz == currentRadius)
                    {
                        bool isTopLayer = (dy == 1);
                        // 50% de chance de remover a folha na esquina nas camadas do meio
                        bool randomCut = Random.value > 0.5f;

                        // Pode não criar o bloco no canto
                        // Confere um aspeto circular mais natural
                        if (isTopLayer || randomCut)
                            continue;
                    }

                    // Segurança inter-chunk: Verifica se a folha saiu para fora do tamanho limite horizontal do chunk (16x16)
                    if (lx < 0 || lx >= PRJ_Chunk.chunkSize || lz < 0 || lz >= PRJ_Chunk.chunkSize)
                    {
                        if (ly >= chunk.chunkHeight) continue; // Ignora se for mais alto que o céu

                        // Calcula a posição global absoluta do bloco da folha
                        int globalLx = chunk.worldOffset.x * PRJ_Chunk.chunkSize + lx;
                        int globalLz = chunk.worldOffset.y * PRJ_Chunk.chunkSize + lz;
                        Vector3Int globalPos = new Vector3Int(globalLx, ly, globalLz);

                        // Envia para o buffer global do WorldManager processar na vizinhança
                        chunk.worldManager.SetBlockGlobal(globalPos, leavesType);
                    }
                    else
                    {
                        // Bloco foliar interno ao próprio chunk: coloca apenas se for ar/vazio
                        if (ly >= 0 && ly < chunk.chunkHeight && chunk.chunkData[lx, ly, lz].blockType == PRJ_Block.BlockType.AIR)
                        {
                            chunk.chunkData[lx, ly, lz] = new PRJ_Block(leavesType, new Vector3(lx, ly, lz));
                        }
                    }
                }
            }
        }
    }

    /// <summary>
    /// Cria um cacto com altura baseada em ruído
    /// Só cresce se a base for de areia
    /// </summary>
    public static void GenerateCactus(PRJ_Chunk chunk, int x, int startY, int z, float globalX, float globalZ)
    {
        // Dupla validação de segurança: garante que a base de sustentação inferior é estritamente Sand
        if (startY > 0 && chunk.chunkData[x, startY - 1, z].blockType != PRJ_Block.BlockType.SAND)
            return;

        // Determinar a altura do cacto
        float heightNoise = NoiseUtils.FBm(globalX + 60000f, globalZ + 60000f, 1, 0.15f);
        int cactusHeight = Mathf.RoundToInt(Mathf.Lerp(chunk.minCactusHeight, chunk.maxCactusHeight, heightNoise));

        // Verificar se há espaço suficiente para o cacto crescer
        if (startY + cactusHeight >= chunk.chunkHeight) return;

        // Criação do cacto
        for (int y = 0; y < cactusHeight; y++)
        {
            int blockY = startY + y;
            if (blockY < chunk.chunkHeight)
            {
                chunk.chunkData[x, blockY, z] = new PRJ_Block(PRJ_Block.BlockType.CACTUS, new Vector3(x, blockY, z));
                // Cria colliders fantasmas para desvio dos agentes RL
                CreateWallCollider(chunk, new Vector3(x, blockY, z));
            }
        }
    }

    /// <summary>
    /// Cria um colisor invisível com a tag Wall
    /// Usado para os agentes se desviarem
    /// </summary>
    private static void CreateWallCollider(PRJ_Chunk chunk, Vector3 localPos)
    {
        Vector3 worldPos = chunk.transform.position + localPos;
        GameObject wall = new GameObject("InvisibleWall");
        wall.transform.position = worldPos;
        wall.transform.SetParent(chunk.transform);
        BoxCollider bc = wall.AddComponent<BoxCollider>();
        bc.size = new Vector3(1.1f, 1f, 1.1f); // Dimensão com pequena tolerância extra - Z fighting
        wall.tag = "Wall";
    }
}
