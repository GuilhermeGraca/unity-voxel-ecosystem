using UnityEngine;

/// <summary>
/// Ajuda a escavar grutas
/// Utiliza o algoritmo de Perlin Worms
/// </summary>
public static class PRJ_CaveGenerator
{
    /// <summary>
    /// Controla o movimento da escavação num túnel
    /// Altera a direção com ruído Perlin
    /// </summary>
    public static void CarveWorm(PRJ_Block[,,] chunkData, int chunkSize, int chunkHeight,
        Vector2Int worldOffset,
        Vector3 start, int steps, float radius,
        float stepSize, float directionScale)
    {
        Vector3 pos = start;
        for (int i = 0; i < steps; i++)
        {
            // Calcula ângulos de direção nas 3 dimensões
            // Adiciona offsets para não correlacionar os eixos
            float nx = NoiseUtils.Perlin3D(pos.x * directionScale,
            pos.y * directionScale,
            pos.z * directionScale) * 2f - 1f;
            float ny = NoiseUtils.Perlin3D(pos.y * directionScale + 100f,
            pos.z * directionScale + 100f,
            pos.x * directionScale + 100f) * 2f - 1f;
            float nz = NoiseUtils.Perlin3D(pos.z * directionScale + 200f,
            pos.x * directionScale + 200f,
            pos.y * directionScale + 200f) * 2f - 1f;

            // Suaviza a oscilação vertical (eixo Y multiplicado por 0.5f) para evitar que as grutas subam ou desçam de forma demasiado abrupta
            Vector3 dir = new Vector3(nx, ny * 0.5f, nz).normalized;
            pos += dir * stepSize; // Desloca fisicamente o centro da "minhoca"

            // Executa a escavação esférica tridimensional em redor da nova posição alcançada
            CarveAt(chunkData, chunkSize, chunkHeight, worldOffset, pos, radius);
        }
    }

    /// <summary>
    /// Escava uma esfera de ar com um dado raio
    /// Converte vetores globais para o chunk
    /// </summary>
    static void CarveAt(PRJ_Block[,,] chunkData, int chunkSize, int chunkHeight,
        Vector2Int worldOffset, Vector3 center, float radius)
    {
        // Converte as coordenadas globais contínuas (floats) em índices locais de array discretos (inteiros)
        int localX = Mathf.RoundToInt(center.x) - worldOffset.x * chunkSize;
        int localY = Mathf.RoundToInt(center.y);
        int localZ = Mathf.RoundToInt(center.z) - worldOffset.y * chunkSize;

        int r = Mathf.CeilToInt(radius); // Margem de teto para a caixa envolvente de delimitação (Bounding Box)

        // Executa uma varredura volumétrica em cubo em redor do ponto central
        for (int dx = -r; dx <= r; dx++)
        {
            for (int dy = -r; dy <= r; dy++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    // Garante que a remoção de blocos
                    // faz uma forma esférica
                    if (dx * dx + dy * dy + dz * dz > radius * radius) continue;

                    int bx = localX + dx;
                    int by = localY + dy;
                    int bz = localZ + dz;

                    // Validação contra estouro de limites do array e proteção do fundo do mapa (não escava o bloco y=0/y=1)
                    if (bx >= 0 && bx < chunkSize &&
                    by > 1 && by < chunkHeight &&
                    bz >= 0 && bz < chunkSize)
                    {
                        // Esvazia as propriedades físicas e lógicas do bloco, abrindo espaço para cavernas transitáveis
                        chunkData[bx, by, bz].blockType = PRJ_Block.BlockType.AIR; // Ar
                        chunkData[bx, by, bz].isSolid = false; // Garante que o bloco é marcado como não sólido
                    }
                }
            }  
        }
    }
}
