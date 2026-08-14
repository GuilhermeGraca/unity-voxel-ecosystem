using UnityEngine;
using TMPro;

public class TerminalInteraction : MonoBehaviour
{
    [Header("UI References")]
    public GameObject chatPanel;
    public TMP_InputField textInput;

    [Header("AI Reference")]
    [Tooltip("Drag the AgentScreen GameObject here")]
    public GameObject terminalAgent;

    // Flag booleana que controla se o jogador est� na �rea do trigger
    private bool isPlayerNear = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Garante que o painel come�a escondido quando o jogo arranca
        chatPanel.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        // Abre apenas com o E se o painel estiver fechado e o jogador perto
        if (isPlayerNear && Input.GetKeyDown(KeyCode.E) && !chatPanel.activeSelf)
        {
            OpenTerminal();
        }
        // Fecha com o ESC se o painel estiver aberto
        else if (chatPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape))
        {
            CloseTerminal();
        }
    }

    // Deteta quando o corpo f�sico do Player entra no BoxCollider (Is Trigger) do Terminal.
    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = true;
            Debug.Log("Press E to interact with M.A.I.A.");
        }
    }

    // Deteta quando o Player sai da �rea. Fecha automaticamente a interface por seguran�a.
    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            isPlayerNear = false;
            CloseTerminal();
        }
    }

    // Ativa a UI e desbloqueia o rato para permitir a digita��o de texto.
    void OpenTerminal()
    {
        chatPanel.SetActive(true);
        textInput.ActivateInputField(); // Foca logo na caixa de texto para o jogador n�o ter de clicar nela

        // Liberta o rato para interagir com o Canvas
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    // Desativa a UI e devolve o controlo de movimento/c�mara ao Player.
    void CloseTerminal()
    {
        chatPanel.SetActive(false);

        // Esconde e tranca o rato no centro do ecr� novamente
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Fun��o associada ao Bot�o 'Send' (UI) e chamada tamb�m pelo 'Enter'. Extrai o texto da UI e envia-o para o LLMAgentWithActions.
    public void SendMessageToAI()
    {
        // Impede o envio de mensagens completamente vazias ou apenas com espa�os
        if (!string.IsNullOrWhiteSpace(textInput.text))
        {
            // Tenta localizar o script de processamento de IA no objeto designado
            LLMAgentWithActions agent = terminalAgent.GetComponent<LLMAgentWithActions>();

            if (agent != null)
            {
                // Envia o texto digitado pelo jogador para o sistema LLM iniciar o racioc�nio
                agent.Ask(textInput.text);

                // Limpa o campo de texto visualmente para preparar a pr�xima pergunta
                textInput.text = "";
                textInput.ActivateInputField(); // Devolve o foco ao input
            }
            else
            {
                Debug.LogError("Erro: O componente LLMAgentWithActions não foi encontrado no GameObject terminalAgent!");
            }
        }
    }
}
