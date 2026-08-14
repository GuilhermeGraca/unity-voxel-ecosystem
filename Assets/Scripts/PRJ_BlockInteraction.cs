using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Gere as interações do utilizador com os blocos
/// Permite quebrar, colocar e copiar blocos
/// </summary>
public class PRJ_BlockInteraction : MonoBehaviour
{
    public PRJ_WorldManager worldManager;
    public float maxDistance = 6f; // Distância máxima em metros que o raio do jogador alcança para interagir
    public PRJ_Block.BlockType placeType = PRJ_Block.BlockType.DIRT; // O tipo de bloco que será instanciado na ação de colocação

    [Header("UI Hotbar")]
    public UnityEngine.UI.Image hotbarImage;
    [Tooltip("As imagens da barra (têm de estar pela mesma ordem da palette em baixo!)")]
    public Sprite[] hotbarSprites;

    // Inventário/Palete de seleção circular rápida de blocos (Scroll do rato)
    PRJ_Block.BlockType[] palette = {
        PRJ_Block.BlockType.DIRT,
        PRJ_Block.BlockType.STONE,
        PRJ_Block.BlockType.GRASS,
        PRJ_Block.BlockType.OAK_WOOD,
        PRJ_Block.BlockType.OAK_LEAVES,
        PRJ_Block.BlockType.SAND,
        PRJ_Block.BlockType.SANDSTONE,
        PRJ_Block.BlockType.CACTUS,
        PRJ_Block.BlockType.ICE,
        PRJ_Block.BlockType.SNOWY_DIRT,
        PRJ_Block.BlockType.SMOOTHSTONE,
        PRJ_Block.BlockType.DARK_OAK_WOOD,
        PRJ_Block.BlockType.DARK_OAK_LEAVES,
        PRJ_Block.BlockType.BIRCH_WOOD,
        PRJ_Block.BlockType.BIRCH_LEAVES,
        PRJ_Block.BlockType.OAK_PLANCKS,
        PRJ_Block.BlockType.DARK_OAK_PLANCKS,
        PRJ_Block.BlockType.BIRCH_PLANCKS,
        PRJ_Block.BlockType.STONE_BRICKS,
        PRJ_Block.BlockType.MOSSY_STONE_BRICKS,
        PRJ_Block.BlockType.PUMPKIN,
        PRJ_Block.BlockType.BOOKSHELF,
        PRJ_Block.BlockType.DIAMOND_BLOCK,
    };
    int currentIndex = 0;

    void Update()
    {
        // Polling do Novo Input System para capturar a rotação da roda do rato (Scroll)
        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;

            // Incrementa ou decrementa o índice de forma circular protegendo os limites do array
            if (scroll > 0) currentIndex = (currentIndex + 1) % palette.Length;
            if (scroll < 0) currentIndex = (currentIndex - 1 + palette.Length) % palette.Length;

            placeType = palette[currentIndex];
        }

        // Atualização da imagem da hotbar no Canvas com base no índice selecionado
        if (hotbarImage != null && hotbarSprites != null && hotbarSprites.Length > 0)
        {
            // Garante que o índice não excede o número de sprites que foi inserido
            if (currentIndex < hotbarSprites.Length)
            {
                hotbarImage.sprite = hotbarSprites[currentIndex];
            }
        }

        // O first person Controller do starter assets usa o novo input system do unity, não se pode usar getmousebuttonDown(0)
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            BreakBlock(); // Botão Esquerdo: Destruir
        }

        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
        {
            PlaceBlock(); // Botão Direito: Colocar
        }

        if (Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame)
        {
            PickBlock(); // Clique do Meio: Copiar Bloco
        }
    }

    /// <summary>
    /// Função que copia o tipo de bloco apontado pelo jogador e atualiza o slot ativo na hotbar automaticamente.
    /// </summary>
    void PickBlock()
    {
        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance))
        {
            // Subtrai metade do vetor normal da face atingida para penetrar no centro geométrico do bloco real
            Vector3 center = hit.point - hit.normal * 0.5f;
            PRJ_Block.BlockType pickedBlock = GetBlockTypeAt(center);
            
            if (pickedBlock != PRJ_Block.BlockType.AIR)
            {
                placeType = pickedBlock;

                // Procura o bloco na palete para sincronizar a UI e o scroll
                for (int i = 0; i < palette.Length; i++)
                {
                    if (palette[i] == pickedBlock)
                    {
                        currentIndex = i;
                        break;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Função que retorna de forma segura o tipo de bloco posicionado numa coordenada global qualquer no espaço 3d
    /// </summary>
    PRJ_Block.BlockType GetBlockTypeAt(Vector3 worldPos)
    {
        int bx = Mathf.RoundToInt(worldPos.x);
        int by = Mathf.RoundToInt(worldPos.y);
        int bz = Mathf.RoundToInt(worldPos.z);

        int cs = PRJ_Chunk.chunkSize;
        Vector2Int chunkCoord = new Vector2Int(
            Mathf.FloorToInt((float)bx / cs),
            Mathf.FloorToInt((float)bz / cs));

        // Traduz para coordenadas locais do array tridimensional
        int localX = bx - chunkCoord.x * cs;
        int localY = by;
        int localZ = bz - chunkCoord.y * cs;

        PRJ_Chunk chunk = worldManager.GetChunk(chunkCoord);
        if (chunk == null) return PRJ_Block.BlockType.AIR;

        // Validação de segurança contra estouro de limites do array de dados do chunk
        if (localX < 0 || localX >= cs ||
            localY < 0 || localY >= chunk.chunkHeight ||
            localZ < 0 || localZ >= cs) return PRJ_Block.BlockType.AIR;

        return chunk.chunkData[localX, localY, localZ].blockType;
    }

    void BreakBlock()
    {
        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance))
        {
            // Recua para dentro do cubo atingido e define o tipo para AIR (Ar)
            // hit.point — onde o raio intersectou e hit.normal — perpendicular à face atingida
            ModifyBlock(hit.point - hit.normal * 0.5f, PRJ_Block.BlockType.AIR);
        }
    }

    void PlaceBlock()
    {
        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance))
        {
            // Avança para fora na direção da normal da face atingida para calcular o espaço livre adjacente
            ModifyBlock(hit.point + hit.normal * 0.5f, placeType);
        }
    }

    /// <summary>
    /// Modifica os blocos
    /// Reconstrói colisores e redesenha malhas
    /// </summary>
    void ModifyBlock(Vector3 worldPos, PRJ_Block.BlockType type)
    {
        // Hit ao bloco
        int bx = Mathf.RoundToInt(worldPos.x);
        int by = Mathf.RoundToInt(worldPos.y);
        int bz = Mathf.RoundToInt(worldPos.z);

        // Mundo -> chunk + local
        int cs = PRJ_Chunk.chunkSize;

        Vector2Int chunkCoord = new Vector2Int(
            Mathf.FloorToInt((float)bx / cs),
            Mathf.FloorToInt((float)bz / cs));

        int localX = bx - chunkCoord.x * cs;
        int localY = by;
        int localZ = bz - chunkCoord.y * cs;

        PRJ_Chunk chunk = worldManager.GetChunk(chunkCoord);
        if (chunk == null) return;

        // Proteção de limite inferior: impede jogadores de quebrar ou colocar blocos abaixo de zero
        if (type == PRJ_Block.BlockType.AIR && by < 0) return;

        // ADAPTAÇÃO AO PROJETO: No guião verificava localY < 0 || localY >= cs
        // No entanto, o projeto tem chunkHeight 128 diferente do chunkSize 16, 
        // pelo que se deve usar chunk.chunkHeight.
        if (localX < 0 || localX >= cs ||
            localY < 0 || localY >= chunk.chunkHeight ||
            localZ < 0 || localZ >= cs) return;

        // Modifica os dados no array persistente do chunk
        PRJ_Block block = chunk.chunkData[localX, localY, localZ];
        block.blockType = type;
        
        // ADAPTAÇÃO AO PROJETO: Avaliamos o parâmetro `type` recebido e re-atribuímos a tag isSolid corretamente
        block.isSolid = (type != PRJ_Block.BlockType.AIR);

        // Criar ou destruir um collider invisível com a tag "Wall" para que os agentes RL se consigam desviar
        string wallName = $"PlayerWall_{bx}_{by}_{bz}";
        GameObject existingWall = GameObject.Find(wallName);

        if (type == PRJ_Block.BlockType.CACTUS)
        {
            if (existingWall == null)
            {
                GameObject wall = new GameObject(wallName);
                wall.transform.position = new Vector3(bx, by, bz);
                wall.transform.SetParent(chunk.transform);
                BoxCollider bc = wall.AddComponent<BoxCollider>();
                bc.size = new Vector3(1.1f, 1.1f, 1.1f); // Ligeiramente maior para margem de segurança física evita Z fighting
                wall.tag = "Wall";
            }
        }
        else
        {
            // Se o bloco foi destruído ou substituído, limpa o collider do agente da cena
            if (existingWall != null)
            {
                Destroy(existingWall);
            }
        }
        // Força a regeneração imediata da malha do chunk modificado
        chunk.DrawChunk();

        // Se o bloco editado estiver encostado à borda do seu chunk, força o chunk vizinho
        // Força o chunk vizinho a redesenhar as faces expostas
        if (localX == 0) RedrawNeighbour(chunkCoord + Vector2Int.left);
        if (localX == cs - 1) RedrawNeighbour(chunkCoord + Vector2Int.right);
        if (localZ == 0) RedrawNeighbour(chunkCoord + Vector2Int.down);
        if (localZ == cs - 1) RedrawNeighbour(chunkCoord + Vector2Int.up);
    }

    void RedrawNeighbour(Vector2Int coord)
    {
        PRJ_Chunk c = worldManager.GetChunk(coord);
        if (c != null) c.DrawChunk();
    }
}
