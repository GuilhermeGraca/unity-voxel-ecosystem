using System.Collections.Generic;
using UnityEngine;

public static class VegetationGenerator
{
    // Método responsável por criar a vegetação. Recebe a matriz de alturas do InitializeChunk para evitar cálculos redundantes da altura da superfície
    public static void GenerateVegetation(Chunk chunk, int[,] surfaceHeights)
    {
        List<Vector2Int> treePositions = new List<Vector2Int>();
        List<Vector2Int> cactusPositions = new List<Vector2Int>();

        for (int x = 0; x < Chunk.chunkSize; x++)
        {
            for (int z = 0; z < Chunk.chunkSize; z++)
            {
                float globalX = chunk.worldOffset.x * Chunk.chunkSize + x;
                float globalZ = chunk.worldOffset.y * Chunk.chunkSize + z;

                // Só tenta colocar vegetação se o ruído for suficientemente baixo
                float candidateNoise = NoiseUtils.FBm(globalX + 12345f, globalZ + 54321f, 2, 0.08f);
                if (candidateNoise > chunk.vegetationDensity) continue; // Utiliza a variável já criada no início do script

                // Vai buscar a altura diretamente à matriz que já foi calculada
                int surfaceHeight = surfaceHeights[x, z];
                if (surfaceHeight < 0 || surfaceHeight >= chunk.chunkHeight) continue;

                Vector2Int currentPos = new Vector2Int(x, z);

                Block.BlockType surfaceBlock = chunk.chunkData[x, surfaceHeight, z].blockType;

                if (surfaceBlock == Block.BlockType.GRASS)
                {
                    if (chunk.chunkData[x, surfaceHeight, z].blockType == Block.BlockType.GRASS)
                    {
                        bool canPlaceTree = true;//primeiro assume q pode meter a arvore
                        //percorre a lista de todas as posições onde já foram colocadas arvores anteriormente
                        foreach (Vector2Int existingTree in treePositions)
                        {
                            //se estivermos a tentar colocar uma arvore demasiado perto de outra então cancela
                            if (Vector2Int.Distance(currentPos, existingTree) < chunk.minTreeSpacing)
                            {
                                canPlaceTree = false; break;
                            }
                        }

                        if (canPlaceTree)//se contiada a poder colocar arvore então mete
                        {
                            treePositions.Add(currentPos);
                            GenerateOakTree(chunk, x, surfaceHeight + 1, z, globalX, globalZ);
                        }
                    }
                }
                else if (surfaceBlock == Block.BlockType.SAND || surfaceBlock == Block.BlockType.SANDSTONE)
                {
                    if (chunk.chunkData[x, surfaceHeight, z].blockType == Block.BlockType.SAND)
                    {
                        bool canPlaceCactus = true;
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

    // Método utilizado para criar uma árvore com as respetivas folhas. Recebe as coordenadas do bloco base (x, startY, z) e as coordenadas globais para o cálculo do ruído de altura da árvore.
    // A altura da árvore é determinada por um ruído adicional para criar variações, e a copa da árvore é gerada com um formato mais arredondado, utilizando um raio variável
    // para as folhas e cortando as esquinas do quadrado para dar um aspecto mais natural.
     public static void GenerateOakTree(Chunk chunk, int x, int startY, int z, float globalX, float globalZ)
    {
        float heightNoise = NoiseUtils.FBm(globalX + 30000f, globalZ + 30000f, 1, 0.1f); //arvores mais proximas teram alturas similares
        int treeHeight = Mathf.RoundToInt(Mathf.Lerp(chunk.minTreeHeight, chunk.maxTreeHeight, heightNoise));//mapeia o [0 a 1] do noise para [minTreeHeight a maxTreeHeight]

        if (startY + treeHeight + 2 >= chunk.chunkHeight) return; // Limite de altura

        // Criação do Tronco
        for (int y = 0; y < treeHeight; y++)//percorre a altura do tronco a começar acima da surface height(startY)
        {
            int blockY = startY + y;
            if (blockY < chunk.chunkHeight)
                chunk.chunkData[x, blockY, z] = new Block(Block.BlockType.OAK_WOOD, new Vector3(x, blockY, z));//mete madeira
        }

        // Criação das Folhas
        int leafTop = startY + treeHeight;
        int leafBottom = leafTop - 3; // Folhas começam 3 blocos abaixo do topo do tronco

        //ciclos percorrem uma caixa em volta de onde vai estar as folhas
        //lx ly lz posição exata no momento q se está a colocar a folha
        for (int ly = leafBottom; ly <= leafTop + 1; ly++)
        {
            //Varre verticalmente, cria a copa camada por camada:

            int dy = ly - leafTop; // Varia de -3 até +1 - variação de altura das folhas

            // Raio de cada camada:
            int currentRadius = (dy == 0 || dy == 1) ? 1 : 2;//se tiver nas duas camadas mais altas o raio é 1 senao é 2

            for (int lx = x - currentRadius; lx <= x + currentRadius; lx++)
            {
                for (int lz = z - currentRadius; lz <= z + currentRadius; lz++)
                {
                    //verifica horizontalmente cada camada baseado no raio calculado antes:

                    //dx e dz - delta: distancia em relacao ao centro da copa/tronco (x, z)
                    int dx = Mathf.Abs(lx - x);
                    int dz = Mathf.Abs(lz - z);

                    // Corta as esquinas do quadrado para arredondar a copa
                    if (dx == currentRadius && dz == currentRadius)//cantos da camada
                    {
                        bool isTopLayer = (dy == 1);
                        // 50% de chance de remover a folha na esquina nas camadas do meio
                        bool randomCut = Random.value > 0.5f;

                        // O topo é sempre arredondado, as outras camadas são arredondadas aleatoriamente
                        if (isTopLayer || randomCut)
                            continue;
                    }

                    // Verifica se a folha SAIU dos limites horizontais deste chunk
                    if (lx < 0 || lx >= Chunk.chunkSize || lz < 0 || lz >= Chunk.chunkSize)
                    {
                        if (ly >= chunk.chunkHeight) continue; // Ignora se for mais alto que o céu

                        // Calcular a posição GLOBAL desta folha
                        int globalLx = chunk.worldOffset.x * Chunk.chunkSize + lx;
                        int globalLz = chunk.worldOffset.y * Chunk.chunkSize + lz;
                        Vector3Int globalPos = new Vector3Int(globalLx, ly, globalLz);

                        // Enviar pelo "Correio" do WorldManager
                        chunk.worldManager.SetBlockGlobal(globalPos, Block.BlockType.OAK_LEAVES);
                    }
                    else
                    {
                        // Está dentro do chunk atual (limites normais)
                        if (ly >= 0 && ly < chunk.chunkHeight && chunk.chunkData[lx, ly, lz].blockType == Block.BlockType.AIR)
                        {
                            chunk.chunkData[lx, ly, lz] = new Block(Block.BlockType.OAK_LEAVES, new Vector3(lx, ly, lz));
                        }
                    }
                }
            }
        }
    }

    // Método utilizado para criar um cacto. Recebe as coordenadas do bloco base (x, startY, z) e as coordenadas globais (tal como no método acima) para o cálculo do ruído de altura do cacto.
    // O cacto só é criado se o bloco base for Sand, e a altura do cacto é determinada por um ruído adicional para criar variações.
    public static void GenerateCactus(Chunk chunk, int x, int startY, int z, float globalX, float globalZ)
    {
        // Verifica novamente se o bloco base é Sand
        if (startY > 0 && chunk.chunkData[x, startY - 1, z].blockType != Block.BlockType.SAND)
            return;

        // Determinar a altura do cacto
        float heightNoise = NoiseUtils.FBm(globalX + 60000f, globalZ + 60000f, 1, 0.15f); //calcos mais proximos provavelmente tem alturas parecidas
        int cactusHeight = Mathf.RoundToInt(Mathf.Lerp(chunk.minCactusHeight, chunk.maxCactusHeight, heightNoise));

        // Verificar se há espaço vertical suficiente para o cacto crescer
        if (startY + cactusHeight >= chunk.chunkHeight) return;

        // Criação do cacto
        for (int y = 0; y < cactusHeight; y++)
        {
            int blockY = startY + y;
            if (blockY < chunk.chunkHeight)
            {
                chunk.chunkData[x, blockY, z] = new Block(Block.BlockType.CACTUS, new Vector3(x, blockY, z));
            }
        }
    }
}
