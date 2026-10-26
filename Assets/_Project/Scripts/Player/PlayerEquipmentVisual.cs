
using UnityEngine;

public class PlayerEquipmentVisual : MonoBehaviour
{
    [SerializeField] private Animator bodyAnimator;
    [SerializeField] private GameObject weapon;
    [SerializeField] private RuntimeAnimatorController unarmed;
    [SerializeField] private AnimatorOverrideController armed;

    private void SwitchController(RuntimeAnimatorController controller)
    {
        var state = bodyAnimator.GetCurrentAnimatorStateInfo(0);

        bodyAnimator.runtimeAnimatorController = controller;
        bodyAnimator.Play(state.fullPathHash, 0, state.normalizedTime);
        bodyAnimator.Update(0f);
    }

    [ContextMenu("Equip")]
    public void Equip()
    {
        SwitchController(armed);
        weapon.SetActive(true);
    }

    [ContextMenu("Unequip")]
    public void Unequip()
    {
        SwitchController(unarmed);
        weapon.SetActive(false);
    }
}
