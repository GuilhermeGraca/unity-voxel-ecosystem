using UnityEngine;

public class Player : MonoBehaviour
{
    [Header("Configurations")]
    public float speed = 5f;
    public float mouseSens = 2f;
    public float gravity = -9.81f;

    private CharacterController controller;
    private Camera cam;
    private float rotationX = 0f;
    private Vector3 velocity;

    void Start()
    {
        // Obtm as referncias dos componentes acoplados
        controller = GetComponent<CharacterController>();
        cam = GetComponentInChildren<Camera>();

        // Esconde e bloqueia o rato no centro do ecra durante a navegao do player
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    // Update is called once per frame
    void Update()
    {
        // Permite ao jogador mover-se e olhar ao redor APENAS quando o cursor est� bloqueado.
        // Assim que o jogador interagir com o terminal (rato desbloqueado), ele perde o controlo de movimento.
        if (Cursor.lockState == CursorLockMode.Locked)
        {
            MovePlayer();
            MoveCamara();
        }
    }

    // Lida com a movimentao WASD e a aplicao de fsica vertical (gravidade).
    void MovePlayer()
    {
        // Captura o input do teclado (WASD ou Setas)
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        // Calcula a direo baseada para onde o jogador est a olhar
        Vector3 movement = transform.right * x + transform.forward * z;
        controller.Move(movement * speed * Time.deltaTime);

        // Reset da gravidade se o jogador estiver no chão para evitar acumulao de fora infinita
        if (controller.isGrounded && velocity.y < 0)
        {
            velocity.y = -2f; // Aplica-se uma leve fora para manter o jogador no chão
        }

        // Aplica a gravidade continuamente
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }

    // Lida com a rotação do corpo do jogador e a inclinação da cabeça (Câmera).
    void MoveCamara()
    {
        float mouseX = Input.GetAxis("Mouse X") * mouseSens;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSens;

        rotationX -= mouseY;
        rotationX = Mathf.Clamp(rotationX, -90f, 90f); // Impede a cabeça de dar uma volta 360

        cam.transform.localRotation = Quaternion.Euler(rotationX, 0f, 0f); // Roda apenas a câmara para olhar para cima/baixo
        transform.Rotate(Vector3.up * mouseX); // Roda o corpo do jogador inteiro para a esquerda/direita
    }
}
