using UnityEngine;
using System.Collections;

public class TerminalActions : MonoBehaviour
{
    [Header("Visual References")]
    public Light[] roomLights; // Lista de luzes do corredor
    public Transform dropPoint; // Coordenada vazia no teto para gerar ra��es
    public float blinkSpeed = 0.4f;

    private Color[] originalColors;
    private Coroutine alarmCoroutine;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // Regista a cor original de todas as luzes para que possam ser restauradas mais tarde (TOOL 2)
        if (roomLights != null && roomLights.Length > 0)
        {
            originalColors = new Color[roomLights.Length];
            for (int i = 0; i < roomLights.Length; i++)
            {
                if (roomLights[i] != null)
                    originalColors[i] = roomLights[i].color;
            }
        }
    }


    // Update is called once per frame
    void Update()
    {
        
    }

    // TOOL 1: Iniciada pelo LLM. Interrompe processos em curso e inicia o modo de emerg�ncia.
    public void ActivateAlarm()
    {
        // Previne que varias instancias da rotina de alarme corram sobrepostas
        if (alarmCoroutine != null) StopCoroutine(alarmCoroutine);

        alarmCoroutine = StartCoroutine(BlinkRedRoutine());
        Debug.Log("M.A.I.A: Red Alarm Activated!");
    }

    // TOOL 2: Iniciada pelo LLM. Para o alarme e volta a colocar as luzes normais azuis.
    public void RestartSystems()
    {
        if (alarmCoroutine != null)
        {
            StopCoroutine(alarmCoroutine);
            alarmCoroutine = null;
        }

        // Restaura as cores originais iterando sobre o Array gravado no metodo Start()
        for (int i = 0; i < roomLights.Length; i++)
        {
            if (roomLights[i] != null)
            {
                roomLights[i].color = originalColors[i];
                roomLights[i].enabled = true;
            }
        }
        Debug.Log("M.A.I.A: Systems Restarted.");
    }

    // Rotina paralela que faz as luzes piscarem continuamente at� ser interrompida.
    private IEnumerator BlinkRedRoutine()
    {
        while (true)
        {
            // Liga as luzes em vermelho
            foreach (Light light in roomLights)
                if (light != null) 
                { 
                    light.color = Color.red; 
                    light.enabled = true; 
                }

            yield return new WaitForSeconds(blinkSpeed);

            // Desliga as luzes para criar o efeito de emerg�ncia
            foreach (Light light in roomLights)
                if (light != null) light.enabled = false;

            yield return new WaitForSeconds(blinkSpeed);
        }
    }

    // TOOL 3: Iniciada pelo LLM. Instancia dinamicamente um objeto f�sico (Ra��o).
    public void DispenseRation()
    {
        if (dropPoint != null)
        {
            // Cria um cubo b�sico atrav�s do c�digo (sem necessidade de um Prefab)
            GameObject ration = GameObject.CreatePrimitive(PrimitiveType.Cube);

            // Coloca a ra��o exatamente na coordenada (Transform) definida pelo utilizador no Editor
            ration.transform.position = dropPoint.position;
            ration.transform.localScale = new Vector3(0.2f, 0.2f, 0.2f); // Reduz o tamanho do cubo 1x1x1

            Renderer rend = ration.GetComponent<Renderer>();
            if (rend != null) rend.material.color = Color.green;

            // Adiciona f�sica para que o bloco caia no ch�o de forma realista
            ration.AddComponent<Rigidbody>();
            Debug.Log("M.A.I.A: Ration Dispensed.");
        }
    }
}
