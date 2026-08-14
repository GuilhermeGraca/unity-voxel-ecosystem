using UnityEngine;

public static class CaveGenerator
{
    // Fun��es dos worms foram alteradas para receber o chunkHeight tamb�m
    public static void CarveWorm(Block[,,] chunkData, int chunkSize, int chunkHeight,
        Vector2Int worldOffset,
        Vector3 start, int steps, float radius,
        float stepSize, float directionScale)
    {
        Vector3 pos = start;
        for (int i = 0; i < steps; i++)
        {
            // Direc��o determinada por noise
            float nx = NoiseUtils.Perlin3D(pos.x * directionScale,
            pos.y * directionScale,
            pos.z * directionScale) * 2f - 1f; 
            //*2f-1f: passa o valor de [0 a 1] a [-1 +1] . Ou seja pode virar à esquerda ou à direita
            float ny = NoiseUtils.Perlin3D(pos.y * directionScale + 100f,
            pos.z * directionScale + 100f,
            pos.x * directionScale + 100f) * 2f - 1f;
            float nz = NoiseUtils.Perlin3D(pos.z * directionScale + 200f,
            pos.x * directionScale + 200f,
            pos.y * directionScale + 200f) * 2f - 1f;
            //os offset: +100 +200 é pa ir buscar outras zonas de ruido - n tem o mesmo ruido em x y z
            Vector3 dir = new Vector3(nx, ny * 0.5f, nz).normalized; //não é tão forte na vertical. cria tuneis mais horizontais
            pos += dir * stepSize;
            // Escavar esfera  volta da posição actual
            CarveAt(chunkData, chunkSize, chunkHeight, worldOffset, pos, radius);
        }
    }
    static void CarveAt(Block[,,] chunkData, int chunkSize, int chunkHeight,
        Vector2Int worldOffset, Vector3 center, float radius)
    {
        // Converter coordenadas globais para locais
        int localX = Mathf.RoundToInt(center.x) - worldOffset.x * chunkSize;
        int localY = Mathf.RoundToInt(center.y);
        int localZ = Mathf.RoundToInt(center.z) - worldOffset.y * chunkSize;
        int r = Mathf.CeilToInt(radius); //arredonda pa cima 

        //3 ciclos for q vão de -r a r em todos os eixos: forma um cubo em redor de center
        for (int dx = -r; dx <= r; dx++)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    //verifica para cada bloco do cubo, se a distancia do bloco ao centro for mair que o raixo não destroi (continue)
                    if (dx * dx + dy * dy + dz * dz > radius * radius) continue; //formula da esfera
                    //coords do bloc q se está a processar (local é o centro dx é em relação ao centro)
                    int bx = localX + dx;
                    int by = localY + dy;
                    int bz = localZ + dz;
                    //se o bloco estiver dentro do chunk, não tem capacidade de escavar fora do chunk
                    //by > 1 evita escavar bedrock
                    if (bx >= 0 && bx < chunkSize &&
                    by > 1 && by < chunkHeight &&
                    bz >= 0 && bz < chunkSize)
                    {
                        chunkData[bx, by, bz].blockType = Block.BlockType.AIR; // Ar
                        chunkData[bx, by, bz].isSolid = false; // Garantir que o bloco � marcado como n�o s�lido
                    }
                }
            }  
        }
    }
}
