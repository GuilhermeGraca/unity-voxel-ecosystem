using System.Collections.Generic;
using UnityEngine;
public class Block
{
    public enum CubeFace { Front, Back, Top, Bottom, Left, Right }
    public enum BlockType { GRASS, DIRT, STONE, AIR, SMOOTHSTONE, COAL, IRON, GOLD, DIAMOND, SANDSTONE, SAND, ICE, SNOWY_DIRT, OAK_LEAVES, OAK_WOOD, CACTUS }

    public BlockType blockType;
    public Vector3 position;
    public bool isSolid;

    // Vértices do cubo
    static readonly Vector3 v0 = new Vector3(-0.5f, -0.5f, 0.5f); // frente,baixo, esquerda
    static readonly Vector3 v1 = new Vector3(0.5f, -0.5f, 0.5f); // frente, baixo, direita
    static readonly Vector3 v2 = new Vector3(0.5f, -0.5f, -0.5f); // trás, baixo, direita
    static readonly Vector3 v3 = new Vector3(-0.5f, -0.5f, -0.5f); // trás, baixo, esquerda
    static readonly Vector3 v4 = new Vector3(-0.5f, 0.5f, 0.5f); // frente, alto, esquerda
    static readonly Vector3 v5 = new Vector3(0.5f, 0.5f, 0.5f); // frente, alto, direita
    static readonly Vector3 v6 = new Vector3(0.5f, 0.5f, -0.5f); // trás, alto, direita
    static readonly Vector3 v7 = new Vector3(-0.5f, 0.5f, -0.5f); // trás, alto, esquerda

    public Block(BlockType blockType, Vector3 position)
    {
        this.blockType = blockType;
        this.position = position;
        isSolid = (blockType != BlockType.AIR);
    }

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


    // Função refatorada a comparar com o guião de aula. Com o switch fica mais facil de adicionar mais blocos e com o atlasSize e step fica mais facil de
    // compreender e não é preciso repetir as divisões
    private Vector2[] getUVs(BlockType blockType, CubeFace face)
    {
        float atlasSize = 16f; // Tamanho do atlas de texturas (16x16 blocos, cada bloco tem uma textura de 1/16 do atlas)
        float step = 1f / atlasSize; // Tamanho de cada bloco no atlas de texturas (1/16 do atlas)

        // DEFINIR TEXTURAS PARA CADA FACE DE CADA BLOCO
        Vector2 LBC; // Coordenadas do Left Bottom Corner no atlas de texturas

        switch (blockType)
        {
            case BlockType.GRASS:
                if (face == CubeFace.Top)
                    LBC = new Vector2(2f, 6f);
                else if (face == CubeFace.Bottom)
                    LBC = new Vector2(2f, 15f);
                else
                    LBC = new Vector2(3f, 15f);
                break;
            case BlockType.STONE:
                LBC = new Vector2(0f, 14f);
                break;
            case BlockType.DIRT:
                LBC = new Vector2(2f, 15f);
                break;
            case BlockType.SMOOTHSTONE:
                LBC = new Vector2(1f, 15f);
                break;
            case BlockType.COAL:
                LBC = new Vector2(2f, 13f);
                break;
            case BlockType.IRON:
                LBC = new Vector2(1f, 13f);
                break;
            case BlockType.GOLD:
                LBC = new Vector2(0f, 13f);
                break;
            case BlockType.DIAMOND:
                LBC = new Vector2(2f, 12f);
                break;
            case BlockType.SANDSTONE:
                if (face == CubeFace.Top)
                    LBC = new Vector2(0f, 4f);
                else if (face == CubeFace.Bottom)
                    LBC = new Vector2(0f, 2f);
                else
                    LBC = new Vector2(0f, 3f);
                break;
            case BlockType.SAND:
                LBC = new Vector2(2f, 14f);
                break;
            case BlockType.ICE:
                LBC = new Vector2(3f, 11f);
                break;
            case BlockType.SNOWY_DIRT:
                if (face == CubeFace.Top)
                    LBC = new Vector2(2f, 11f);
                else if (face == CubeFace.Bottom)
                    LBC = new Vector2(2f, 15f);
                else
                    LBC = new Vector2(4f, 11f);
                break;
            case BlockType.OAK_LEAVES:
                LBC = new Vector2(4f, 12f);
                break;
            case BlockType.OAK_WOOD:
                if (face == CubeFace.Top || face == CubeFace.Bottom)
                    LBC = new Vector2(5f, 14f);
                else
                    LBC = new Vector2(4f, 14f);
                break;
            case BlockType.CACTUS:
                if (face == CubeFace.Top)
                    LBC = new Vector2(5f, 11f);
                else if (face == CubeFace.Bottom)
                    LBC = new Vector2(7f, 11f);
                else
                    LBC = new Vector2(6f, 11f);
                break;
            default:
                throw new System.ArgumentException("BlockType INVALIDO");
        }

        LBC = LBC / atlasSize; // Normalizar as coordenadas do Left Bottom Corner para o intervalo [0, 1] / tamanho do atlas de texturas

        Vector2 uv00 = LBC;                           // Canto inferior-esquerdo
        Vector2 uv10 = LBC + new Vector2(step, 0f);   // Canto inferior-direito
        Vector2 uv01 = LBC + new Vector2(0f, step);   // Canto superior-esquerdo
        Vector2 uv11 = LBC + new Vector2(step, step); // Canto superior-direito

        return new[] { uv11, uv01, uv00, uv10 };
    }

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
        //Anted d começar tem q se saber em q ponto da lista se está
        int vertexIndex = vertices.Count; // vertices.Count retorna o número de vértices já presentes na lista, ou seja, o índice do próximo vértice a ser adicionado.
                                          // Isto é importante para garantir que os triângulos sejam formados corretamente, pois eles referenciam os índices dos vértices na lista.
                                          // Ao obter o vertexIndex antes de adicionar os novos vértices, podemos usar esse índice como base para calcular os índices dos triângulos
                                          // que serão formados com os novos vértices adicionados.

        // Para cada vértice da face, adiciona a posição do bloco (this.position) para posicionar corretamente os vértices no mundo, e depois adiciona os vértices e UVs às listas da mesh.
        foreach (Vector3 v in getVertices(face))
        {
            vertices.Add(v + this.position); // Adiciona a posição do bloco à posição de cada vértice da face
        }

        Vector2[] faceUVs = getUVs(this.blockType, face);
        uvs.AddRange(faceUVs);//pega no array e despeja os valores na lista

        // Adicionar triângulos COM OFFSET (vertexIndex + ...)
        // O offset é necessário para garantir que os triângulos referenciem os vértices corretos na lista,
        // considerando os vértices já presentes antes de adicionar os novos vértices da face atual.
        triangles.Add(vertexIndex + 3);
        triangles.Add(vertexIndex + 1);
        triangles.Add(vertexIndex + 0);
        triangles.Add(vertexIndex + 3);
        triangles.Add(vertexIndex + 2);
        triangles.Add(vertexIndex + 1);
    }

    // Função auxiliar para determinar se um bloco é transparente. Blocos transparentes não bloqueiam a visão, o que é importante para otimizar a renderização,
    // pois blocos transparentes não precisam de faces ocultas removidas.
    public bool IsTransparent()
    {
        // O ar é transparente e as folhas também
        return blockType == BlockType.AIR || blockType == BlockType.OAK_LEAVES;
    }
}
