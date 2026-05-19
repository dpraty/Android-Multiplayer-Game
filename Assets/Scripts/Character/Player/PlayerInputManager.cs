using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

public class PlayerInputManager : MonoBehaviour
{
    // Player Input Manager Class Singleton
    public static PlayerInputManager instance;

    public PlayerManager player;

    [Header("Player Inputs")]
    [SerializeField] Vector2 movementInput;
    public float verticalInput;
    public float horizontalInput;
    public float moveAmount;
    [SerializeField] bool lightAttackInput = false;
    [SerializeField] bool dodgeInput = false;
    [SerializeField] bool switchMeleeWeaponInput = false;

    [Header("Look")]
    [SerializeField] float touchLookPixelsToDegrees = 0.12f;

    [Header("Touchscreen Controls")]
    public TouchJoystick movementJoystick;
    public TouchButton lightAttackButton;
    public TouchSquareButton dodgeButton;
    public TouchSquareButton switchMeleeWeaponButton;

    // Finger variable to track joystick input
    private Finger movementFinger;
    private Finger lookFinger;
    private Vector2 lastLookFingerScreenPos;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    // Subscribe and un-subscribe to Finger Down, Finger Move and Finger Up events on Enable and Disable
    private void OnEnable()
    {
        UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Enable();
        UnityEngine.InputSystem.EnhancedTouch.TouchSimulation.Enable();
        Touch.onFingerDown += HandleFingerDown;
        Touch.onFingerMove += HandleFingerMove;
        Touch.onFingerUp += HandleFingerUp;
    }

    private void OnDisable()
    {
        Touch.onFingerDown -= HandleFingerDown;
        Touch.onFingerMove -= HandleFingerMove;
        Touch.onFingerUp -= HandleFingerUp;
        UnityEngine.InputSystem.EnhancedTouch.TouchSimulation.Disable();
        UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport.Disable();
    }

    private void OnDestroy()
    {
        SceneManager.activeSceneChanged -= OnSceneChange;
    }

    // Activate Touch Controls when we load into the world scene, de-activate it when loading out of world scene
    private void OnSceneChange(Scene oldScene, Scene newScene)
    {
        if (newScene.buildIndex == WorldGameManager.instance.GetWorldSceneIndex())
        {
            instance.enabled = true;
            gameObject.SetActive(true);
        }
        else
        {
            gameObject.SetActive(false);
            instance.enabled = false;
        }
    }

    private void Start()
    {
        // Don't destroy when loading into scenes - why is it in start not awake?
        DontDestroyOnLoad(gameObject);

        // Subscribe to On Scene Change and then disable the insance and deactivate the Game Object
        SceneManager.activeSceneChanged += OnSceneChange;
        gameObject.SetActive(false);
        instance.enabled = false;

    }

    // collect all inputs on every frame
    private void Update()
    {
        HandleAllInput();
    }

    private void HandleAllInput()
    {
        HandleMovementInput();
        HandleDodgeInput();
        HangleLightAttackInput();
        HandleSwitchMeleeWeaponInput();
    }

    private void HandleMovementInput()
    {
        verticalInput = movementInput.y;
        horizontalInput = movementInput.x;

        moveAmount = Mathf.Clamp01(Mathf.Abs(verticalInput) + Mathf.Abs(horizontalInput));

        if (moveAmount != 0)
            moveAmount = 1;

        if (player == null)
            return;

        UpdateFpAnimatorMovementParameters();
    }

    private void UpdateFpAnimatorMovementParameters()
    {
        if (player == null)
            return;

        Vector3 referenceForward = player.transform.forward;
        if (PlayerCamera.instance != null)
        {
            referenceForward = PlayerCamera.instance.GetPlanarCameraForward();
        }

        referenceForward.y = 0f;
        if (referenceForward.sqrMagnitude < 0.0001f)
            referenceForward = Vector3.forward;
        referenceForward.Normalize();

        Vector2 direction = new Vector2(referenceForward.x, referenceForward.z);

        Vector2 movement = new Vector2(horizontalInput, verticalInput);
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

    public Vector2 GetLookDelta()
    {
        Vector2 delta = Vector2.zero;

        if (Mouse.current != null)
            delta += Mouse.current.delta.ReadValue();

        if (lookFinger != null)
        {
            Vector2 pos = lookFinger.screenPosition;
            delta += (pos - lastLookFingerScreenPos) * touchLookPixelsToDegrees;
            lastLookFingerScreenPos = pos;
        }

        return delta;
    }

    public float GetLookYawStick()
    {
        if (Gamepad.current != null)
            return Gamepad.current.rightStick.x.ReadValue();
        return 0f;
    }

    public float GetLookPitchStick()
    {
        if (Gamepad.current != null)
            return Gamepad.current.rightStick.y.ReadValue();
        return 0f;
    }

    private void HandleDodgeInput()
    {
        if (dodgeInput)
        {
            dodgeInput = false;

            player.playerLocomotionManager.AttemptToPerformDodge();
        }
    }

    private void HandleSwitchMeleeWeaponInput()
    {
        if (switchMeleeWeaponInput)
        {
            switchMeleeWeaponInput = false;

            player.playerEquipmentManager.SwitchMeleeWeapon();
        }
    }

    private void HangleLightAttackInput()
    {
        if (lightAttackInput)
        {
            lightAttackInput = false;

            player.playerCombatManager.PerformWeaponBasedAction(player.playerInventoryManager.currentMeleeWeapon.lightAttack, player.playerInventoryManager.currentMeleeWeapon);
        }
            
    }

    private bool IsInsideJoystick(Finger finger)
    {
        return Vector2.Distance(finger.screenPosition, movementJoystick.joystickCenterScreenPosition) <= movementJoystick.joystickScreenRadius;
    }

    // Handle Touch Inputs
    private void HandleFingerDown(Finger touchedFinger)
    {
        // Calculate joystick input based on the position of the touched finger
        if (movementFinger == null && IsInsideJoystick(touchedFinger))
        {
            // set up the movement finger when the joystick is touched
            movementFinger = touchedFinger;

            movementJoystick.knob.anchoredPosition = touchedFinger.screenPosition - movementJoystick.joystickCenterScreenPosition;
            movementInput = movementJoystick.knob.anchoredPosition/movementJoystick.joystickScreenRadius;

            return;
        }

        if (lookFinger == null && movementFinger != touchedFinger && !IsInsideJoystick(touchedFinger))
        {
            lookFinger = touchedFinger;
            lastLookFingerScreenPos = touchedFinger.screenPosition;
            return;
        }

        // Presses the button based on the position of the touched finger
        if (Vector2.Distance(touchedFinger.screenPosition, lightAttackButton.buttonScreenPosition) <= lightAttackButton.buttonRadius && !lightAttackButton.buttonPressed)
        {
            lightAttackInput = true;
            lightAttackButton.PressButton();

            return;
        }

        if (touchedFinger.screenPosition.x >= dodgeButton.cornerPoint_1.x && touchedFinger.screenPosition.x <= dodgeButton.cornerPoint_2.x && touchedFinger.screenPosition.y >= dodgeButton.cornerPoint_1.y && touchedFinger.screenPosition.y <= dodgeButton.cornerPoint_2.y)
        {
            if (!dodgeButton.buttonPressed)
            {
                dodgeInput = true;
                dodgeButton.PressButton();
            }

            return;
        }

        if (touchedFinger.screenPosition.x >= switchMeleeWeaponButton.cornerPoint_1.x && touchedFinger.screenPosition.x <= switchMeleeWeaponButton.cornerPoint_2.x && touchedFinger.screenPosition.y >= switchMeleeWeaponButton.cornerPoint_1.y && touchedFinger.screenPosition.y <= switchMeleeWeaponButton.cornerPoint_2.y)
        {
            if (!switchMeleeWeaponButton.buttonPressed)
            {
                switchMeleeWeaponInput = true;
                switchMeleeWeaponButton.PressButton();
            }

            return;
        }
    }

    private void HandleFingerMove(Finger movedFinger)
    {
        // calculate the joystick input using the movement finger
        if (movedFinger == movementFinger)
        {
            Vector2 targetKnobPosition = movementFinger.screenPosition - movementJoystick.joystickCenterScreenPosition;

            if (targetKnobPosition.magnitude > movementJoystick.joystickScreenRadius)
            {
                movementJoystick.knob.anchoredPosition = targetKnobPosition.normalized * movementJoystick.joystickScreenRadius;
            }
            else
            {
                movementJoystick.knob.anchoredPosition = targetKnobPosition;
            }

            movementInput = movementJoystick.knob.anchoredPosition / movementJoystick.joystickScreenRadius;
        }

    }

    private void HandleFingerUp(Finger lostFinger)
    {
        if (lostFinger == movementFinger)
        {
            movementFinger = null;
            movementJoystick.knob.anchoredPosition = Vector2.zero;
            movementInput = movementJoystick.knob.anchoredPosition / movementJoystick.joystickScreenRadius;
        }

        if (lostFinger == lookFinger)
            lookFinger = null;
    }

}
