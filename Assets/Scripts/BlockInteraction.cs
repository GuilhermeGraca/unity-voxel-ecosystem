using UnityEngine;
using UnityEngine.InputSystem;

public class BlockInteraction : MonoBehaviour
{
    public WorldManager worldManager;
    public float maxDistance = 6f;
    public Block.BlockType placeType = Block.BlockType.DIRT;

    // Extensão B — Highlight do bloco selecionado
    public Transform highlightCube; // prefab com material semi-transparente

    // Extensão C — Ciclo de tipos de bloco
    Block.BlockType[] palette = {
        Block.BlockType.DIRT,
        Block.BlockType.STONE,
        Block.BlockType.GRASS,
        Block.BlockType.OAK_WOOD,
        Block.BlockType.OAK_LEAVES,
        Block.BlockType.SAND,
        Block.BlockType.CACTUS
    };
    int currentIndex = 0;

    void Update()
    {
        // Extensão C: Escolher o bloco (Scroll) através do Novo Input System
        if (Mouse.current != null)
        {
            float scroll = Mouse.current.scroll.ReadValue().y;
            if (scroll > 0) currentIndex = (currentIndex + 1) % palette.Length;
            if (scroll < 0) currentIndex = (currentIndex - 1 + palette.Length) % palette.Length;

            placeType = palette[currentIndex];
        }

        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);

        // Extensão B: Highlight do bloco selecionado com o Raycast
        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance))
        {
            if (highlightCube != null)
            {
                // Reutiliza a lógica do Exercício 1 para saber sempre QUAL o bloco que vamos destruir se clicarmos ( - hit.normal)
                Vector3 center = hit.point - hit.normal * 0.5f; 
                highlightCube.position = new Vector3(
                    Mathf.RoundToInt(center.x),
                    Mathf.RoundToInt(center.y),
                    Mathf.RoundToInt(center.z));
                highlightCube.gameObject.SetActive(true);
            }
        }
        else
        {
            if (highlightCube != null) highlightCube.gameObject.SetActive(false);
        }

         // O first person Controller do starter assets usa o novo input system do unity, não se pode usar getmousebuttonDown(0)
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            BreakBlock();
        }

        if (Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame)
        {
            PlaceBlock();
        }

        if (Mouse.current != null && Mouse.current.middleButton.wasPressedThisFrame)
        {
            PickBlock();
        }
    }

    void PickBlock()
    {
        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance))
        {
            Vector3 center = hit.point - hit.normal * 0.5f;
            Block.BlockType pickedBlock = GetBlockTypeAt(center);
            
            if (pickedBlock != Block.BlockType.AIR)
            {
                placeType = pickedBlock;
                
                // Sincroniza o índice do scroll para não dessincronizar a paleta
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

    Block.BlockType GetBlockTypeAt(Vector3 worldPos)
    {
        int bx = Mathf.RoundToInt(worldPos.x);
        int by = Mathf.RoundToInt(worldPos.y);
        int bz = Mathf.RoundToInt(worldPos.z);

        int cs = Chunk.chunkSize;
        Vector2Int chunkCoord = new Vector2Int(
            Mathf.FloorToInt((float)bx / cs),
            Mathf.FloorToInt((float)bz / cs));

        int localX = bx - chunkCoord.x * cs;
        int localY = by;
        int localZ = bz - chunkCoord.y * cs;

        Chunk chunk = worldManager.GetChunk(chunkCoord);
        if (chunk == null) return Block.BlockType.AIR;

        if (localX < 0 || localX >= cs ||
            localY < 0 || localY >= chunk.chunkHeight ||
            localZ < 0 || localZ >= cs) return Block.BlockType.AIR;

        return chunk.chunkData[localX, localY, localZ].blockType;
    }

    void BreakBlock()
    {
        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance))
        {
            // hit.point — onde o raio intersectou
            // hit.normal — perpendicular à face atingida
            // TODO: converter para coordenadas de bloco
            ModifyBlock(hit.point - hit.normal * 0.5f, Block.BlockType.AIR);
        }
    }

    void PlaceBlock()
    {
        Ray ray = new Ray(Camera.main.transform.position, Camera.main.transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, maxDistance))
        {
            // O normal invertido. + em vez de -
            ModifyBlock(hit.point + hit.normal * 0.5f, placeType);
        }
    }

    void ModifyBlock(Vector3 worldPos, Block.BlockType type)
    {
        // 1.3 — Do hit ao bloco
        int bx = Mathf.RoundToInt(worldPos.x);
        int by = Mathf.RoundToInt(worldPos.y);
        int bz = Mathf.RoundToInt(worldPos.z);

        // 1.4 — Mundo -> chunk + local
        int cs = Chunk.chunkSize;

        Vector2Int chunkCoord = new Vector2Int(
            Mathf.FloorToInt((float)bx / cs),
            Mathf.FloorToInt((float)bz / cs));

        int localX = bx - chunkCoord.x * cs;
        int localY = by;
        int localZ = bz - chunkCoord.y * cs;

        Chunk chunk = worldManager.GetChunk(chunkCoord);
        if (chunk == null) return;

        // 2.3 — Protecções básicas
        // Não destruir blocos abaixo de y = 0
        if (type == Block.BlockType.AIR && by < 0) return;

        // ADAPTAÇÃO AO PROJETO: No guião verificava localY < 0 || localY >= cs
        // No entanto, o projeto tem chunkHeight 128 diferente do chunkSize 16, 
        // pelo que se deve usar chunk.chunkHeight.
        if (localX < 0 || localX >= cs ||
            localY < 0 || localY >= chunk.chunkHeight ||
            localZ < 0 || localZ >= cs) return;

        // ADAPTAÇÃO AO PROJETO: A propriedade no ficheiro Block.cs chama-se blockType em vez de type.
        Block block = chunk.chunkData[localX, localY, localZ];
        block.blockType = type;
        
        // ADAPTAÇÃO AO PROJETO: Avaliamos o parâmetro `type` recebido e re-atribuímos a tag isSolid corretamente
        block.isSolid = (type != Block.BlockType.AIR);

        chunk.DrawChunk();

        // 1.5 — Fronteira de chunk
        if (localX == 0) RedrawNeighbour(chunkCoord + Vector2Int.left);
        if (localX == cs - 1) RedrawNeighbour(chunkCoord + Vector2Int.right);
        if (localZ == 0) RedrawNeighbour(chunkCoord + Vector2Int.down);
        if (localZ == cs - 1) RedrawNeighbour(chunkCoord + Vector2Int.up);
    }

    void RedrawNeighbour(Vector2Int coord)
    {
        Chunk c = worldManager.GetChunk(coord);
        if (c != null) c.DrawChunk();
    }
}
