using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class Chunk : MonoBehaviour
{
    [Header("Dimensões e Dados")]
    public const int chunkSize = 16; // Define a largura e profundidade do chunk (16x16 blocos)
    public int chunkHeight = 128;    // Define a altura do chunk
    public Vector2Int worldOffset;   // Coordenada do chunk no mundo (em chunks)

    public Block[,,] chunkData;       // Guarda os blocos do chunk, acedidos por chunkData[x, y, z] - COORDENADAS LOCAIS
    public Material chunkMaterial;    // Material usado para renderizar o chunk, atribuído pelo WorldManager
    public WorldManager worldManager; // Referência ao WorldManager para aceder os chunks vizinhos

    [Header("Terrain Shaping (usado para a superfice)")]
    public float seaLevel = 64f;       // Corresponde à altura minima da "superfície" do terreno (o nível do mar)
    public float maxHeight = 128f;     // Altura máxima das montanhas
    public float detailAmplitude = 3f; // Altura das pequenas lombadas
    public float exponent = 2f;        // Expoente para o shaping do terreno

    [Header("Ruído Base (usado na camada de pedra)")]
    public float scale = 0.05f;     // Representa a frequência do Perlin Noise, quanto maior, mais "ondulado"
    public int octaves = 4;         // Representa o número de camadas de Perlin Noise
    public int minStoneHeight = 64; // Ponto mais fundo da pedra
    public int maxStoneHeight = 80; // Pico máximo da pedra debaixo de terra

    [Header("Cavernas - 3D Perlin normal")]
    public bool hasPerlin3DCaves = true; // Flag para ativar/desativar cavernas de Perlin Noise 3D
    public float caveScale = 0.08f;      // Escala do ruído para as cavernas, quanto maior, cavernas maiores e mais espaçadas, quanto menor, cavernas menores e mais frequentes
    public float caveThreshold = 0.63f;  // Limiar para determinar onde as cavernas são escavadas, quanto maior, menos cavernas haverá, quanto menor, mais cavernas haverá
    public int caveMargin = 4;           // Margem de segurança para evitar que as cavernas escavem até a superfície

    [Header("Cavernas - Perlin Worms")]
    public bool hasPerlinWormCaves = true; // Flag para ativar/desativar cavernas de Perlin Worm                             
    public int steps = 400;                // Comprimento do túnel
    public float radius = 2.5f;            // Grossura do túnel
    public float stepSize = 1.0f;          // Distância entre cada passo do worm, quanto maior, mais "ondulado" será o túnel, quanto menor, mais "reto" será o túnel
    public float directionScale = 0.05f;   // Define o quão errático é o movimento do worm, quanto maior, mais errático, quanto menor, mais suave

    [Header("Biomas")]
    public float biomeScale = 0.003f;     // Escala do ruído para os biomas, quanto maior, biomas menores e mais misturados, quanto menor, biomas maiores e mais suaves
    public float desertThreshold = 0.58f; // Limiar para determinar se é deserto ou floresta. Acima deste valor = deserto, quanto maior, menos deserto haverá, quanto menor, mais deserto haverá
    public float iceThreshold = 0.33f;    // Limiar para determinar se é gelo ou floresta. Abaixo deste valor = gelo, quanto menor, menos gelo haverá, quanto maior, mais gelo haverá

    [Header("Vegetação")]
    public float vegetationDensity = 0.25f; // 25% de chance de vegetação por bloco de superfície
    public int minTreeHeight = 4;           // Altura mínima das árvores
    public int maxTreeHeight = 8;           // Altura máxima das árvores
    public int minCactusHeight = 2;         // Altura mínima dos cactos
    public int maxCactusHeight = 5;         // Altura máxima dos cactos
    public int minTreeSpacing = 15;         // Distância mínima entre árvores
    public int minCactusSpacing = 8;        // Distância mínima entre cactos

    // Esta variável é usada para marcar o chunk como "sujo" quando precisa ser redesenhado, por exemplo, após a aplicação de blocos pendentes dos vizinhos. O WorldManager pode 
    // definir esta flag para true quando um chunk vizinho for modificado, indicando que este chunk precisa ser redesenhado na próxima atualização
    [HideInInspector]
    public bool isDirty = false;

    public enum BiomeType { TEMPERATE, DESERT, ICE } // Enum com os tipos de biomas existentes

    // Cache dos chunks vizinhos, guarda referencias aos chunks vizinhos quando se tá a desenhar o chunk atual, os valores vão sendo sobreescritos
    private Chunk neighborLeft, neighborRight, neighborFront, neighborBack;

    public void Initialize(Vector2Int offset, Material mat, WorldManager manager)
    {
        worldOffset = offset;
        chunkMaterial = mat;
        worldManager = manager;
        InitializeChunk();
    }

    void Start()
    {
        // O chunk é inicializado pelo WorldManager, que chama o método Initialize, portanto, não é necessário chamar InitializeChunk aqui. Ao chamar InitializeChunk
        // aqui iria causar problemas, pois seria chamado antes do WorldManager configurar as variáveis necessárias (como worldOffset, chunkMaterial e worldManager), o que
        // poderia levar a erros ou comportamento inesperado
    }

    void Update()
    {
        if (isDirty)
        {
            DrawChunk();
            isDirty = false;
        }
    }

    // Método para determinar o bioma baseado nas coordenadas globais do bloco
    BiomeType GetBiome(float globalX, float globalZ)
    {
        float biomeNoise = NoiseUtils.FBm(globalX, globalZ, 3, biomeScale);

        if (biomeNoise > desertThreshold)
            return BiomeType.DESERT;
        else if (biomeNoise < iceThreshold)
            return BiomeType.ICE;
        else
            return BiomeType.TEMPERATE;
    }

    // Ao contrário da versão anterior deste método, que atribuía um bloco de superfície fixo para cada bioma, esta nova versão utiliza um ruído adicional para criar variações
    // dentro do mesmo bioma, resultando num terreno mais "realista"
    Block.BlockType GetSurfaceBlock(BiomeType biome, float globalX, float globalY)
    {
        //Scale a 0.1f-Zoom in, muitas variações 
        float noise = NoiseUtils.FBm(globalX, globalY, 4, 0.1f); 

        switch (biome)
        {
            case BiomeType.DESERT:
                // Se o ruído for alto, usa Sandstone, caso contrário, se for baixo, usa Sand
                // O limiar 0.5f dá uma distribuição de 50/50
                return (noise > 0.5f) ? Block.BlockType.SANDSTONE : Block.BlockType.SAND;
            case BiomeType.ICE:
                // Mesma lógica para o bioma de gelo, mas com um limiar diferente para criar uma distribuição diferente entre Ice e Snowy Dirt
                return (noise > 0.6f) ? Block.BlockType.ICE : Block.BlockType.SNOWY_DIRT;
            case BiomeType.TEMPERATE:
            default:
                return Block.BlockType.GRASS;
        }
    } 

    // Ao contrário da versão anterior deste método, que atribuía um bloco de subsolo fixo para cada bioma, esta nova versão leva em consideração o bloco de superfície
    // da coluna para determinar o bloco de subsolo. Cria um versão mais "realista"
    Block.BlockType GetSubsurfaceBlock(BiomeType biome, Block.BlockType surfaceBlock)
    {
        switch (biome)
        {
            case BiomeType.DESERT:
                // Se a superfície for Sandstone, mantem Sandstone no subsolo para dar profundidade
                if (surfaceBlock == Block.BlockType.SANDSTONE)
                    return Block.BlockType.SANDSTONE;
                else
                    return Block.BlockType.SAND; // Para superfície Sand
            case BiomeType.ICE:
                // Se a superfície for Ice, use Snowy dirt no subsolo
                if (surfaceBlock == Block.BlockType.ICE)
                    return Block.BlockType.SNOWY_DIRT;
                else
                    return Block.BlockType.DIRT; // Se for snowy dirt usa dirt em baixo
            case BiomeType.TEMPERATE:
            default:
                return Block.BlockType.DIRT; // Sempre Dirt para bioma temperado
        }
    }

    void InitializeChunk()
    {
        // x e z representam a posição horizontal do bloco dentro do chunk e y representa a altura do bloco dentro do chunk.
        chunkData = new Block[chunkSize, chunkHeight, chunkSize];
        int[,] surfaceHeights = new int[chunkSize, chunkSize]; // Guarda a altura da superficie de cada coluna x,z

        for (int x = 0; x < chunkSize; x++)
        {
            for (int z = 0; z < chunkSize; z++)
            {
                // Coordenadas globais
                float globalX = worldOffset.x * chunkSize + x;
                float globalZ = worldOffset.y * chunkSize + z;

                // Determinação do bioma para esta coluna, baseado nas coordenadas globais do bloco de superfície
                BiomeType biome = GetBiome(globalX, globalZ);

                // Obter o bloco de superfície uma vez por coluna
                Block.BlockType columnSurfaceBlock = GetSurfaceBlock(biome, globalX, globalZ);

                // Cálculo da superfície do terreno usando múltiplas camadas de ruído para criar variações e detalhes
                float continentalness = NoiseUtils.FBm(globalX, globalZ, 2, 0.005f); // escala pequena - zoom in variação lenta
                float baseHeight = NoiseUtils.FBm(globalX, globalZ, 4, 0.02f);       // forma do terreno
                float detail = NoiseUtils.FBm(globalX, globalZ, 6, 0.1f);            // detalhe fino

                float shapedBase = Mathf.Pow(baseHeight, exponent);

                float finalNoise = continentalness * shapedBase; //um continente fica mais alto e outro mais baixo

                //Se for 0 fica no seaLevel se for 1 fica no maxHeight.
                // Como se soma o setail, ele vai aparecer tanto nas planicies como nas montanhas
                float finalHeightFloat = Mathf.Lerp(seaLevel, maxHeight, finalNoise) + (detail * detailAmplitude);

                int h = Mathf.RoundToInt(finalHeightFloat); //a height tem q ser inteiro
                h = Mathf.Clamp(h, 1, chunkHeight - 1); //garante que a altura está dentro dos limites

                // Cálculo da pedra subterrânea
                // Soma offset de 10000f não copiar o noise da superficie (vai buscar ruido de uma zona diferente)
                float stoneNoise = NoiseUtils.FBm(globalX + 10000f, globalZ + 10000f, octaves, scale);
                float finalStoneHeight = Mathf.Lerp(minStoneHeight, maxStoneHeight, stoneNoise);
                int sh = Mathf.RoundToInt(finalStoneHeight);

                // Garante que a pedra nunca fura a superfície (3 blocos de margem)
                sh = Mathf.Min(sh, h - 3); // Se for maior que h -3 ,mete a h-3. Senão mantém o valor. Podia ser um clamp mas o min só pede o limite max

                surfaceHeights[x, z] = h;

                for (int y = 0; y < chunkHeight; y++)
                {
                    Block.BlockType blockType = Block.BlockType.AIR;

                    if (y > h)
                        blockType = Block.BlockType.AIR; // Céu
                    else if (y == h)
                        blockType = columnSurfaceBlock;
                    else if (y <= sh)
                    {
                        // Distribuição de minérios baseada na profundidade, quanto mais profundo, mais valioso o minério, e com uma chance aleatória para criar variações
                        float chance = Random.value; // Gera um número de 0.0 a 1.0 

                        // DIAMANTE: Apenas nos 20% mais profundos da pedra nesta coluna 0.05% de chance
                        if (y <= sh * 0.2f && chance < 0.005f)
                            blockType = Block.BlockType.DIAMOND;

                        // OURO: Na metade inferior (50%) da pedra ~1.5% de chance
                        else if (y <= sh * 0.5f && chance < 0.015f)
                            blockType = Block.BlockType.GOLD;

                        // FERRO: Nos 80% mais profundos da pedra ~3.5% de chance
                        else if (y <= sh * 0.8f && chance < 0.035f)
                            blockType = Block.BlockType.IRON;

                        // CARVÃO: Em qualquer zona de pedra ~6% de chance
                        else if (chance < 0.060f)
                            blockType = Block.BlockType.COAL;

                        // PEDRA: Se não calhou na lotaria de nenhum minério (94% das vezes)
                        else
                            blockType = Block.BlockType.SMOOTHSTONE;
                    }
                    else
                        blockType = GetSubsurfaceBlock(biome, columnSurfaceBlock);

                    // Escavação das grutas
                    // "blockType != Block.BlockType.AIR" é o equivalente a verificar se é "solid"
                    // condição "y <= h - caveMargin" evita que escave até á superficie
                    if (hasPerlin3DCaves)
                    {
                        if (blockType != Block.BlockType.AIR && y > 1 && y <= h - caveMargin)
                        {
                            // O +10000f é para que não fique correlacionado com o perlin noise q se usa para o terreno
                            // Basicamente estamos a ver grutas que estão a 10000 unidades de distancia no mapa de ruido
                            float cx = (worldOffset.x * chunkSize + x + 10000f) * caveScale; //ao multiplicar o cavescale está a dizer á função o tamanho dos passos
                            float cy = (y + 10000f) * caveScale; 
                            float cz = (worldOffset.y * chunkSize + z + 10000f) * caveScale; 
                            float caveNoise = NoiseUtils.Perlin3D(cx, cy, cz);

                            if (caveNoise > caveThreshold)
                            { blockType = Block.BlockType.AIR; }
                        }
                    }

                    chunkData[x, y, z] = new Block(blockType, new Vector3(x, y, z));
                }
            }
        }

        if (hasPerlinWormCaves)
        {
            // Cavar perlin worm
            // Escolhe um ponto aleatório dentro do mundo para este chunk
            Vector3 wormStart = new Vector3(
                (worldOffset.x * chunkSize) + Random.Range(0, chunkSize),
                Random.Range(10, chunkHeight - 10), // Começa no meio do chunk (evita o limite inferior e superior)
                (worldOffset.y * chunkSize) + Random.Range(0, chunkSize)//o y é horzintal no plano, aqui é o z
            );
            
            CaveGenerator.CarveWorm(chunkData, chunkSize, chunkHeight, worldOffset, wormStart, steps, radius, stepSize, directionScale);
        }
            
        // Segunda passagem para "pintar" o interior das grutas
        for (int x = 0; x < chunkSize; x++)
        {
            for (int z = 0; z < chunkSize; z++)
            {
                // Recuperar a altura máxima do terreno para esta coluna
                int h = surfaceHeights[x, z];

                //ERRO de OPTIMIZAÇÂO - n valia a pena ter percurrido chunkHeight, devia se ter percurrido y < h
                for (int y = 0; y < chunkHeight; y++)
                {
                    Block currentBlock = chunkData[x, y, z];

                    // Se o bloco é sólido e está abaixo da altura da superfície (ou seja, dentro do terreno)
                    if (currentBlock.isSolid && y < h)
                    {
                        // Se tem ar encostado, significa que é a parede de uma gruta
                        //Não se trocou pelo Air Neighbor para as paredes dos chunks continuarem a mostrar os minerios e n ser tudo pindado com stone
                        if (HasLocalAirNeighbor(x, y, z))
                        {
                            currentBlock.blockType = Block.BlockType.STONE;
                        }
                    }
                }
            }
        }
        VegetationGenerator.GenerateVegetation(this, surfaceHeights);

        // Aplica quaisquer blocos pendentes que os vizinhos tenham deixado
        worldManager.ApplyPendingBlocks(this);
    }

    public void DrawChunk()
    {
        //Está a pesquizar no dicionario do world manager, por isso o Vector2Int consegue apontar para o vizinho mesmo com 1 unidade
        //Pesquisa por indices dos chunks
        neighborLeft = worldManager.GetChunk(worldOffset + Vector2Int.left);
        neighborRight = worldManager.GetChunk(worldOffset + Vector2Int.right);
        neighborBack = worldManager.GetChunk(worldOffset + Vector2Int.down);
        neighborFront = worldManager.GetChunk(worldOffset + Vector2Int.up);

        // Criar listas partilhadas (vertices, triangles, uvs)
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        List<Vector2> uvs = new List<Vector2>();

        // Para cada bloco: adicionar TODAS as 6 faces
        for (int x = 0; x < chunkSize; x++)
        {
            for (int y = 0; y < chunkHeight; y++)
            {
                for (int z = 0; z < chunkSize; z++)
                {
                    Block block = chunkData[x, y, z];

                    if (!block.isSolid) continue;

                    if (block.isSolid)
                    {
                        if (IsNeighbourTransparent(x, y, z + 1)) //verifica se o bloco vizinho é ar
                            block.AddFaceToMeshData(Block.CubeFace.Front, vertices, triangles, uvs);//se for ar desenha
                        if (IsNeighbourTransparent(x, y, z - 1))
                            block.AddFaceToMeshData(Block.CubeFace.Back, vertices, triangles, uvs);
                        if (IsNeighbourTransparent(x, y + 1, z))
                            block.AddFaceToMeshData(Block.CubeFace.Top, vertices, triangles, uvs);
                        if (IsNeighbourTransparent(x, y - 1, z))
                            block.AddFaceToMeshData(Block.CubeFace.Bottom, vertices, triangles, uvs);
                        if (IsNeighbourTransparent(x - 1, y, z))
                            block.AddFaceToMeshData(Block.CubeFace.Left, vertices, triangles, uvs);
                        if (IsNeighbourTransparent(x + 1, y, z))
                            block.AddFaceToMeshData(Block.CubeFace.Right, vertices, triangles, uvs);
                    }
                }
            }
        }

        // Criar Mesh e atribuir vértices, triângulos e UVs das listas
        Mesh mesh = new Mesh();
        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.uv = uvs.ToArray();

        // Calcular normais e bounds para a iluminação e renderização correta do mesh
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        
        // Atribuir ao MeshFilter e MeshRenderer
        GetComponent<MeshFilter>().mesh = mesh; //contentor geométrico
        GetComponent<MeshRenderer>().material = chunkMaterial; //pintor

        // Adicionar Collider para que o player possa colidir com o terreno
        MeshCollider collider = GetComponent<MeshCollider>(); //colisor
        if (collider == null)
        {   
            //recicla o collider se já existir
            //impede que quando se destrua blocos adicione um collider novo sendo q o chunk é redesenhado
            collider = gameObject.AddComponent<MeshCollider>();
        }   
        collider.sharedMesh = mesh; //a forma do collider é igual à mesh do chunk
    }

    //Tem a capacidade de receber indicies de coordenadas fora dos limites
    bool HasSolidNeighbour(int x, int y, int z)
    {
        // y fora dos limites -> sem chunks acima / abaixo -> retornar false
        if (y < 0 || y >= chunkHeight)
            return false;

        Vector2Int neighbourOffset = worldOffset; // Começa com a coordenada do chunk atual
        int localx = x; // Coordenada local do bloco dentro do chunk
        int localz = z;

        //PRimeiro altera as coordenadas para locais se o estevir fora do chunk atual com o offset correto
        // x < 0 -> vizinho em worldOffset + Vector2Int.left, coordenada local x = chunkSize - 1
        if (x < 0)
        {
            neighbourOffset += Vector2Int.left; // Desloca a coordenada do chunk para a esquerda (-1, 0)
            localx = chunkSize - 1; // Último bloco do chunk 
        }
        // x >= chunkSize -> vizinho em worldOffset + Vector2Int.right, coordenada local x = 0
        else if (x >= chunkSize)
        {
            neighbourOffset += Vector2Int.right; // (1, 0)
            localx = 0; // Primeiro bloco do chunk 
        }
        // Mesma lógica para z (com up/down)
        if (z < 0)
        {
            neighbourOffset += Vector2Int.down; // (0, -1)
            localz = chunkSize - 1;
        }
        else if (z >= chunkSize)
        {
            neighbourOffset += Vector2Int.up; // (0, 1)
            localz = 0;
        }
        if (neighbourOffset != worldOffset) // Se a coordenada pertencer a um chunk vizinho - Sentra se os offsets tiverem sido alterados
        {
            // Se o vizinho não existir (borda do mundo) ou ainda não tiver dados -> retornar false
            if (worldManager == null) return false; // Não à dados
            Chunk neighbourChunk = worldManager.GetChunk(neighbourOffset);
            if (neighbourChunk == null) return false; // Não existe vizinho

            return neighbourChunk.isSolid(localx, y, localz);
        }

        return chunkData[x, y, z].isSolid;
    }

    //duas funções abaixo aproveitam de o chunk ter referencia aos vizinho a função acima vai sempre ao dicionario
    //as funções abaixo vêm se é transparente a função acima vê se é solido

    // Esta função é usada para verificar se um bloco vizinho é transparente, o que é necessário para decidir se uma face do bloco atual deve ser desenhada ou não.
    // Ela leva em consideração os limites do chunk e acede aos chunks vizinhos quando necessário.
    bool IsNeighbourTransparent(int x, int y, int z)
    {
        if (y < 0 || y >= chunkHeight) return true; //limites superiores e inferiores são sempre ar

        if (x < 0) return CheckNeighborCache(neighborLeft, chunkSize - 1, y, z);
        if (x >= chunkSize) return CheckNeighborCache(neighborRight, 0, y, z);
        if (z < 0) return CheckNeighborCache(neighborBack, x, y, chunkSize - 1);
        if (z >= chunkSize) return CheckNeighborCache(neighborFront, x, y, 0);

        // Devolve a transparência do bloco no chunk atual
        return chunkData[x, y, z].IsTransparent();
    }

    // Função auxiliar para aceder à memória dos vizinhos
    bool CheckNeighborCache(Chunk neighbor, int nx, int ny, int nz)
    {
        if (neighbor == null || neighbor.chunkData == null) return true;
        return neighbor.chunkData[nx, ny, nz].IsTransparent();
    }

    // Função auxiliar que devolve se um determinado bloco é solido ou não
    public bool isSolid(int x, int y, int z)
    {
        return chunkData[x, y, z].isSolid;
    }

    // Função auxiliar para ver se um bloco tem ar vizinho
    bool HasLocalAirNeighbor(int x, int y, int z)
    {
        // Verifica as 6 direções. Se não sair dos limites do array e não for sólido, é ar
        if (x > 0 && !chunkData[x - 1, y, z].isSolid) return true; // Esquerda
        if (x < chunkSize - 1 && !chunkData[x + 1, y, z].isSolid) return true; // Direita
        if (y > 0 && !chunkData[x, y - 1, z].isSolid) return true; // Baixo
        if (y < chunkHeight - 1 && !chunkData[x, y + 1, z].isSolid) return true; // Cima
        if (z > 0 && !chunkData[x, y, z - 1].isSolid) return true; // Trás
        if (z < chunkSize - 1 && !chunkData[x, y, z + 1].isSolid) return true; // Frente

        return false;
    }

    // Esta função pode ser substituida no HasLocalAirNeighbor, ela resolve o problema de os limites das bordas dos chunks não serem considerados
    // Continuámos a usar o HasLocalAirNeighbor só para conseguir visualizar a camada de pedra e a camada de Terra
    bool HasAirNeighbor(int x, int y, int z)
    {
        // Se o vizinho NÃO for sólido, é porque é AR!
        //HasSolidNeighbour considera os chunks vizinhos
        if (!HasSolidNeighbour(x - 1, y, z)) return true; // Esquerda
        if (!HasSolidNeighbour(x + 1, y, z)) return true; // Direita
        if (!HasSolidNeighbour(x, y - 1, z)) return true; // Baixo
        if (!HasSolidNeighbour(x, y + 1, z)) return true; // Cima
        if (!HasSolidNeighbour(x, y, z - 1)) return true; // Trás
        if (!HasSolidNeighbour(x, y, z + 1)) return true; // Frente

        return false;
    }

    // Permite ao WorldManager ler e escrever no array de forma segura
    public Block.BlockType GetBlockType(int x, int y, int z)
    {
        return chunkData[x, y, z].blockType;
    }

    public void SetBlock(int x, int y, int z, Block.BlockType type)
    {
        chunkData[x, y, z] = new Block(type, new Vector3(x, y, z));
    }
}
