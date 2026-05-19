using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class CharacterAnimatorManager : MonoBehaviour
{
    // base class for character animation

    CharacterManager character;

    float vertical;
    float horizontal;

    [Header("Damage Animations")]
    public string hit_Forward;
    public string hit_Backward;

    protected virtual void Awake()
    {
        character = GetComponent<CharacterManager>();
    }

    // function to set animator parameter values
    public void UpdateAnimatorMovementParameters(float horizontalValue, float verticalValue)
    {
        // we apply some damping to get smoother animations
        character.animator.SetFloat("Horizontal", horizontalValue, 0.1f, Time.deltaTime);
        character.animator.SetFloat("Vertical", verticalValue, 0.1f, Time.deltaTime);
    }

    public void UpdateAnimatorAimPitch(float pitchDegrees)
    {
        character.animator.SetFloat("AimPitch", pitchDegrees, 0.08f, Time.deltaTime);
    }

    // function to play a target animation
    public virtual void PlayTargetActionAnimation(string targetAnimation, bool isPerformingAction, bool applyRootMotion = true, bool canRotate = false, bool canMove = false)
    {
        character.animator.applyRootMotion = applyRootMotion;
        character.animator.CrossFade(targetAnimation, 0.2f);
        character.isPerformingAction = isPerformingAction;
        character.canRotate = canRotate;
        character.canMove = canMove;
        character.movementSpeedMultiplier = 1f;
        character.lookSensitivityMultiplier = 1f;

        character.characterNetworkManager.NotifyTheServerOfActionAnimationServerRpc(NetworkManager.Singleton.LocalClientId, targetAnimation, applyRootMotion);
    }

    public virtual void PlayTargetAttackActionAnimation(AttackType attackType, string targetAnimation, bool isPerformingAction, bool applyRootMotion = true, bool canRotate = false, bool canMove = false)
    {
        PlayTargetAttackActionAnimation(
            attackType,
            targetAnimation,
            isPerformingAction,
            applyRootMotion,
            canRotate,
            canMove,
            1f,
            1f);
    }

    public virtual void PlayTargetAttackActionAnimation(
        AttackType attackType,
        string targetAnimation,
        bool isPerformingAction,
        bool applyRootMotion,
        bool canRotate,
        bool canMove,
        float movementSpeedMultiplier,
        float lookSensitivityMultiplier)
    {
        character.characterCombatManager.currentAttackType = attackType;
        character.animator.applyRootMotion = applyRootMotion;
        character.animator.CrossFade(targetAnimation, 0.2f);
        character.isPerformingAction = isPerformingAction;
        character.canRotate = canRotate;
        character.canMove = canMove;
        character.movementSpeedMultiplier = movementSpeedMultiplier;
        character.lookSensitivityMultiplier = lookSensitivityMultiplier;

        character.characterNetworkManager.NotifyTheServerOfAttackActionAnimationServerRpc(
            NetworkManager.Singleton.LocalClientId,
            targetAnimation,
            applyRootMotion,
            (int)attackType,
            canRotate,
            canMove,
            isPerformingAction,
            movementSpeedMultiplier,
            lookSensitivityMultiplier);
    }
}
