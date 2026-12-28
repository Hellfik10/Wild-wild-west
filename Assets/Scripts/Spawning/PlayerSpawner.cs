using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerSpawner : MonoBehaviour
{
    [SerializeField] private Player _prefab;

    private Player _instance;

    public Player Spawn()
    {
        if (_instance != null)
        {
            return _instance;
        }

        if (_prefab == null || !_prefab.enabled || !_prefab.gameObject.activeSelf)
        {
            Debug.LogError("PlayerSpawner requires an active player prefab.", this);

            return null;
        }

        _instance = Instantiate(_prefab, transform.position, transform.rotation);

        return _instance;
    }
}
