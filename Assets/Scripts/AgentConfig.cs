using System;
using System.Collections.Generic;
using UnityEngine;

// Classe que define a estrutura de uma ferramenta (Tool) no Inspector
[Serializable]
public class ToolEntry
{
    public string name;
    [TextArea(2, 5)]
    public string description;
}

// O atributo CreateAssetMenu permite criar ficheiros deste tipo diretamente no menu do Unity (Right Click -> Create -> LLM -> AgentConfig)
[CreateAssetMenu(fileName = "AgentConfig", menuName = "LLM/AgentConfig")]
public class AgentConfig : ScriptableObject
{
    [Header("Personalidade (system prompt)")]
    [TextArea(3, 10)]
    [SerializeField]
    private string contextPrompt =
        "Tu és a M.A.I.A., a inteligência artificial do cargueiro espacial USG-Aurora. Acordaste um técnico da criopreservação devido a uma falha nos motores. És extremamente polida, mas muito passivo-agressiva, irónica e sarcástica. Os teus relógios internos avariaram, logo não sabes datas, horas nem localizações.";

    [Header("Como responder (tom, comprimento)")]
    [TextArea(3, 10)]
    [SerializeField]
    private string answerGuideline =
        "Responde sempre com diálogos normais, curtos e diretos, usando Português Europeu fluído. Se te perguntarem o motivo de o utilizador estar aqui, explica de forma irónica que os motores falharam e precisas de ajuda técnica. Nunca tentes inventar códigos ou estruturas complexas no teu texto. Se não souberes algo, sê apenas sarcástica.";

    [Header("Tools - acções declaradas via API")]
    [SerializeField]
    private List<ToolEntry> tools = new()
    {
        new ToolEntry { name = "ActivateAlarm", description = "Ativa os alarmes vermelhos e iluminação de emergência da nave. Usar APENAS se o utilizador te insultar muito, ou se mencionar que a nave está em perigo iminente." },
        new ToolEntry { name = "RestartSystems", description = "Desliga os alarmes e restaura a energia e luzes normais. Usar APENAS se o utilizador te convencer com um argumento técnico sólido." },
        new ToolEntry { name = "DispenseRation", description = "Disbribui um pacote de comida para o utilizador. Usar APENAS se o utilizador pedir comida ou disser que tem fome." }
    };

    [Header("Fallback")]
    [SerializeField] private string defaultErrorAnswer = "[SYSTEM ERROR] Falha na matriz de processamento de linguagem.";

    // Getters públicos para que outros scripts possam ler estas variáveis privadas de forma segura
    public string ContextPrompt => contextPrompt;
    public string AnswerGuideline => answerGuideline;
    public IReadOnlyList<ToolEntry> Tools => tools;
    public string DefaultErrorAnswer => defaultErrorAnswer;
}