using System.Collections.Generic;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

[RequireComponent(typeof(CharacterController))]
public class MP2_AgentWander : Agent
{
    [Header("Movimento")]
    public float moveSpeed = 8f;
    public float turnSpeed = 150f;

    [Header("Treino")]
    public bool useRewardShaping = true; //Se tiver a falso usa o metodo esparso

    [Header("Obstáculos")]
    public List<Transform> cactuses; 

    private CharacterController controller;
    private Vector3 velocity;

    public override void Initialize()
    {
        controller = GetComponent<CharacterController>();//Tipo o stairs agent das aulas
    }

    //Logica sempre que o episodio reinicia
    public override void OnEpisodeBegin()
    {
        // Reposiciona o Agente
        // chão começa em 0 e vai até 32 - a área segura é entre 2 e 30
        controller.enabled = false;//motor de fisica n deixa teletransportar um objeto q tenha um character controler
        transform.localPosition = new Vector3(Random.Range(2f, 30f), 2f, Random.Range(2f, 30f));
        transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);//fica a olhar para uma direção aleatoria
        controller.enabled = true;

        // Reposiciona os catos aleatoriamente
        foreach (Transform cacto in cactuses)
        {
            float obsX = Random.Range(2f, 30f);
            float obsZ = Random.Range(2f, 30f);
            // O Y é 1 porque está em cima do chão
            cacto.localPosition = new Vector3(obsX, 1f, obsZ);
        }

        velocity = Vector3.zero;
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        // Não tem observations de vector, Space Size = 0 no Behavior Parameters, 
        // só se usa ray perception sensor para detetar obstáculos
    }

    //É aqui q o cerebro (rede neuronal gerada por PPO) diz ao corpo o q fazer e recebe a fatura(recompensas/penalizações)
    //substitui o papel do Update()
    public override void OnActionReceived(ActionBuffers actions)
    {
        // Ações Contínuas
        // [0] - Acelerar
        // [1] - Rodar
        float moveForward = Mathf.Clamp(actions.ContinuousActions[0], 0f, 1f); // Impede andar para trás, mete a 0 o q for negativo
        float turnInput = Mathf.Clamp(actions.ContinuousActions[1], -1f, 1f); //Como a rede já envia de -1 a 1 não é estritamente necessário fzr clamp mas ajuda no heuristic
        //actions.ContinuosActions é uma propriedade do array de ações contínuas nativo do ML Agents

        // Reward Shaping
        if (useRewardShaping)
        {
            float stepReward = 1f / MaxStep; // É recompensado por sobreviver - reward base
            
            // Recompensa por andar para a frente 
            if (moveForward > 0.1f) 
            {
                stepReward += moveForward * (5f / MaxStep); //acelerar ao maximo dá uma recompensa 5 vezes maior q sobreviver
            }
            
            // Punição por rodar, o agente vai aprender a rodar só se for necessário para não morrer
            stepReward -= Mathf.Abs(turnInput) * (2f / MaxStep);
            //abs para passar para positivo rotação negativa
            //ajuda a evitar q ande em circulos

            AddReward(stepReward);
        }

        //Depois da IA ter sido recompensada ou punida é que realmente traduzimos o que ela mandou fzr para movimento do agente
        //execução mecanica das decisões da rede neuronal

        // Rotação 
        transform.Rotate(0, turnInput * turnSpeed * Time.deltaTime, 0);
        //0 no x e no z para n capotar nem inclinar; o valor do y é q faz rodar sobre si proprio
        //multiplicar pelo tempo garante q a rotação seja a mesma independentemente do framerate
        

        // Movimento para a frente
        Vector3 move = transform.forward * moveForward * moveSpeed;
        //como o agente já foi rodado o transform.forward já aponta para a direção q queremos
        //transform.forward é um vetor que diz para onde o agente está a olhar - comprimento é 1
        //moveForward é a velocidade - 0 a 1
        //moveSpeed é a velocidade maxima - 8
        

        // Gravidade (Character Controller não aplica)
        if (controller.isGrounded && velocity.y < 0f) velocity.y = -2f;
        velocity.y -= 20f * Time.deltaTime;
        
        move.y = velocity.y;

        controller.Move(move * Time.deltaTime);

        // Se acontecer alguma coisa que faça o agente cair da arena reinicia o episódio
        if (transform.localPosition.y < -2f)
        {
            EndWithLoss();
        }
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var ca = actionsOut.ContinuousActions;
        ca[0] = Input.GetAxis("Vertical");   // W/S - acelerar/andar
        ca[1] = Input.GetAxis("Horizontal"); // A/D - rodar
    }

    // Usado em vez do OnTriggerEnter porque o Agente tem CharacterController
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // Verifica se bateu em alguma coisa com a tag Wall (Catos ou Paredes)
        if (hit.collider.CompareTag("Wall"))
        {
            EndWithLoss();
        }
    }

    private void EndWithLoss()
    {
        AddReward(-1f); // Punição por bater
        EndEpisode();
    }
}
