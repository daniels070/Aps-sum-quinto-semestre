using Arcaedion.Multiplayer;
using Photon.Pun;
using System.Collections.Generic;
using UnityEngine;

public class GameManager : MonoBehaviourPunCallbacks
{
    public static GameManager Instancia { get; private set; }

    [SerializeField] private string _localizacaoPrefab;
    [SerializeField] private Transform[] _spawns;

    private int _jogadoresEmJogo = 0;
    private List<ControleJogadorNet> _jogadores;

    public List<ControleJogadorNet> Jogadores { get => _jogadores; private set => _jogadores = value; }

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            // BUG CORRIGIDO: o original usava SetActive(false), que deixava o objeto
            // "fantasma" na cena. Destroy remove corretamente a instância duplicada.
            Destroy(gameObject);
            return;
        }

        Instancia = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // BUG CORRIGIDO: a lista era inicializada DEPOIS do RPC, então se o callback
        // chegasse imediatamente o Add() causaria NullReferenceException.
        _jogadores = new List<ControleJogadorNet>();
        photonView.RPC("AdicionaJogador", RpcTarget.AllBuffered);
    }

    [PunRPC]
    private void AdicionaJogador()
    {
        _jogadoresEmJogo++;

        if (_jogadoresEmJogo == PhotonNetwork.PlayerList.Length)
        {
            CriaJogador();
        }
    }

    private void CriaJogador()
    {
        var spawnPos = _spawns[Random.Range(0, _spawns.Length)].position;
        var jogadorObj = PhotonNetwork.Instantiate(_localizacaoPrefab, spawnPos, Quaternion.identity);

        var jogador = jogadorObj.GetComponent<ControleJogadorNet>();
        jogador.photonView.RPC("Inicializa", RpcTarget.All, PhotonNetwork.LocalPlayer);
    }
}
