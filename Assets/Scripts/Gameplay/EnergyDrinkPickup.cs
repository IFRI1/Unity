using UnityEngine;

public class EnergyDrinkPickup : MonoBehaviour
{
    public float staminaRestore = 35f;

    private void OnTriggerEnter(Collider other)
    {
        PlayerController player = other.GetComponentInParent<PlayerController>();
        if (player == null) return;

        player.RestoreStamina(staminaRestore);
        Destroy(gameObject);
    }
}
