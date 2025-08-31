using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager I { get; private set; }

    [Header("Start-Gold je Spieler")]
    public int player1Gold = 200;   // PlayerId = 1 (Spieler)
    public int player2Gold = 200;   // PlayerId = 2 (KI)

    [Header("Rundeninfo")]
    public int turnNumber = 1;

    void Awake()
    {
        if (I != null && I != this) { Destroy(gameObject); return; }
        I = this;
        // Optional: DontDestroyOnLoad(gameObject);
    }

    // ---------------- Gold-API ----------------
    public int GetGold(int playerId)
    {
        return playerId == 1 ? player1Gold : player2Gold;
    }

    public void AddGold(int playerId, int delta)
    {
        if (playerId == 1) player1Gold += delta;
        else               player2Gold += delta;
    }

    public bool TrySpendGold(int playerId, int amount)
    {
        int current = GetGold(playerId);
        if (current < amount) return false;
        AddGold(playerId, -amount);
        return true;
    }

    // ---------------- Rundenende ----------------
    public void EndTurn()
    {
        // Einkommen aller nicht-neutralen Städte gutschreiben
        // (Neutral = ownerPlayerId == 0)
        try
        {
            if (CityRegistry.Cities != null)
            {
                foreach (var c in CityRegistry.Cities)
                {
                    if (!c) continue;
                    if (c.ownerPlayerId == 0) continue;
                    AddGold(c.ownerPlayerId, c.baseIncome);
                }
            }
        }
        catch { /* falls CityRegistry anders implementiert ist */ }

        turnNumber++;
        Debug.Log($"[Turn] Ende Runde → jetzt Runde {turnNumber}. Gold P1={player1Gold}, P2={player2Gold}");
        // TODO: hier später KI handeln lassen, Bauzeiten ticken etc.
    }
}
