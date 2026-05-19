using UnityEngine;
using Unity.Netcode;

/// <summary>
/// Owner: applies mouse / stick / touch look to body yaw and pitch pivot.
/// Non-owner: smooths pitch pivot and animator AimPitch from replicated networkLookPitch.
/// </summary>
[RequireComponent(typeof(PlayerManager))]
public class PlayerFirstPersonLook : MonoBehaviour
{
    [SerializeField] float eyeHeight = 1.65f;
    [SerializeField] float minPitch = -85f;
    [SerializeField] float maxPitch = 85f;
    [SerializeField] float mouseSensitivity = 0.12f;
    [SerializeField] float stickSensitivity = 120f;
    [SerializeField] float networkPitchLerp = 12f;

    PlayerManager player;
    Transform pitchPivot;
    float pitchAngle;
    float smoothedNetworkPitch;
    bool smoothedPitchInitialized;

    public Transform PitchPivot => pitchPivot;

    public float PitchAngleDegrees => pitchAngle;

    private void Awake()
    {
        player = GetComponent<PlayerManager>();
        EnsurePitchPivot();
    }

    private void EnsurePitchPivot()
    {
        if (pitchPivot != null)
            return;

        var existing = transform.Find("CameraPitchPivot");
        if (existing != null)
        {
            pitchPivot = existing;
            return;
        }

        var go = new GameObject("CameraPitchPivot");
        pitchPivot = go.transform;
        pitchPivot.SetParent(transform, false);
        pitchPivot.localPosition = new Vector3(0f, eyeHeight, 0f);
        pitchPivot.localRotation = Quaternion.identity;
    }

    private void OnEnable()
    {
        EnsurePitchPivot();
    }

    private void LateUpdate()
    {
        if (player == null || !player.IsSpawned)
            return;

        if (player.IsOwner)
        {
            ApplyOwnerLook();
            float pitchNorm = Mathf.InverseLerp(minPitch, maxPitch, pitchAngle);
            player.characterNetworkManager.networkLookPitch.Value = pitchNorm;
            player.characterAnimatorManager.UpdateAnimatorAimPitch(pitchAngle);
        }
        else
        {
            if (!smoothedPitchInitialized)
            {
                smoothedNetworkPitch = player.characterNetworkManager.networkLookPitch.Value;
                smoothedPitchInitialized = true;
            }

            smoothedNetworkPitch = Mathf.Lerp(
                smoothedNetworkPitch,
                player.characterNetworkManager.networkLookPitch.Value,
                1f - Mathf.Exp(-networkPitchLerp * Time.deltaTime));

            float remotePitch = Mathf.Lerp(minPitch, maxPitch, smoothedNetworkPitch);
            pitchAngle = remotePitch;
            if (pitchPivot != null)
                pitchPivot.localRotation = Quaternion.Euler(pitchAngle, 0f, 0f);

            player.characterAnimatorManager.UpdateAnimatorAimPitch(remotePitch);
        }
    }

    private void ApplyOwnerLook()
    {
        if (pitchPivot == null)
            EnsurePitchPivot();

        pitchPivot.localPosition = new Vector3(0f, eyeHeight, 0f);

        float sens = mouseSensitivity * Mathf.Clamp(player.lookSensitivityMultiplier, 0f, 2f);
        Vector2 look = PlayerInputManager.instance != null
            ? PlayerInputManager.instance.GetLookDelta()
            : Vector2.zero;

        float yawStick = PlayerInputManager.instance != null ? PlayerInputManager.instance.GetLookYawStick() : 0f;
        float pitchStick = PlayerInputManager.instance != null ? PlayerInputManager.instance.GetLookPitchStick() : 0f;

        float yawDelta = look.x * sens + yawStick * stickSensitivity * Time.deltaTime;
        float pitchDelta = -(look.y * sens + pitchStick * stickSensitivity * Time.deltaTime);

        if (Mathf.Abs(yawDelta) > 0.0001f)
            transform.Rotate(0f, yawDelta, 0f, Space.World);

        pitchAngle += pitchDelta;
        pitchAngle = Mathf.Clamp(pitchAngle, minPitch, maxPitch);
        pitchPivot.localRotation = Quaternion.Euler(pitchAngle, 0f, 0f);
    }
}
