using Photon.Pun;
using Photon.Realtime;
using UnityEngine;

namespace Arcaedion.Multiplayer
{
    [RequireComponent(typeof(Rigidbody))]
    public class ControleJogadorNet : MonoBehaviourPunCallbacks
    {
        [SerializeField] private float _velocidadeDeMovimento = 5;
        [SerializeField] private float _forcaDoPulo = 300;
        [SerializeField] private float _forcaDoEmpurrao = 500;
        [SerializeField] private Rigidbody _rb;

        private ControleJogador _jogador = null;
        private Camera _camera;
        private Player _photonPlayer;
        private int _id;

        public Rigidbody Rb { get => _rb; set => _rb = value; }

        [PunRPC]
        public void Inicializa(Player player)
        {
            _photonPlayer = player;
            _id = player.ActorNumber;

            // BUG CORRIGIDO: verifica null antes de adicionar à lista
            if (GameManager.Instancia != null && GameManager.Instancia.Jogadores != null)
                GameManager.Instancia.Jogadores.Add(this);

            // Jogadores remotos ficam cinemáticos — posição controlada pelo PhotonTransformView
            if (!photonView.IsMine)
                Rb.isKinematic = true;
        }

        private void Start()
        {
            _rb = GetComponent<Rigidbody>();
            _camera = Camera.main;
        }

        private void Update()
        {
            // BUG CORRIGIDO: sem essa verificação TODOS os clientes controlavam TODOS
            // os objetos jogador, quebrando completamente a lógica de rede.
            if (!photonView.IsMine) return;

            Move();
            Pula();

            if (Input.GetButton("Fire1") && _jogador != null)
            {
                Ray cameraRay = _camera.ScreenPointToRay(Input.mousePosition);
                Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
                float rayLength;

                if (groundPlane.Raycast(cameraRay, out rayLength))
                {
                    Vector3 pointToLook = cameraRay.GetPoint(rayLength);
                    Debug.DrawLine(cameraRay.origin, pointToLook, Color.cyan);

                    // BUG CORRIGIDO: o código original usava coordenadas absolutas do mundo
                    // como vetor de força (pointToLook.x * 100), o que é errado — a força
                    // dependia da posição da câmera no mundo, não da direção do empurrão.
                    // Correção: calcula a direção do jogador local → ponto clicado e empurra
                    // o oponente nessa direção, normalizada.
                    Vector3 empurraoDir = new Vector3(
                        pointToLook.x - _jogador.transform.position.x,
                        0f,
                        pointToLook.z - _jogador.transform.position.z
                    ).normalized;

                    _jogador.Rb.AddForce(empurraoDir * _forcaDoEmpurrao, ForceMode.Impulse);
                }
            }
        }

        private void Pula()
        {
            if (Input.GetButtonDown("Jump"))
            {
                var ray = new Ray(transform.position, Vector3.down);
                if (Physics.Raycast(ray, 1f))
                {
                    Rb.AddForce(Vector3.up * _forcaDoPulo, ForceMode.Impulse);
                }
            }
        }

        private void Move()
        {
            var x = Input.GetAxis("Horizontal") * _velocidadeDeMovimento;
            var z = Input.GetAxis("Vertical") * _velocidadeDeMovimento;
            Rb.velocity = new Vector3(x, Rb.velocity.y, z);
        }

        // BUG CORRIGIDO: adicionada verificação photonView.IsMine para que apenas
        // o cliente dono do objeto registre colisões de trigger.
        private void OnTriggerEnter(Collider other)
        {
            if (!photonView.IsMine) return;

            if (other.gameObject.tag.Equals("Player"))
                _jogador = other.gameObject.GetComponent<ControleJogador>();
        }

        private void OnTriggerExit(Collider other)
        {
            if (!photonView.IsMine) return;

            if (other.gameObject.tag.Equals("Player"))
                _jogador = null;
        }
    }
}
