using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

//Script é para ser executado diretamente no editor do Unity
public class MP2_CriarPrefabs : MonoBehaviour
{
    public Material atlasMaterial; //atlas de texturas

    /*
    Context Meny permite que ao colar o script num objeto qqlr da scene,
     pode se clicar com o botão direito no nome do script no inspetor e vai aparecer
     "Gerar e Guardar Meshes no Editor". ao clicar nisso vai gerar os prefabs na cena
    */
    [ContextMenu("Gerar e Guardar Meshes no Editor")]
    void GerarParaOEditor()
    {
        // Chão de GRASS (32x32x1)
        GenerateStructure("MP2_Floor_Grass", new Vector3(0, 0, 0), 32, 1, 32, Block.BlockType.GRASS);

        // Chão de SAND (32x32x1)
        GenerateStructure("MP2_Floor_Sand", new Vector3(40, 0, 0), 32, 1, 32, Block.BlockType.SAND);

        // Parede de STONE (32x8x1)
        GenerateStructure("MP2_Wall_Stone", new Vector3(0, 0, 40), 32, 8, 1, Block.BlockType.STONE);

        // Parede de SMOOTHSTONE (32x8x1)
        GenerateStructure("MP2_Wall_SmoothStone", new Vector3(40, 0, 40), 32, 8, 1, Block.BlockType.SMOOTHSTONE);

        // Cacto (1x4x1)
        GenerateStructure("MP2_Cactus", new Vector3(40, 0, 0), 1, 4, 1, Block.BlockType.CACTUS);

        // Árvore (Oak Tree)
        GenerateTree("MP2_Tree", new Vector3(50, 0, 0));

    }

    //Cria o Array de BlockTypes que vai ser passado para a função BuildMeshFromBlocks
    //Só tem a capacidade de criar estruturas todas do mesmo tipo de bloco
    void GenerateStructure(string name, Vector3 offset, int sizeX, int sizeY, int sizeZ, Block.BlockType blockType)
    {
        Block.BlockType[,,] blocks = new Block.BlockType[sizeX, sizeY, sizeZ];
        for (int x = 0; x < sizeX; x++)
            for (int y = 0; y < sizeY; y++)
                for (int z = 0; z < sizeZ; z++)
                    blocks[x, y, z] = blockType;

        BuildMeshFromBlocks(name, offset, sizeX, sizeY, sizeZ, blocks);
    }

    //Cria uma arvore simples que é só um pilar de madeira com folhas em cima
    void GenerateTree(string name, Vector3 offset)
    {
        int sizeX = 1;
        int sizeY = 5;
        int sizeZ = 1;
        Block.BlockType[,,] blocks = new Block.BlockType[sizeX, sizeY, sizeZ];

        for (int y = 0; y < 3; y++)
            blocks[0, y, 0] = Block.BlockType.OAK_WOOD;

        for (int y = 3; y < 5; y++)
            blocks[0, y, 0] = Block.BlockType.OAK_LEAVES;

        BuildMeshFromBlocks(name, offset, sizeX, sizeY, sizeZ, blocks);
    }

    /*
    Cria uma unica mesh tal como foi feito no MP1
    name - nome do prefab
    offset - posição inicial do prefab
    sizeX, sizeY, sizeZ - dimensões do prefab
    blocks - array 3D com os tipos de bloco q é para colocar em cada posição
    */
    void BuildMeshFromBlocks(string name, Vector3 offset, int sizeX, int sizeY, int sizeZ, Block.BlockType[,,] blocks)
    {
        //para construi o obj 3d é necessáro vert tris e uvs
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();
        List<Vector2> uvs = new List<Vector2>();

        //percorre todos os blocos dentro da area defenida
        for (int x = 0; x < sizeX; x++)
        {
            for (int y = 0; y < sizeY; y++)
            {
                for (int z = 0; z < sizeZ; z++)
                {
                    //obtém o tipo de bloco
                    Block.BlockType type = blocks[x, y, z];
                    if (type == Block.BlockType.AIR) continue;//se o bloco for ar passa à frente

                    Block block = new Block(type, new Vector3(x, y, z)); //cria um block com o tipo e posição local.

                    //verifica se as faces vizinhas são transparentes, 
                    // se forem então tem q se desenhar as faces, adicionasse essas faces à lista
                    //O AddFaceToMeshData injeta os triangulos, vertices e uvs às listas que lhe são passadas
                    //  - tem a capacidade de alterar diretamente as listas no parametros, 
                    //  - listas e arrays são objetos complexos logo o C# altera diretamente nos originais
                    if (IsTransparent(blocks, x, y, z + 1, sizeX, sizeY, sizeZ))//face frontal
                        block.AddFaceToMeshData(Block.CubeFace.Front, vertices, triangles, uvs);
                    if (IsTransparent(blocks, x, y, z - 1, sizeX, sizeY, sizeZ))//face traseira
                        block.AddFaceToMeshData(Block.CubeFace.Back, vertices, triangles, uvs);
                    if (IsTransparent(blocks, x, y + 1, z, sizeX, sizeY, sizeZ))//face superior
                        block.AddFaceToMeshData(Block.CubeFace.Top, vertices, triangles, uvs);
                    if (IsTransparent(blocks, x, y - 1, z, sizeX, sizeY, sizeZ))
                        block.AddFaceToMeshData(Block.CubeFace.Bottom, vertices, triangles, uvs);
                    if (IsTransparent(blocks, x - 1, y, z, sizeX, sizeY, sizeZ))
                        block.AddFaceToMeshData(Block.CubeFace.Left, vertices, triangles, uvs);
                    if (IsTransparent(blocks, x + 1, y, z, sizeX, sizeY, sizeZ))
                        block.AddFaceToMeshData(Block.CubeFace.Right, vertices, triangles, uvs);
                }
            }
        }

        //Cria o objeto no unity
        GameObject obj = new GameObject(name);
        obj.transform.position = offset;

        MeshFilter mf = obj.AddComponent<MeshFilter>(); //guarda forma geometrica
        MeshRenderer mr = obj.AddComponent<MeshRenderer>(); //pintor
        MeshCollider mc = obj.AddComponent<MeshCollider>(); //fisica
        
        //pega nas 3 listas e entrega à classe Mesh
        Mesh mesh = new Mesh();
        mesh.vertices = vertices.ToArray();
        mesh.triangles = triangles.ToArray();
        mesh.uv = uvs.ToArray();
        mesh.RecalculateNormals(); //ajusta como a luz bate na superfície
        mesh.RecalculateBounds(); // ajusta o hitbox

        mf.mesh = mesh;
        mr.material = atlasMaterial;
        mc.sharedMesh = mesh;

#if UNITY_EDITOR //garante que só corre no editor
        // guarda a mesh num ficheiro dentro do projeto para q não exista só em runtime
        if (!AssetDatabase.IsValidFolder("Assets/MP2_Meshes"))
            AssetDatabase.CreateFolder("Assets", "MP2_Meshes");

        string meshPath = $"Assets/MP2_Meshes/{name}.asset";
        AssetDatabase.CreateAsset(mesh, meshPath); //transforma a mesh num asset
        AssetDatabase.SaveAssets();
#endif
    }

    bool IsTransparent(Block.BlockType[,,] blocks, int x, int y, int z, int sizeX, int sizeY, int sizeZ)
    {
        if (x < 0 || x >= sizeX || y < 0 || y >= sizeY || z < 0 || z >= sizeZ)
            return true;

        Block.BlockType type = blocks[x, y, z];
        return type == Block.BlockType.AIR || type == Block.BlockType.OAK_LEAVES;
    }
}
