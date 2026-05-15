using UnityEngine;

// Componente base do jogador: expõe o Rigidbody para que outros scripts
// (ex: ControleJogadorNet) possam aplicar forças via trigger de colisão.
[RequireComponent(typeof(Rigidbody))]
public class ControleJogador : MonoBehaviour
{
    [SerializeField] private Rigidbody _rb;

    public Rigidbody Rb { get => _rb; set => _rb = value; }

    private void Awake()
    {
        _rb = GetComponent<Rigidbody>();
    }
}
