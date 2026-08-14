using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

/// <summary>
/// Agente de Aprendizagem por Reforço (ML-Agents)
/// Controla a locomoção de seres vivos no mapa
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PRJ_AgentWander : Agent
{
    [Header("Movimento")]
    public float moveSpeed = 8f;
    public float turnSpeed = 150f;

    // Se ativo, injeta recompensas contínuas incrementais para moldar a locomoção eficiente rápida. Se desativado, o modelo rege-se por feedback esparso
    [Header("Treino")]
    public bool useRewardShaping = true;

    [HideInInspector] public Transform playerTransform;
    [HideInInspector] public float maxDistance = 100f;

    private CharacterController controller;
    private Vector3 velocity;

    public override void Initialize()
    {
        // Obtém a referência ao motor de locomoção e colisão física nativo da Unity
        controller = GetComponent<CharacterController>();
    }

    public override void OnEpisodeBegin()
    {
        // Inicializa a velocidade do ciclo de treino. 
        // Reposicionamento removido para acomodar o spawning dinâmico à medida que novos chunks são gerados em tempo de execução
        velocity = Vector3.zero;
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        // Este modelo não tem observações de vetores numéricos manuais na memória (Space Size = 0 no painel inspector)
        // Toda a sua perceção espacial vem do Ray Perception Sensor 3D 
    }

    // Variáveis em cache partilhadas diretamente com o sistema de animação procedimental do esqueleto 3D
    [HideInInspector] public float currentMoveForward;
    [HideInInspector] public float currentTurn;

    /// <summary>
    /// Controla o movimento do agente usando a rede neuronal
    /// e aplica as recompensas de treino
    /// </summary>
    public override void OnActionReceived(ActionBuffers actions)
    {
        // Extrai as ações contínuas da rede neuronal normalizando-as sob limites matemáticos estritos
        currentMoveForward = Mathf.Clamp(actions.ContinuousActions[0], 0f, 1f); // 0 a 1 (Apenas caminha para a frente ou para)
        currentTurn = Mathf.Clamp(actions.ContinuousActions[1], -1f, 1f);       // -1 a 1 (Controlo angular de rotação Esquerda/Direita)

        // Reward Shaping
        if (useRewardShaping)
        {
            // Penalização base minúscula por cada frame vivo, forçando o agente a procurar objetivos em vez de ficar parado
            float stepReward = 1f / MaxStep;

            // Bonificação substancial se o agente optar por avançar para a frente com velocidade
            if (currentMoveForward > 0.1f) stepReward += currentMoveForward * (5f / MaxStep);

            // Penalização de estabilidade: Pune o agente se ele girar excessivamente no próprio eixo de forma frenética
            stepReward -= Mathf.Abs(currentTurn) * (2f / MaxStep);
            AddReward(stepReward); // Consolida e incrementa a pontuação no cérebro do modelo
        }
    }

    private void Update()
    {
        //Logica de movimento antes estava no onaction recieved - se só tomasse decisão a cada 5 frames só se mexia a cada 5 frames
        //aqui passou para o update, trata a intenção da IA como algo continuo. fica mais fluido

        // Controlo de Distância Limite
        if (playerTransform != null)
        {
            float dx = Mathf.Abs(transform.position.x - playerTransform.position.x);
            float dz = Mathf.Abs(transform.position.z - playerTransform.position.z);

            // Verifica a distância usando limites de uma caixa quadrada - formula é a distancia em "tabuleiro de xadrez" andar da diagonal conta 1
            // Se o agente sair da área de renderização do jogador, é destruído
            if (dx > maxDistance || dz > maxDistance)
            {
                Destroy(gameObject);
                return;
            }
        }

        // Rotação 
        transform.Rotate(0, currentTurn * turnSpeed * Time.deltaTime, 0);

        // Traduz a velocidade para a frente baseando-se na orientação atual do Transform do agente
        Vector3 move = transform.forward * currentMoveForward * moveSpeed;

        // Cálculo manual da gravidade
        if (controller.isGrounded && velocity.y < 0f) velocity.y = -2f; // Mantém o agente colado ao chão - se já estiver no chão tem uma força pequena a puxar para baixo
        velocity.y -= 20f * Time.deltaTime; // Aceleração gravítica constante g = 20 - a cada frame a velocidade vai ficando cada vez mais negativa

        move.y = velocity.y;

        // Executa a translação física tridimensional considerando a variação do tempo (DeltaTime)
        controller.Move(move * Time.deltaTime);

        // Se por falha de colisão o agente cair no vácuo, limpa o objeto
        if (transform.localPosition.y < -2f)
        {
            Destroy(gameObject);
            return;
        }
    }

    /// <summary>
    /// Permite o controlo manual com o teclado (W,A,S,D) - Modo heuristico
    /// </summary>
    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var ca = actionsOut.ContinuousActions;
        ca[0] = Input.GetAxis("Vertical");   // W/S - acelerar/andar
        ca[1] = Input.GetAxis("Horizontal"); // A/D - rodar
    }
}
