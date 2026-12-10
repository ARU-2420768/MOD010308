using TMPro;
using UnityEngine;

public class EndTurn : MonoBehaviour
{
    [SerializeField] private Player player;
    [SerializeField] private TextMeshPro playerMemorisedLabel;

    public void SwitchUser()
    {
        PlayerManager pm = PlayerManager.Instance;
        if (pm == null || !pm.PlayerHasMemorisedBoard || !pm.IsPlayerTurn(player))
            return;

#if UNITY_IOS || UNITY_ANDROID
        Handheld.Vibrate();
#endif
        pm.SwitchPlayer();
        if (playerMemorisedLabel != null)
            playerMemorisedLabel.text = "";
    }
}