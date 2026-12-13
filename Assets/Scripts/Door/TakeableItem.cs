using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(ItemData))]
public class TakeableItem : MonoBehaviour
{
    public float pickupRange = 1.8f;
    public KeyCode interactKey = KeyCode.E;

    [Tooltip("Keep false to hide (SetActive(false)) like the Hierarchy eye icon instead of destroying")]
    public bool destroyAfterPickup = false;

    private ItemData itemData;
    private PlayerHolder playerHolder;

    void Awake()
    {
        itemData = GetComponent<ItemData>();

        BoxCollider2D boxCol = GetComponent<BoxCollider2D>();
        boxCol.isTrigger = true;
    }

    void Start()
    {
        playerHolder = FindAnyObjectByType<PlayerHolder>();
    }

    void Update()
    {
        if (playerHolder == null) return;

        float dist = Vector2.Distance(transform.position, playerHolder.transform.position);
        if (dist <= pickupRange && PressedE())
        {
            playerHolder.HoldItem(itemData);

            if (destroyAfterPickup)
            {
                Destroy(gameObject);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }
    }

    private bool PressedE()
    {
        if (Keyboard.current != null && interactKey == KeyCode.E)
        {
            return Keyboard.current.eKey.wasPressedThisFrame;
        }

        return Input.GetKeyDown(interactKey);
    }
}