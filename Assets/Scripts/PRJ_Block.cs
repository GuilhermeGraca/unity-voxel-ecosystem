using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Representação de um bloco (Voxel)
/// </summary>
public class PRJ_Block
{
    public enum CubeFace { Front, Back, Top, Bottom, Left, Right }

    // Lista completa de ID's de blocos suportados pelo motor de renderização do projeto
    public enum BlockType { GRASS, DIRT, STONE, AIR, SMOOTHSTONE, COAL, IRON, GOLD, DIAMOND, SANDSTONE, SAND, ICE, SNOWY_DIRT, OAK_LEAVES, OAK_WOOD, 
                            CACTUS, DARK_OAK_WOOD, DARK_OAK_LEAVES, BIRCH_WOOD, BIRCH_LEAVES, OAK_PLANCKS, DARK_OAK_PLANCKS, BIRCH_PLANCKS, STONE_BRICKS, 
                            MOSSY_STONE_BRICKS, PUMPKIN, BOOKSHELF, DIAMOND_BLOCK 
    }

    public BlockType blockType;
    public Vector3 position; // Posição local calculada no espaço tridimensional do chunk
    public bool isSolid; // Evita processamento geométrico se for falso (ex: AR)

    // Definição dos 8 vértices que formam um cubo
    // centralizado na sua origem (offset de 0.5f)
    static readonly Vector3 v0 = new Vector3(-0.5f, -0.5f, 0.5f); // frente,baixo, esquerda
    static readonly Vector3 v1 = new Vector3(0.5f, -0.5f, 0.5f); // frente, baixo, direita
    static readonly Vector3 v2 = new Vector3(0.5f, -0.5f, -0.5f); // trás, baixo, direita
    static readonly Vector3 v3 = new Vector3(-0.5f, -0.5f, -0.5f); // trás, baixo, esquerda
    static readonly Vector3 v4 = new Vector3(-0.5f, 0.5f, 0.5f); // frente, alto, esquerda
    static readonly Vector3 v5 = new Vector3(0.5f, 0.5f, 0.5f); // frente, alto, direita
    static readonly Vector3 v6 = new Vector3(0.5f, 0.5f, -0.5f); // trás, alto, direita
    static readonly Vector3 v7 = new Vector3(-0.5f, 0.5f, -0.5f); // trás, alto, esquerda

    public PRJ_Block(BlockType blockType, Vector3 position)
    {
        this.blockType = blockType;
        this.position = position;
        isSolid = (blockType != BlockType.AIR);
    }

    /// <summary>
    /// Retorna os 4 vértices para desenhar uma face
    /// </summary>
    private Vector3[] getVertices(CubeFace face)
    {
        switch (face)
        {
            case CubeFace.Front:
                return new Vector3[] { v4, v5, v1, v0 };
            case CubeFace.Back:
                return new Vector3[] { v6, v7, v3, v2 };
            case CubeFace.Top:
                return new Vector3[] { v7, v6, v5, v4 };
            case CubeFace.Bottom:
                return new Vector3[] { v0, v1, v2, v3 };
            case CubeFace.Left:
                return new Vector3[] { v7, v4, v0, v3 };
            case CubeFace.Right:
                return new Vector3[] { v5, v6, v2, v1 };
            default:
                throw new System.ArgumentException("CubeFace INVALIDA");
        }
    }

    /// <summary>
    /// Mapeia o posicionamento dos UVs no Atlas de Texturas
    /// Calcula as frações baseadas na linha e coluna da textura
    /// </summary>
    private Vector2[] getUVs(BlockType blockType, CubeFace face)
    {
        // Propriedades físicas do arquivo de imagem do Atlas
        float cols = 16f;
        float rows = 23f; 
        
        float stepX = 1f / cols; // Largura normalizada de um quadrado de textura
        float stepY = 1f / rows; // Altura normalizada de um quadrado de textura

        // Coordenadas (X, Y) do canto inferior esquerdo do bloco no atlas
        Vector2 LBC; 
        //(Colunas, Linhas)
        switch (blockType)
        {
            case BlockType.GRASS:
                if (face == CubeFace.Top)
                    LBC = new Vector2(7f, 10f); // Topo da Relva
                else if (face == CubeFace.Bottom)
                    LBC = new Vector2(6f, 8f); // Fundo (Terra)
                else
                    LBC = new Vector2(6f, 9f); // Lado da Relva
                break;
                
            case BlockType.DIRT:
                LBC = new Vector2(6f, 8f);
                break;
                
            case BlockType.STONE:
                LBC = new Vector2(9f, 18f);
                break;
                
            case BlockType.SAND:
                LBC = new Vector2(14f, 16f);
                break;
                
            case BlockType.SANDSTONE:
                if (face == CubeFace.Top || face == CubeFace.Bottom)
                    LBC = new Vector2(13f, 16f); // Topo/Fundo liso
                else
                    LBC = new Vector2(13f, 15f); // Lado com linhas
                break;
                
            case BlockType.OAK_WOOD:
                if (face == CubeFace.Top || face == CubeFace.Bottom)
                    LBC = new Vector2(0f, 8f); // Topo do Tronco
                else
                    LBC = new Vector2(0f, 9f); // Lado do Tronco
                break;
                
            case BlockType.OAK_LEAVES:
                LBC = new Vector2(0f, 12f);
                break;
                
            case BlockType.ICE:
                LBC = new Vector2(10f, 11f);
                break;
                
            case BlockType.SNOWY_DIRT:
                if (face == CubeFace.Top)
                    LBC = new Vector2(10f, 10f); // Neve Topo
                else if (face == CubeFace.Bottom)
                    LBC = new Vector2(6f, 8f); // Fundo Terra
                else
                    LBC = new Vector2(10f, 9f); // Lado Neve
                break;
                
            case BlockType.CACTUS:
                if (face == CubeFace.Top || face == CubeFace.Bottom)
                    LBC = new Vector2(15f, 7f); // Interior do Cacto
                else
                    LBC = new Vector2(15f, 6f); // Exterior do Cacto com picos
                break;

            case BlockType.SMOOTHSTONE:
                LBC = new Vector2(9f, 17f);
                break;
            case BlockType.COAL:
                LBC = new Vector2(6f, 15f);
                break;
            case BlockType.IRON:
                LBC = new Vector2(7f, 15f);
                break;
            case BlockType.GOLD:
                LBC = new Vector2(8f, 15f);
                break;
            case BlockType.DIAMOND:
                LBC = new Vector2(9f, 15f);
                break;
            case BlockType.DARK_OAK_WOOD:
                if (face == CubeFace.Top || face == CubeFace.Bottom)
                    LBC = new Vector2(2f, 8f);
                else
                    LBC = new Vector2(2f, 9f);
                break;
            case BlockType.DARK_OAK_LEAVES:
                LBC = new Vector2(2f, 12f);
                break;
            case BlockType.BIRCH_WOOD:
                if (face == CubeFace.Top || face == CubeFace.Bottom)
                    LBC = new Vector2(5f, 8f);
                else
                    LBC = new Vector2(5f, 9f);
                break;
            case BlockType.BIRCH_LEAVES:
                LBC = new Vector2(5f, 12f);
                break;
            case BlockType.OAK_PLANCKS:
                LBC = new Vector2(0f, 10f);
                break;
            case BlockType.DARK_OAK_PLANCKS:
                LBC = new Vector2(2f, 10f);
                break;
            case BlockType.BIRCH_PLANCKS:
                LBC = new Vector2(5f, 10f);
                break;
            case BlockType.STONE_BRICKS:
                LBC = new Vector2(9f, 16f);
                break;
            case BlockType.MOSSY_STONE_BRICKS:
                LBC = new Vector2(11f, 16f);
                break;
            case BlockType.PUMPKIN:
                if (face == CubeFace.Top)
                    LBC = new Vector2(6f, 12f);
                else if (face == CubeFace.Front)
                    LBC = new Vector2(6f, 13f);
                else
                    LBC = new Vector2(6f, 11f);
                break;
            case BlockType.BOOKSHELF:
                if (face == CubeFace.Top || face == CubeFace.Bottom)
                    LBC = new Vector2(0f, 10f);
                else
                    LBC = new Vector2(1f, 14f);
                break;
            case BlockType.DIAMOND_BLOCK:
                LBC = new Vector2(9f, 14f);
                break;

            default:
                LBC = new Vector2(0f, 0f); // Default
                break;
        }

        // Calcula as coordenadas exatas dos quatro cantos do quadrado no plano de mapeamento UV (0 a 1)
        return new Vector2[]
        {
            new Vector2(LBC.x * stepX, (LBC.y + 1f) * stepY),        // Top Left
            new Vector2((LBC.x + 1f) * stepX, (LBC.y + 1f) * stepY), // Top Right
            new Vector2((LBC.x + 1f) * stepX, LBC.y * stepY),        // Bottom Right
            new Vector2(LBC.x * stepX, LBC.y * stepY)                // Bottom Left
        };
    }

    /// <summary>
    /// Adiciona a geometria da face ao gerador de malhas do Chunk
    /// Aplica o offset da posição e calcula o índice de triângulos
    /// </summary>
    /// 
    /*
     PARAMETROS:
        - CubeFace face: enum defenido com o nome das faces do cubo;
        - List<Vector3> vertices: lista de vértices do mesh, onde os vértices da face serão adicionados;
        - List<int> triangles: lista de índices dos triângulos do mesh, onde os índices dos triângulos da face serão adicionados;
        - List<Vector2> uvs: lista de coordenadas de textura do mesh, onde as coordenadas de textura da face serão adicionadas.
     NOTA: Inicialmente recebe arrays vazios, e a função é responsável por adicionar os vértices, triângulos e UVs correspondentes à face especificada do bloco.
     */
    public void AddFaceToMeshData(CubeFace face, List<Vector3> vertices, List<int> triangles, List<Vector2> uvs)
    {
        int vertexIndex = vertices.Count; // Índice do próximo vértice a ser adicionado
                                          // Importante para garantir que os triângulos são formados corretamente

        // Para cada vértice da face, adiciona a posição do bloco e as UVs às listas da mesh
        foreach (Vector3 v in getVertices(face))
        {
            vertices.Add(v + this.position); // Adiciona a posição do bloco à posição de cada vértice da face
        }

        // Adiciona em lote os UVs calculados para esta face específica
        Vector2[] faceUVs = getUVs(this.blockType, face);
        uvs.AddRange(faceUVs);

        // Adicionar triângulos com offset
        // Garante que os triângulos referenciam os vértices corretos
        // Triângulo 1
        triangles.Add(vertexIndex + 3);
        triangles.Add(vertexIndex + 1);
        triangles.Add(vertexIndex + 0);
        // Triângulo 2
        triangles.Add(vertexIndex + 3);
        triangles.Add(vertexIndex + 2);
        triangles.Add(vertexIndex + 1);
    }

    /// <summary>
    /// Determina se um bloco é transparente, o que otimiza a renderização
    /// </summary>
    public bool IsTransparent()
    {
        // O ar é transparente e as folhas também
        return blockType == BlockType.AIR || blockType == BlockType.OAK_LEAVES || blockType == BlockType.DARK_OAK_LEAVES || blockType == BlockType.BIRCH_LEAVES;
    }
}
