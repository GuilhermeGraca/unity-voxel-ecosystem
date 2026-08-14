using UnityEngine;

public static class NoiseUtils
{
    /// <summary>
    ///      Fractal Brownian Motion, combina camadas de Perlin Noise para criar um terreno mais complexo e realista.
    ///      Octave - camada de Perlin Noise, cada camada tem:
    ///         Frequency - escala do ruido, quanto maior mais detalhes/mais "ondulado" ser o terreno, quanto menor mais "plano" ser o terreno
    ///         Amplitude - intensidade do ruido, quanto maior mais variaes de altura, mais "montanhoso" ser o terreno, quanto menor mais "plano" ser o terreno
    ///         Persistence - controla como a amplitude diminui a cada octave, quanto maior mais variaes de altura, mais "montanhoso" ser o terreno, quanto menor mais "plano" ser o terreno
    ///         Lacunarity - controla como a frequncia aumenta a cada octave, quanto maior mais detalhes/mais "ondulado" ser o terreno, quanto menor mais "plano" ser o terreno
    ///      
    ///         Scale - controla a frequncia do Perlin Noise, quanto maior, mais "ondulado" ser o terreno, quanto menor, mais "plano" ser o terreno.
    ///         totalAmplitude -  a soma de todas as amplitudes das octaves, usada para normalizar o valor final do rudo para o intervalo [0, 1].
    /// <summary>
    public static float FBm(float x, float z, int octaves, float scale, float persistence = 0.2f, float lacunarity = 2.0f)
    {
        float value = 0f;
        float amplitude = 1f;
        float frequency = 1f;
        float totalAmplitude = 0f;

        for (int i = 0; i < octaves; i++)
        {
            value += Mathf.PerlinNoise(x * scale * frequency, z * scale * frequency) * amplitude;

            totalAmplitude += amplitude;
            amplitude *= persistence; // Decresce a cada oitava
            frequency *= lacunarity; // Cresce a cada oitava
        }

        return value / totalAmplitude; // Normalizar para [0,1]
    }

    
     // Como a função de Perlin Noise apenas recebe 2 dimensões podemos utilizar varias combinações de Perlin Noise 2D para criar um valor de Perlin Noise 3D,
     // tirando a média dos valores obtidos com as combinações.
    public static float Perlin3D(float x, float y, float z)
    {
        //Faz todas as combinações para ficar simetrico
        float xy = Mathf.PerlinNoise(x, y);
        float yz = Mathf.PerlinNoise(y, z);
        float xz = Mathf.PerlinNoise(x, z);
        float yx = Mathf.PerlinNoise(y, x);
        float zy = Mathf.PerlinNoise(z, y);
        float zx = Mathf.PerlinNoise(z, x);
        return (xy + yz + xz + yx + zy + zx) / 6f;
    }
}
