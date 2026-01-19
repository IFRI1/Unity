using UnityEngine;
using UnityEngine.UI;

public class StaminaUI : MonoBehaviour
{
    public PlayerController player;
    public Slider staminaSlider;

    private void Start()
    {
        if (player == null)
        {
            player = FindObjectOfType<PlayerController>();
        }
    }

    private void Update()
    {
        if (player != null && staminaSlider != null)
        {
            staminaSlider.value = player.StaminaNormalized;
        }
    }
}
