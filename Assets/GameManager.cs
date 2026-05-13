using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public Vector2 lastCheckpointPos;
    public int coinCount = 0;
    public bool hasCheckpoint = false;
    public int checkpointCount = 0;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void SetCheckpoint(Vector2 pos)
    {
        lastCheckpointPos = pos;
        hasCheckpoint = true;
        checkpointCount++;
        Debug.Log("Checkpoint updated: " + pos);
        UIManager.Instance.UpdateCheckpoint(checkpointCount);
    }

    public void AddCoin(int amount)
    {
        coinCount += amount;
        Debug.Log("Coin: " + coinCount);
        UIManager.Instance.UpdateCoin(coinCount);
    }

    public bool UseCoin(int amount)
    {
        if (coinCount >= amount)
        {
            coinCount -= amount;
            return true;
        }
        return false;
    }

}