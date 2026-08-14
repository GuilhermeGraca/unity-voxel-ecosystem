using UnityEngine;


/// <summary>
/// Animação baseada em sinosóides
/// Gera animações de locomoção sem ficheiros .anim
/// </summary>
public class PRJ_AnimalProceduralAnimation : MonoBehaviour
{
    // Referência direta ao cérebro lógico que dita a velocidade atual de locomoção do corpo
    private PRJ_AgentWander agentBrain;

    [Header("Animation Settings")]
    public float bounceSpeed = 15f;    // Frequência de saltos verticais efetuados pelo animal ao correr
    public float bounceHeight = 0.15f; // Altura máxima do salto vertical (bounce) para simular o movimento de subida e descida do corpo durante a caminhada ou corrida
    public float wobbleSpeed = 10f;    // Frequência de balanço lateral (wobble) para simular o movimento oscilatório das patas alternadas
    public float wobbleAngle = 10f;    // Ângulo máximo de rotação lateral (wobble) para simular o movimento oscilatório das patas alternadas

    // Cache de transformações de descanso (Idle State) configuradas no Editor da Unity
    private Vector3 initialLocalPos;
    private Quaternion initialLocalRot;

    // Temporizador contínuo acumulador do passo cinemático do animal
    private float walkTimer = 0f;

    void Start()
    {
        // Encontra o cérebro do agente no objeto pai (a cápsula)
        agentBrain = GetComponentInParent<PRJ_AgentWander>();

        // Regista os estados neutros de rotação e posição espacial do modelo geométrico
        initialLocalPos = transform.localPosition;
        initialLocalRot = transform.localRotation;
    }

    void Update()
    {
        if (agentBrain == null) return;

        // Verifica se a IA (o cérebro) está a ordenar uma aceleração física mensurável superior a zero (movimento para a frente)
        if (agentBrain.currentMoveForward > 0.05f)
        {
            // O tempo da animação depende da velocidade do agente
            walkTimer += Time.deltaTime * agentBrain.currentMoveForward;
            //se o agente parar a animação para
            //se ele correr o relogio avança mais rapido

            // Calcula o salto/bounce usando um seno
            // Simula o movimento de andar
            //abs para n afundar (impede q seja -1) 
            //multiplicar o bounceheite fora defina a amplitude maxima da função
            //bounce speed define a frequência
            float bounceY = Mathf.Abs(Mathf.Sin(walkTimer * bounceSpeed)) * bounceHeight;
            transform.localPosition = initialLocalPos + new Vector3(0, bounceY, 0);

            // Oscila entre valores negativos e positivos
            // Simula a alternância do peso entre as patas
            float wobbleZ = Mathf.Sin(walkTimer * wobbleSpeed) * wobbleAngle;
            transform.localRotation = initialLocalRot * Quaternion.Euler(0, 0, wobbleZ);
            //N se pode somar pq senão ia dar gimble lock.
            //Para combinar rotações tem q se multiplicar Quaternion
        }
        else
        {
            // Se o agente parar, faz reset ao temporizador e regressa suavemente à posição de descanso
            walkTimer = 0f;

            // Faz o animal regressar à pose inicial de forma suave
            transform.localPosition = Vector3.Lerp(transform.localPosition, initialLocalPos, Time.deltaTime * 10f);
            transform.localRotation = Quaternion.Lerp(transform.localRotation, initialLocalRot, Time.deltaTime * 10f);
        }
    }
}
