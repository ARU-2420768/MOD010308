using UnityEngine;

public class StartTurn : MonoBehaviour
{
    [SerializeField] private Player player;

    public void StartGame()
    {
        PlayerManager pm = PlayerManager.Instance;
        if (pm != null && pm.IsPlayerTurn(player))
            pm.StartRoundForActivePlayer();
    }
}