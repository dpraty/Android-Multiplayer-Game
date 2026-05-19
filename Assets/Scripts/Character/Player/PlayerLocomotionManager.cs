using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerLocomotionManager : CharacterLocomotionManager
{
    // Player Movement Class

    PlayerManager player;

    // we keep a copy of inputs from input manager here to easily update animator params
    [HideInInspector] public float verticalMovement;
    [HideInInspector] public float horizontalMovement;
    [HideInInspector] public float moveAmount;

    [Header("Movement Settings")]
    private Vector3 moveDirection;
    [SerializeField] float moveSpeed = 4.4f;

    [Header("Dodge")]
    private Vector3 rollDirection;
    [SerializeField] float dodgeStaminaCost = 20;

    protected override void Awake()
    {
        base.Awake();

        player = GetComponent<PlayerManager>();
    }

    // Animator values for both the player and client are set here
    protected override void Update()
    {
        base.Update();

        // player logic
        if (player.IsOwner)
        {
            player.characterNetworkManager.animatorVerticalValue.Value = verticalMovement;
            player.characterNetworkManager.animatorHorizontalValue.Value = horizontalMovement;
            player.characterNetworkManager.animatorMoveAmountValue.Value = moveAmount;
        }

        // client logic
        else
        {
            verticalMovement = player.characterNetworkManager.animatorVerticalValue.Value;
            horizontalMovement = player.characterNetworkManager.animatorHorizontalValue.Value;
            moveAmount = player.characterNetworkManager.animatorMoveAmountValue.Value;

            Vector3 bodyForward = player.transform.forward;
            bodyForward.y = 0f;
            if (bodyForward.sqrMagnitude < 0.0001f)
                bodyForward = Vector3.forward;
            bodyForward.Normalize();

            Vector2 direction = new Vector2(bodyForward.x, bodyForward.z);

            Vector2 movement = new Vector2(horizontalMovement, verticalMovement);
            if (movement.sqrMagnitude > 1f)
                movement.Normalize();
            else if (movement.sqrMagnitude > 0.0001f)
                movement = movement.normalized;

            float verticalValue = Vector2.Dot(movement, direction);
            float crossZ = movement.x * direction.y - movement.y * direction.x;
            float horizontalMag = Mathf.Sqrt(Mathf.Max(0f, movement.sqrMagnitude - verticalValue * verticalValue));
            float horizontalValue = Mathf.Sign(crossZ) * horizontalMag;

            if (moveAmount <= 0f)
            {
                horizontalValue = 0f;
                verticalValue = 0f;
            }

            player.playerAnimatorManager.UpdateAnimatorMovementParameters(horizontalValue, verticalValue);
        }
    }

    public void HandleAllMovement()
    {
        HandleGroundedMovement();
    }

    // read movement inputs from player input manager
    private void GetMovementInputs()
    {
        verticalMovement = PlayerInputManager.instance.verticalInput;
        horizontalMovement = PlayerInputManager.instance.horizontalInput;
        moveAmount = PlayerInputManager.instance.moveAmount;
    }

    public void HandleGroundedMovement()
    {
        GetMovementInputs();

        if (PlayerCamera.instance == null)
        {
            moveDirection = verticalMovement * Vector3.forward + horizontalMovement * Vector3.right;
        }
        else
        {
            Vector3 forward = PlayerCamera.instance.GetPlanarCameraForward();
            Vector3 right = PlayerCamera.instance.GetPlanarCameraRight();
            moveDirection = forward * verticalMovement + right * horizontalMovement;
        }

        moveDirection.y = 0;
        if (moveDirection.sqrMagnitude > 0.0001f)
            moveDirection.Normalize();
        else
            moveDirection = Vector3.zero;

        if (!player.canMove)
            return;

        float speed = moveSpeed * Mathf.Clamp(player.movementSpeedMultiplier, 0f, 2f);
        player.characterController.Move(speed * Time.deltaTime * moveDirection);
    }

    public void AttemptToPerformDodge()
    {
        if (player.isPerformingAction)
            return;

        if (player.playerNetworkManager.currentStamina.Value <= 0)
            return;

        if (moveAmount > 0)
        {
            if (PlayerCamera.instance == null)
            {
                rollDirection = verticalMovement * Vector3.forward + horizontalMovement * Vector3.right;
            }
            else
            {
                Vector3 forward = PlayerCamera.instance.GetPlanarCameraForward();
                Vector3 right = PlayerCamera.instance.GetPlanarCameraRight();
                rollDirection = forward * verticalMovement + right * horizontalMovement;
            }

            rollDirection.y = 0;
            rollDirection.Normalize();

            Quaternion playerRotation = Quaternion.LookRotation(rollDirection);
            player.transform.rotation = playerRotation;

            player.playerAnimatorManager.PlayTargetActionAnimation("Roll_Forward", true, true);
        }
        else
        {
            player.playerAnimatorManager.PlayTargetActionAnimation("Backstep", true, true);
        }

        player.playerNetworkManager.currentStamina.Value -= dodgeStaminaCost;
    }
}
