using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

// Padrão de tool calling (function calling) nativo do Ollama — o caminho que
// OpenAI, Anthropic, Google, MCP e Ollama todos usam. As acções são declaradas
// no campo `tools:[]` do request; o LLM escolhe se chama, qual, e quando, e
// devolve `message.tool_calls` validado contra o schema.
//
// Requer Ollama ≥ 0.3 e modelo com tool support (llama3.2:3b, qwen2.5, llama3.1).

//Tradutor entre Ollama e C#
//Classes abaixo definem os moldes q o JSON deve ter para enviar para a IA
//Serializable diz ao C# e ao Unity q se pode pegar nas classes e converter em dados brutos (como JSON)
//O JsonUtility eq faz a conversão, se n fosse serializable ent n ia conseguir converter n ia enviar msgs vazias
[Serializable]
public class ToolCallFunction
{
    public string name;
    // arguments fica fora — JsonUtility não suporta JSON dinâmico.
}

//ToolCall vai dentro do chatmessage q vai dentro do chat response
[Serializable]
public class ToolCall
{
    public string type = "function";
    public ToolCallFunction function;
}


[Serializable]
public class ChatMessage
{
    public string role; // "system", "user", "assistant" ou "tool"
    public string content; // O texto da mensagem
    public List<ToolCall> tool_calls; // Lista de ações que a IA decidiu executar
}

//RESPOSTA DA IA
//Exemplo:
//{
//  "message": {...},
//  "done": true
//}
[Serializable]
public class ChatResponse
{
    public ChatMessage message;
    public bool done; // true diz que acabou
}

//Vai dentro do JSON enviado ToolsFunctionSchema que vai dentro da ToolFunction que vai dentro do Tools que vai dentro do ChatRequestWithTools
[Serializable]
public class ToolParameterProperties { /* vazio -> emite "properties":{} */ }

//Vai dentro do JSON enviado Tools que vai dentro do ChatRequestWithTools
[Serializable]
public class ToolFunctionSchema
{
    public string type = "object";
    public ToolParameterProperties properties = new();
}
//Template q define como vai ser a estrutura das tools q vamos enviar para o Ollama
//Vai dentro do JSON enviado Tools que vai dentro do ChatRequestWithTools
//Exemplo:
//{
//  "type": "function",
//  "function": {
//      "name": "GetSensorReadings",
//      "parameters": {TOOLPARAMETERPROPERTIES AQUI}
//  }
//}
[Serializable]
public class ToolFunction
{
    public string name;
    public string description;
    public ToolFunctionSchema parameters = new();
}
//Template q define como vai ser a estrutura das tools q vamos enviar para o Ollama
//Vai dentro do JSON enviado no ChatRequestWithTools
//Exemplo:
//{
//  "type": "function",
//  "function": {   
//      TOOLFUNCTION AQUI
//  }
//}
[Serializable]
public class Tool
{
    public string type = "function";
    public ToolFunction function;
}

//Para enviar o pedido ao Ollama
//Tem q ter exatamente os nomes iguais aos do Ollama
//Exemplo:
//{
//  "model": "llama3.2:3b",
//  "messages": [...],
//  "stream":false,
//  "tools": [TOOLAQUI]
//}
[Serializable]
public class ChatRequestWithTools
{
    public string model; //nome do modelo
    public List<ChatMessage> messages; //histórico de mensagens
    public bool stream; //stream diz que queremos a resposta aos poucos ou tudo de uma vez - false - opcional
    public List<Tool> tools; //tools available to LLM - opcional
}

public class LLMAgentWithActions : MonoBehaviour
{
    [Header("Ollama Server Configuration")]
    public string url = "http://localhost:11434/api/chat";
    public string modelName = "llama3.2:3b";

    [Header("References")]
    public AgentConfig agentConfig;
    public TextMeshProUGUI textDisplay; // Mapeia o componente de texto do teu terminal

    [Header("History Settings")]
    public int windowSize = 10;
    public bool validateAgainstDeclaredTools = true;

    private List<ChatMessage> history = new List<ChatMessage>();

    // Ponto de entrada chamado pelo TerminalInteraction quando o utilizador envia uma mensagem. Atualiza o ecrã e inicia o pedido ao LLM.
    public void Ask(string userMessage)
    {
        if (string.IsNullOrWhiteSpace(userMessage)) return; //se a msg estiver vazia n faz nada

        // Atualiza a interface substituindo o texto anterior apenas pelo input atual
        if (textDisplay != null)
        {
            textDisplay.text = $"<b>Tu:</b> {userMessage}";
        }

        // Guarda a mensagem do utilizador no histórico local
        history.Add(new ChatMessage { role = "user", content = userMessage });
        TrimHistory();

        // Dispara o pedido assíncrono para o Ollama
        StartCoroutine(SendChatRequestRoutine());
    }

    // Coroutine principal que comunica com a API local do Ollama via HTTP POST.
    private IEnumerator SendChatRequestRoutine()
    {
        // Constrói o corpo do request contendo o modelo e as ferramentas registadas
        ChatRequestWithTools request = new ChatRequestWithTools
        {
            model = modelName,
            stream = false,
            tools = BuildTools(),
            messages = new List<ChatMessage>()
        };

        // Injeta sempre o System Prompt atualizado no topo de cada chamada para nunca perder a personalidade e as regras
        request.messages.Add(new ChatMessage { role = "system", content = BuildSystemPrompt() });
        request.messages.AddRange(history);

        // Serialização para JSON e configuração do WebRequest
        string jsonBody = JsonUtility.ToJson(request); //converte o "envolope/request criado" em JSON
        byte[] bodyRaw = Encoding.UTF8.GetBytes(jsonBody); //converte o JSON para bytes

        using (UnityWebRequest webRequest = new UnityWebRequest(url, "POST")) //cria o request para enviar para o Ollama
        {
            webRequest.uploadHandler = new UploadHandlerRaw(bodyRaw);
            webRequest.downloadHandler = new DownloadHandlerBuffer();
            webRequest.SetRequestHeader("Content-Type", "application/json");

            // Aguarda a resposta do servidor Ollama (pode demorar alguns segundos dependendo do hardware)
            yield return webRequest.SendWebRequest();

            // Processamento da Resposta
            if (webRequest.result == UnityWebRequest.Result.Success)
            {
                string jsonResponse = webRequest.downloadHandler.text;
                ChatResponse response = JsonUtility.FromJson<ChatResponse>(jsonResponse);//conver o JSON da resposta para C#

                if (response != null && response.message != null)
                {
                    // Guarda o que o assistente respondeu (seja texto ou intenção de tool) no histórico
                    history.Add(response.message);
                    TrimHistory();

                    // O modelo decidiu executar uma ferramenta (Tool Call)
                    if (response.message.tool_calls != null && response.message.tool_calls.Count > 0)
                    {
                        // Executa fisicamente os métodos através do SendMessage (ex: DispenseRation)
                        ExecuteToolCalls(response.message.tool_calls);

                        // Regra crítica do Ollama: Informar que a ferramenta foi executada com sucesso para evitar que a IA entre num loop infinito a tentar executar a mesma ação
                        foreach (var call in response.message.tool_calls)
                        {
                            history.Add(new ChatMessage
                            {
                                role = "tool",
                                content = "{\"status\":\"success\"}"
                            });
                        }
                        TrimHistory();

                        // Como uma tool foi executada, fazemos imediatamente um re-envio em background.
                        // O LLM vai ler que a tool deu "success" e irá gerar a resposta final em formato de diálogo.
                        StartCoroutine(SendChatRequestRoutine());
                    }
                    else
                    {
                        // Se não houver chamadas de ferramentas, significa que o LLM respondeu com diálogo limpo (Ex: "Olá")
                        if (textDisplay != null && !string.IsNullOrEmpty(response.message.content))
                        {
                            textDisplay.text += $"\n\n<b>M.A.I.A:</b> {response.message.content}";
                        }
                    }
                }
                else
                {
                    ShowFallbackError();
                }
            }
            else
            {
                Debug.LogError($"Erro na API do Ollama: {webRequest.error}");
                ShowFallbackError();
            }
        }
    }

    // Executa as ferramentas escolhidas pela IA invocando os métodos no próprio GameObject.
    private void ExecuteToolCalls(List<ToolCall> toolCalls)
    {
        if (toolCalls == null) return;

        foreach (var call in toolCalls)
        {
            string toolName = call?.function?.name?.Trim(); //null conditional para obeter d forma segura
            if (string.IsNullOrEmpty(toolName)) continue;

            // Valida se a ferramenta chamada está na nossa lista de permissões do AgentConfig
            if (validateAgainstDeclaredTools && !IsDeclared(toolName))
            {
                Debug.LogWarning($"Tool rejeitada (não declarada): '{toolName}'");
                continue;
            }

            Debug.Log($"Tool call aprovada: {toolName}");
            // Envia uma mensagem para o próprio GameObject acionar o método C# com o mesmo nome (no TerminalActions.cs)
            gameObject.SendMessage(toolName, SendMessageOptions.DontRequireReceiver); //procura no go um script com a func toolname
        }
    }

    // Exibe a mensagem de erro definida no Inspector caso a ligação falhe.
    private void ShowFallbackError()
    {
        if (textDisplay != null && agentConfig != null)
        {
            textDisplay.text += $"\n<color=red><b>M.A.I.A:</b> {agentConfig.DefaultErrorAnswer}</color>";
        }
    }

    // Junta o ContextPrompt e o AnswerGuideline para criar as regras do LLM.
    private string BuildSystemPrompt()
    {
        var sb = new StringBuilder();
        sb.AppendLine(agentConfig.ContextPrompt);
        sb.AppendLine();
        sb.AppendLine(agentConfig.AnswerGuideline);
        return sb.ToString();
    }

    // Converte a lista de ferramentas do AgentConfig para o formato JSON que o Ollama compreende.
    //Devolve uma lista de tools que dps é passado para JSn com o JSONUtility
    private List<Tool> BuildTools()
    {
        var list = new List<Tool>();
        foreach (var t in agentConfig.Tools)
        {
            list.Add(new Tool
            {
                type = "function",
                function = new ToolFunction
                {
                    name = t.name,
                    description = t.description,
                    parameters = new ToolFunctionSchema(),
                },
            });
        }
        return list;
    }

    // Verifica se uma ferramenta chamada pelo LLM está configurada no nosso sistema.
    private bool IsDeclared(string toolName)
    {
        foreach (var t in agentConfig.Tools)
            if (t.name == toolName) return true;
        return false;
    }

    // Mantém o histórico curto para não exceder a janela de contexto da IA e não consumir demasiada RAM.
    private void TrimHistory()
    {
        while (history.Count > windowSize)
            history.RemoveAt(0); // Remove as mensagens mais antigas (FIFO)

        //MELHORIA: O historico está a gardar os sucessos e falhas de tools, poderia se remover esta informação para não estoirar com a window rapidamente
        //tanto a de a ia dizer q quer usar uma tool como a de dizer q a tool foi bem executada
    }
}