using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WorldManager : MonoBehaviour
{
    [Header("Referencias")]
    public Transform player;
    public GameObject chunkPrefab;
    public Material chunkMaterial;

    [Header("Geracao do Mundo")]
    public int renderDistance = 4;
    public int chunkSize = 16;
    public int gridSize = 5; // 55 = 25 chunks

    [Header("Otimizacao com Coroutines")]
    public int chunksPerFrame = 1;

    private Dictionary<Vector2Int, GameObject> activeChunks = new();//Dicionario com indices dos chunks
    private Vector2Int lastPlayerChunk = new Vector2Int(int.MinValue, int.MinValue);
    private Coroutine buildRoutine;

    // Dicionario do tipo: Coordenada do Chunk -> (Coordenada Global do Bloco -> Tipo de Bloco)
    private Dictionary<Vector2Int, Dictionary<Vector3Int, Block.BlockType>> pendingBlocks = new();

    void Start()
    {
        // Spawnar todos os chunks novos  s InitializeChunk (preencher chunkData)
        for (int cx = 0; cx < gridSize; cx++)
            for (int cz = 0; cz < gridSize; cz++)
            {
                SpawnChunk(new Vector2Int(cx, cz)); // O Inicialize do SpawnChunk já não chama o Draw
            }
        // Chamar DrawChunk() em cada novo chunk (agora os vizinhos já existem)
        for (int cx = 0; cx < gridSize; cx++)
            for (int cz = 0; cz < gridSize; cz++)
            {
                Chunk c = GetChunk(new Vector2Int(cx, cz));
                c.DrawChunk();
            }
    }

    void Update()
    {
        Vector2Int current = GetPlayerChunk();
        if (current != lastPlayerChunk)
        {
            lastPlayerChunk = current;

            // Cancelar a coroutine anterior (se ainda estiver a correr)
            if (buildRoutine != null)
                StopCoroutine(buildRoutine); //impede que continue a desenhar chunks q estão fora do renderDistance

            // Remover chunks fora do range (isto continua sincrono pq é rapido)
            RemoveDistantChunks(GetNeededChunks(current)); // Recebe os chunks necessários e remove os que não são necessários

            // Lançar nova coroutine para gerar os novos
            buildRoutine = StartCoroutine(BuildChunks(GetNeededChunks(current)));
        }
    }

    // Funo para obter os chunks necessrios a partir do centro (coordenadas do chunk onde o player est) e do renderDistance
    HashSet<Vector2Int> GetNeededChunks(Vector2Int center)
    {
        HashSet<Vector2Int> needed = new HashSet<Vector2Int>();
        for (int dx = -renderDistance; dx <= renderDistance; dx++) // -renderDistance a renderDistance, (0,0) � o centro onde est� o player
        {
            for (int dz = -renderDistance; dz <= renderDistance; dz++)
            {
                // Soma as coordenadas do player com o deslocamento dx e dz para obter as coordenadas do chunk necess�rio
                Vector2Int chunkCoord = new Vector2Int(center.x + dx, center.y + dz);
                needed.Add(chunkCoord);
            }
        }
        return needed;
    }

    // Fun��o para remover os chunks que j� n�o s�o necess�rios, recebe o conjunto de chunks necess�rios e compara com os chunks ativos para determinar quais devem ser removidos
    void RemoveDistantChunks(HashSet<Vector2Int> needed)
    {
        // O importante aqui � n�o modificar o Dictionary enquanto se itera. Recolher as chaves a remover numa lista separada

        List<Vector2Int> toRemove = new List<Vector2Int>(); // Lista para guardar as coordenadas dos chunks que precisam ser removidos
        foreach (Vector2Int coord in activeChunks.Keys) // Itera sobre as keys do dicion�rio de chunks ativos
        {
            if (!needed.Contains(coord)) // Se as coordenadas do chunk que est� no mundo n�o est�o no conjunto de chunks needed
            {
                toRemove.Add(coord); // Adiciona as coordenadas do chunk � lista de chunks a remover
            }
        }

        foreach (Vector2Int coord in toRemove) // Itera sobre as coordenadas dos chunks a remover
        {
            // activeChunks[coord] � um gameObject
            Destroy(activeChunks[coord]); // Destr�i o GameObject do chunk, remove-o do mundo
            activeChunks.Remove(coord); // Remove as coordenadas do chunk do dicion�rio de chunks ativos, deixa se ser "ativo"
        }
    }

    // Constr�i os chunk ao longo dos frames com uma corotina
    IEnumerator BuildChunks(HashSet<Vector2Int> needed)
    {
        List<Vector2Int> justSpawned = new List<Vector2Int>(); // Lista para guardar chunks spawnados que precis�o ser desenhados

        // Tem que ser feito em duas fases, para garantir que os vizinhos existem quando se chama o DrawChunk
        int count = 0;
        foreach (var coord in needed)
        {
            if (!activeChunks.ContainsKey(coord))
            {
                SpawnChunk(coord);

                justSpawned.Add(coord); // Guarda a coordenada para dps desenhar

                count++;
                if (count % chunksPerFrame == 0)//sempre q a count for multiplo de chunks per frame pausa
                    yield return null; // Pausa at� ao pr�ximo frame
            }
            else
            {
                // O chunk j� existe no dicion�rio, por�m conv�m fazer um check para garantir que a coroutine anterior foi cancelada antes de ele desenhar a Mesh
                Chunk c = GetChunk(coord);
                if (c != null && c.GetComponent<MeshFilter>().sharedMesh == null)
                {
                    justSpawned.Add(coord); // Adiciona para desenhar caso tenha ficado preso
                }
            }
        }

        foreach (var coord in justSpawned)
        {
            Chunk c = GetChunk(coord);

            // Previne erros caso o chunk tenha sido destru�do entretanto
            if (c != null && c.GetComponent<MeshFilter>().sharedMesh == null)
            {
                c.DrawChunk();
                count++; // Apenas desenha alguns chunk por frame para n�o lagar
                if (count % chunksPerFrame == 0)
                    yield return null; // Pausa at� ao pr�ximo frame
            }
        }
    }

    void SpawnChunk(Vector2Int coord)
    {
        // Calcular a posi��o no mundo a partir das coordenadas do chunk (coord) e do tamanho do chunk (chunkSize)
        Vector3 worldPos = new Vector3(coord.x * chunkSize, 0, coord.y * chunkSize);

        // Instantiate do prefab, obter Chunk, chamar Initialize
        GameObject goChunk = Instantiate(chunkPrefab, worldPos, Quaternion.identity); // Instantiate faz a c�pia do prefab, e posiciona no mundo na posi��o worldPos, com rota��o padr�o (Quaternion.identity - sem rota��o). 
        Chunk chunkComponent = goChunk.GetComponent<Chunk>();
        chunkComponent.Initialize(coord, chunkMaterial, this); // Inicializa o chunk, passa as coordenadas do chunk, o material do chunk e referencia a si pr�prio (WorldManager) para que qualquer chunk tenha acesso aos vizinhos
        //o prefab recebe as suas coordenadas com o seu offset e com baze nisso faz o seu initializa chunk o que o torna diferente dos outros chunks

        activeChunks.Add(coord, goChunk); // Adiciona o chunk ao dicion�rio de chunks ativos, usa as coordenadas do chunk como chave do dict
    }

    Vector2Int GetPlayerChunk()
    {
        Vector3 pos = player.position;
        return new Vector2Int(
        Mathf.FloorToInt(pos.x / chunkSize),
        Mathf.FloorToInt(pos.z / chunkSize));
    }

    public Chunk GetChunk(Vector2Int coord)
    {
        /*
        Tenta procurar a chave coord no dicionário.
         Se a encontrares, despeja o valor dela para dentro da variável go e devolve true.
         Se não, devolve false
        */
        if (activeChunks.TryGetValue(coord, out GameObject go))
            return go.GetComponent<Chunk>();
        return null;
    }

    // Recebe um bloco que saiu fora dos limites de um chunk
    public void SetBlockGlobal(Vector3Int globalPos, Block.BlockType type)
    {
        // Descobrir a qual chunk pertence esta coordenada global - indice
        int chunkX = Mathf.FloorToInt((float)globalPos.x / chunkSize);
        int chunkZ = Mathf.FloorToInt((float)globalPos.z / chunkSize);
        Vector2Int chunkCoord = new Vector2Int(chunkX, chunkZ);

        Chunk targetChunk = GetChunk(chunkCoord);

        // Se o chunk j� existir no mundo (ex: estamos a voltar para tr�s), tentamos colocar logo
        if (targetChunk != null && targetChunk.chunkData != null)
        {
            int localX = globalPos.x - (chunkX * chunkSize);
            int localZ = globalPos.z - (chunkZ * chunkSize);
            int localY = globalPos.y;

            // Coloca apenas se estiver dentro da altura e for ar
            if (localY >= 0 && localY < targetChunk.chunkHeight)
            {
                if (targetChunk.GetBlockType(localX, localY, localZ) == Block.BlockType.AIR)
                {
                    targetChunk.SetBlock(localX, localY, localZ, type);
                    targetChunk.isDirty = true; // Marca o chunk como sujo para que ele saiba que precisa de atualizar a malha
                }
            }
            //targetChunk.DrawChunk(); // For�a o chunk vizinho a atualizar a malha com as folhas da �rvore (Isto laga um bocado o jogo. Arranj�mos como alternativa usar um booleano)
        }
        else
        {
            // Se o chunk vizinho ainda não existe, guarda na lista de pendentes
            if (!pendingBlocks.ContainsKey(chunkCoord))
            {
                pendingBlocks[chunkCoord] = new Dictionary<Vector3Int, Block.BlockType>();
            }
            pendingBlocks[chunkCoord][globalPos] = type;
        }
    }

    // Entrega os blocos pendentes a um chunk recem-criado
    public void ApplyPendingBlocks(Chunk chunk)
    {
        /*
        verifica se o pendingBlocks tem alguma gaveta com a coordenada deste Chunk.
        Se não tiver, não faz mais nada.
        Se tiver, atira a lista de blocos perdidos para a variável blocksToApply
        */
        if (pendingBlocks.TryGetValue(chunk.worldOffset, out var blocksToApply))
        {
            foreach (var kvp in blocksToApply)
            {
                Vector3Int globalPos = kvp.Key;
                Block.BlockType type = kvp.Value;

                int localX = globalPos.x - (chunk.worldOffset.x * chunkSize);
                int localZ = globalPos.z - (chunk.worldOffset.y * chunkSize);
                int localY = globalPos.y;

                if (localY >= 0 && localY < chunk.chunkHeight)
                {
                    // Se o espa�o estiver livre, coloca o bloco pendente
                    if (chunk.GetBlockType(localX, localY, localZ) == Block.BlockType.AIR)
                    {
                        chunk.SetBlock(localX, localY, localZ, type);
                    }
                }
            }
            // Limpa a mem�ria porque os pendingBlocks j� foram entregues
            pendingBlocks.Remove(chunk.worldOffset);
        }
    }
}
