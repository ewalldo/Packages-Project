using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace LootSystem.Samples
{
    public class LootSpawn : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField][Tooltip("Loot pool where the loot will be pulled from")]
        private LootPool lootPool;
        [SerializeField][Tooltip("The offset range from this object transform")]
        private Vector3 offsetRange;
        [SerializeField][Tooltip("Effect to play when the loot is spawned")]
        private GameObject particleSystemSimpleExplosion;

        private SpriteRenderer spriteRenderer;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            CheckForReset();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (spriteRenderer.enabled)
            {
                // Pull twice from the pool
                lootPool.SpawnDrop(2, transform.position, offsetRange);
                spriteRenderer.enabled = false;

                GameObject explosion = Instantiate(particleSystemSimpleExplosion, this.transform.position, Quaternion.identity);
                Destroy(explosion, 4f);
            }
        }

        private void CheckForReset()
        {
            if (Keyboard.current.rKey.wasPressedThisFrame)
            {
                spriteRenderer.enabled = true;
            }
        }
    }
}
