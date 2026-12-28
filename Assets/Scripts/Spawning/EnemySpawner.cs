using UnityEngine;

[DisallowMultipleComponent]
public sealed class EnemySpawner : MonoBehaviour
{
    [SerializeField, Min(0f)] private float _entranceDistance = 8f;
    [SerializeField] private SpawnSmoke _smoke;

    public Enemy Spawn(Enemy prefab, Health target)
    {
        Enemy enemy = Instantiate(prefab, transform.position, transform.rotation);
        enemy.Initialize(target);

        if (enemy.TryGetComponent(out EnemyEntrance entrance))
        {
            Vector3 destination = transform.TransformPoint(Vector3.forward * _entranceDistance);
            entrance.Begin(destination, _smoke != null && _smoke.IsVisible);
        }

        return enemy;
    }
}
