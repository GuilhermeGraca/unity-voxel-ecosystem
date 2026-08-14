using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

/// <summary>
/// Gestor principal do mundo (World Manager). Coordena a criação
/// e destruição de blocos inter-chunks
/// </summary>
public class PRJ_WorldManager : MonoBehaviour
{
    [Header("Referências")]
    public Transform player; // Referência ao transform do jogador para calcular a posição e determinar quais chunks devem estar ativos
    public GameObject chunkPrefab; // Prefab que contém o componente PRJ_Chunk
    public Material chunkMaterial; // Material unificado (Atlas de Texturas) aplicado à malha de todos os chunks

    /*
    Ao estavem associados ao mundo permite q o agente possa andar livremente para outros chunk e 
    no caso do chunk de nascimento desaparecer o animal n desaparece
    Tambem ajuda a apenas spawnar o agente quando o chunk já está desenhado e não no momento que é instanciado
    */
    [Header("Agent Settings")]
    [Range(0, 100)] public int agentSpawnChance = 20;
    public GameObject[] temperateAgents; // Prefabs de agentes (animais) exclusivos para o bioma temperado
    public GameObject[] desertAgents; // Prefabs de agentes (animais) exclusivos para o bioma do deserto
    public GameObject[] iceAgents; // Prefabs de agentes (animais) exclusivos para o bioma de gelo

    [Header("Geração do Mundo")]
    public int renderDistance = 4; // Raio de chunks em redor do jogador que devem ser mantidos ativos
    public int chunkSize = 16; // Dimensão horizontal (X e Z) de cada chunk em número de blocos
    public int gridSize = 5; // Tamanho do mapa inicial inicializado no Start, no nosso caso, 5x5 = 25 chunks

    [Header("Otimização com Coroutines")]
    public int chunksPerFrame = 1; // Quantidade máxima de chunks processados (gerados ou desenhados) por frame para evitar quebras de FPS

    // Dicionário de tracking: associa uma coordenada 2D (X, Z) ao GameObject do chunk ativo no mundo
    private Dictionary<Vector2Int, GameObject> activeChunks = new();

    // Guarda a última posição de chunk conhecida do jogador para detetar transições de movimento
    private Vector2Int lastPlayerChunk = new Vector2Int(int.MinValue, int.MinValue);

    // Referência à Coroutine ativa de construção de chunks para que possa ser cancelada se o jogador se mover rápido
    private Coroutine buildRoutine;

    // Se uma estrutura for gerada nas bordas de um chunk
    // e o vizinho ainda não existir, o bloco é guardado aqui
    // Estrutura: Coordenada do PRJ_Chunk -> (Posição Global do Bloco -> Tipo de Bloco)
    private Dictionary<Vector2Int, Dictionary<Vector3Int, PRJ_Block.BlockType>> pendingBlocks = new();

    void Start()
    {
        // Instancia todos os chunks do grid inicial e preenche as suas matrizes tridimensionais (chunkData)
        for (int cx = 0; cx < gridSize; cx++)
            for (int cz = 0; cz < gridSize; cz++)
            {
                SpawnChunk(new Vector2Int(cx, cz)); // O Inicialize do SpawnChunk já não chama o Draw, pois precisa que os vizinhos já tenham dados populados
            }

        // Agora que todos os chunks iniciais existem em memória, cada um pode verificar as faces dos vizinhos
        // com segurança para fazer o Face Culling (ocultar faces internas tapadas por outros chunks)
        for (int cx = 0; cx < gridSize; cx++)
            for (int cz = 0; cz < gridSize; cz++)
            {
                PRJ_Chunk c = GetChunk(new Vector2Int(cx, cz));
                c.DrawChunk();
            }
    }

    void Update()
    {
        Vector2Int current = GetPlayerChunk();

        // Itera por todos os chunks ativos para verificar se estão elegíveis para receber agentes
        foreach (GameObject go in activeChunks.Values)
        {
            PRJ_Chunk c = go.GetComponent<PRJ_Chunk>();

            // Se um chunk é válido, ainda não tentou spawnar agentes e já tem a sua malha renderizada, então pode tentar spawnar um agente
            if (c != null && !c.hasAttemptedSpawn && c.GetComponent<MeshFilter>().sharedMesh != null)
            {
                //Distancia em nr de chunks entre o chunk q se está a ver e o jogador
                //c.worldOffset é a coordenada 2d do chunk
                int dx = Mathf.Abs(c.worldOffset.x - current.x);
                int dz = Mathf.Abs(c.worldOffset.y - current.y);

                // Apenas spawna se o chunk estiver dentro do raio de visão do jogador
                if (dx < renderDistance && dz < renderDistance)
                {
                    //quando se volta a um chunk q foi removido - como ele é mesmo destruido esta var volta para o valor default = false
                    c.hasAttemptedSpawn = true; // Garante que a tentativa só ocorre uma vez por chunk
                    SpawnAgentInChunk(c);
                }
            }
        }

        // Deteta se o jogador mudou de chunk desde o último frame
        if (current != lastPlayerChunk)
        {
            lastPlayerChunk = current;

            // Se o jogador mudou de zona, a coroutine antiga de carregamento fica obsoleta e é interrompida
            if (buildRoutine != null)
                StopCoroutine(buildRoutine);

            // Remover chunks fora do range (isto continua síncrono)
            RemoveDistantChunks(GetNeededChunks(current)); // Recebe os chunks necessário e remove os que não são necessários

            // Inicia o processo faseado e assíncrono de carregar e desenhar os novos chunks sem travar o jogo
            buildRoutine = StartCoroutine(BuildChunks(GetNeededChunks(current)));
        }
    }

    /// <summary>
    /// Calcula uma lista de coordenadas de chunks (X, Z) que devem estar ativos
    /// </summary>
    HashSet<Vector2Int> GetNeededChunks(Vector2Int center)
    {
        HashSet<Vector2Int> needed = new HashSet<Vector2Int>();
        for (int dx = -renderDistance; dx <= renderDistance; dx++) // -renderDistance a renderDistance, (0,0) é o centro onde está o player
        {
            for (int dz = -renderDistance; dz <= renderDistance; dz++)
            {
                // Soma as coordenadas do player com o deslocamento dx e dz para obter as coordenadas do chunk necessário
                Vector2Int chunkCoord = new Vector2Int(center.x + dx, center.y + dz);
                needed.Add(chunkCoord);
            }
        }
        return needed;
    }

    /// <summary>
    /// Identifica e destrói os chunks que já não são necessários
    /// </summary>
    void RemoveDistantChunks(HashSet<Vector2Int> needed)
    {
        // O importante aqui é não modificar o Dictionary enquanto se itera. Recolher as chaves a remover numa lista separada
        List<Vector2Int> toRemove = new List<Vector2Int>(); // Lista para guardar as coordenadas dos chunks que precisam ser removidos

        // Itera sobre as keys do dicionário de chunks ativos
        foreach (Vector2Int coord in activeChunks.Keys)
        {
            if (!needed.Contains(coord)) // Se as coordenadas do chunk que está no mundo não estão no conjunto de chunks needed
            {
                toRemove.Add(coord); // Adiciona as coordenadas do chunk à lista de chunks a remover
            }
        }

        // Itera sobre as coordenadas dos chunks a remover
        foreach (Vector2Int coord in toRemove)
        {
            // activeChunks[coord] é um gameObject
            Destroy(activeChunks[coord]); // Destrói o GameObject do chunk, remove-o do mundo
            activeChunks.Remove(coord); // Remove as coordenadas do chunk do dicionário de chunks ativos, deixa se ser "ativo"
        }
    }

    /// <summary>
    /// Instancia e renderiza novos chunks de forma faseada
    /// </summary>
    IEnumerator BuildChunks(HashSet<Vector2Int> needed)
    {
        List<Vector2Int> justSpawned = new List<Vector2Int>(); // Lista para guardar chunks spawnados que precisam ser desenhados

        // Tem que ser feito em duas fases, para garantir que os vizinhos existem quando se chama o DrawChunk
        int count = 0;

        // Instancia os dados dos chunks em falta
        foreach (var coord in needed)
        {
            if (!activeChunks.ContainsKey(coord))
            {
                SpawnChunk(coord);

                justSpawned.Add(coord); // Guarda a coordenada para depois ser desenhada na segunda fase

                count++;
                // Se atingir o limite estipulado por frame, cede o controlo à Unity e continua no frame seguinte
                if (count % chunksPerFrame == 0)
                    yield return null;
            }
            else
            {
                // O chunk já existe no dicionário, porém convém fazer um check para garantir que a coroutine anterior não foi cancelada antes de ele desenhar a Mesh
                PRJ_Chunk c = GetChunk(coord);
                if (c != null && c.GetComponent<MeshFilter>().sharedMesh == null)
                {
                    justSpawned.Add(coord); // Adiciona para desenhar caso tenha ficado preso
                }
            }
        }

        // A renderização da malha é executada após garantir a existência de vizinhos
        foreach (var coord in justSpawned)
        {
            PRJ_Chunk c = GetChunk(coord);

            // Previne erros caso o chunk tenha sido destruído entretanto
            if (c != null && c.GetComponent<MeshFilter>().sharedMesh == null)
            {
                c.DrawChunk();
                count++; // Apenas desenha alguns chunk por frame para não lagar
                if (count % chunksPerFrame == 0)
                    yield return null; // Pausa até ao próximo frame
            }
        }
    }

    /// <summary>
    /// Spawna um agente na superfície do chunk com base no bioma
    /// </summary>
    void SpawnAgentInChunk(PRJ_Chunk chunk)
    {
        if (Random.Range(0, 100) > agentSpawnChance) return;

        // Margem de segurança de 2 blocos das bordas para evitar que o agente nasça preso em costuras de chunks
        int localX = Random.Range(2, PRJ_Chunk.chunkSize - 2);
        int localZ = Random.Range(2, PRJ_Chunk.chunkSize - 2);

        // Começa no topo e desce até encontrar um bloco sólido
        int spawnY = chunk.chunkHeight - 1;
        while(spawnY > 0 && chunk.GetBlockType(localX, spawnY, localZ) == PRJ_Block.BlockType.AIR) {
            spawnY--;
        }
        
        if(spawnY <= 0) return; // Coluna vazia ou inválida

        spawnY += 2; // Nasce ligeiramente acima do solo para evitar clipping/enterrar as pernas

        // Traduz as coordenadas locais do chunk para coordenadas espaciais absolutas do Unity (World Position)
        Vector3 spawnPos = new Vector3(chunk.worldOffset.x * PRJ_Chunk.chunkSize + localX, spawnY, chunk.worldOffset.y * PRJ_Chunk.chunkSize + localZ);

        // Consulta o bioma exato do ponto para decidir qual tabela de prefabs usar
        PRJ_Chunk.BiomeType biome = chunk.GetBiome(spawnPos.x, spawnPos.z);
        GameObject[] selectedArray = null;

        switch (biome)
        {
            case PRJ_Chunk.BiomeType.TEMPERATE: selectedArray = temperateAgents; break;
            case PRJ_Chunk.BiomeType.DESERT: selectedArray = desertAgents; break;
            case PRJ_Chunk.BiomeType.ICE: selectedArray = iceAgents; break;
        }

        if (selectedArray == null || selectedArray.Length == 0) return;

        // Escolhe um animal aleatório dentro do bioma selecionado
        GameObject chosenPrefab = selectedArray[Random.Range(0, selectedArray.Length)];
        if (chosenPrefab == null) return;

        // Instancia o agente como filho do World Manager
        //rotação nula
        GameObject newAgent = Instantiate(chosenPrefab, spawnPos, Quaternion.identity, transform);

        // Injeta as referências necessárias no cérebro do agente ML-Agents
        PRJ_AgentWander agentScript = newAgent.GetComponent<PRJ_AgentWander>();
        if (agentScript != null) {
            agentScript.playerTransform = player;
            // Define a distância máxima que o agente pode operar
            // Isto apaga-os antes de eles tocarem na borda do mapa
            agentScript.maxDistance = renderDistance * PRJ_Chunk.chunkSize;
        }
    }

    /// <summary>
    /// Instancia o Prefab do chunk no mundo e inicializa os seus dados
    /// </summary>
    void SpawnChunk(Vector2Int coord)
    {
        // Calcular a posição no mundo a partir das coordenadas do chunk (coord) e do tamanho do chunk (chunkSize)
        Vector3 worldPos = new Vector3(coord.x * chunkSize, 0, coord.y * chunkSize);

        // Instanciação do prefab
        // Posiciona no mundo na posição worldPos, sem rotação
        GameObject goChunk = Instantiate(chunkPrefab, worldPos, Quaternion.identity); 
        PRJ_Chunk chunkComponent = goChunk.GetComponent<PRJ_Chunk>();
        chunkComponent.Initialize(coord, chunkMaterial, this); // Inicializa o chunk, passa as coordenadas do chunk, o material do chunk e referencia a si próprio (PRJ_WorldManager) para que qualquer chunk tenha acesso aos vizinhos

        activeChunks.Add(coord, goChunk); // Adiciona o chunk ao dicionário de chunks ativos, usa as coordenadas do chunk como chave do dict
    }

    /// <summary>
    /// Converte a posição do jogador para a coordenada do Chunk atual
    /// </summary>
    Vector2Int GetPlayerChunk()
    {
        Vector3 pos = player.position;
        return new Vector2Int(
        Mathf.FloorToInt(pos.x / chunkSize),
        Mathf.FloorToInt(pos.z / chunkSize));
    }

    /// <summary>
    /// Retorna a referência de um PRJ_Chunk através da sua coordenada
    /// </summary>
    public PRJ_Chunk GetChunk(Vector2Int coord)
    {
        if (activeChunks.TryGetValue(coord, out GameObject go))
            return go.GetComponent<PRJ_Chunk>();
        return null;
    }

    /// <summary>
    /// Permite colocar blocos usando coordenadas globais
    /// Útil para estruturas que passam os limites do chunk
    /// </summary>
    public void SetBlockGlobal(Vector3Int globalPos, PRJ_Block.BlockType type)
    {
        // Descobre a coordenada do chunk proprietário deste bloco global
        int chunkX = Mathf.FloorToInt((float)globalPos.x / chunkSize);
        int chunkZ = Mathf.FloorToInt((float)globalPos.z / chunkSize);
        Vector2Int chunkCoord = new Vector2Int(chunkX, chunkZ);

        PRJ_Chunk targetChunk = GetChunk(chunkCoord);

        // Se o chunk já existir no mundo (ex: estamos a voltar para trás), tentamos colocar logo
        if (targetChunk != null && targetChunk.chunkData != null)
        {
            // Traduz a coordenada global de volta para o referencial local (0 a 15) do chunk alvo
            int localX = globalPos.x - (chunkX * chunkSize);
            int localZ = globalPos.z - (chunkZ * chunkSize);
            int localY = globalPos.y;

            // Coloca apenas se estiver dentro da altura e for ar
            if (localY >= 0 && localY < targetChunk.chunkHeight)
            {
                // Substitui apenas se o espaço de destino for vácuo (evita sobreposição destrutiva de estruturas)
                if (targetChunk.GetBlockType(localX, localY, localZ) == PRJ_Block.BlockType.AIR)
                {
                    targetChunk.SetBlock(localX, localY, localZ, type);
                    targetChunk.isDirty = true; // Força o chunk (marcando-o como "sujo") a redesenhar a sua malha no seu próximo Update()
                }
            }
        }
        else
        {
            // Se o chunk vizinho ainda não existe, guarda na lista de pendentes
            if (!pendingBlocks.ContainsKey(chunkCoord))
            {
                pendingBlocks[chunkCoord] = new Dictionary<Vector3Int, PRJ_Block.BlockType>();
            }
            pendingBlocks[chunkCoord][globalPos] = type;
        }
    }

    /// <summary>
    /// Aplica blocos que foram gerados pelos vizinhos
    /// mas que pertencem a este chunk
    /// </summary>
    public void ApplyPendingBlocks(PRJ_Chunk chunk)
    {
        // Verifica se existem blocos pendentes para este chunk recém-criado
        if (pendingBlocks.TryGetValue(chunk.worldOffset, out var blocksToApply))
        {
            // Itera sobre todos os blocos pendentes e aplica-os ao chunk recém-criado
            foreach (var kvp in blocksToApply)
            {
                // Cada entrada do dicionário contém a posição global do bloco e o tipo de bloco a ser colocado
                Vector3Int globalPos = kvp.Key;
                PRJ_Block.BlockType type = kvp.Value;

                int localX = globalPos.x - (chunk.worldOffset.x * chunkSize);
                int localZ = globalPos.z - (chunk.worldOffset.y * chunkSize);
                int localY = globalPos.y;

                if (localY >= 0 && localY < chunk.chunkHeight)
                {
                    // Se o espaço estiver livre, coloca o bloco pendente
                    if (chunk.GetBlockType(localX, localY, localZ) == PRJ_Block.BlockType.AIR)
                    {
                        chunk.SetBlock(localX, localY, localZ, type);
                    }
                }
            }
            // Liberta a memória RAM removendo o registo, já que os dados foram consolidados no array tridimensional do chunk
            pendingBlocks.Remove(chunk.worldOffset);
        }
    }
}
