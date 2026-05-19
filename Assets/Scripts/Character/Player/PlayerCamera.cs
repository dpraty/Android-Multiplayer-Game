using UnityEngine;
using Cinemachine;

/// <summary>
/// DontDestroyOnLoad first-person camera: disables Cinemachine brain and snaps the main output camera to the local player's pitch pivot each frame.
/// </summary>
public class PlayerCamera : MonoBehaviour
{
    public static PlayerCamera instance;

    public CinemachineVirtualCamera vCam;
    public Camera outputCamera;

    [Header("First person")]
    [SerializeField] float lensFieldOfView = 72f;

    Transform followPivot;
    CinemachineBrain cinemachineBrain;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        vCam = GetComponent<CinemachineVirtualCamera>();
        if (vCam == null)
            vCam = GetComponentInChildren<CinemachineVirtualCamera>();

        cinemachineBrain = GetComponentInChildren<CinemachineBrain>();
        if (cinemachineBrain != null)
            outputCamera = cinemachineBrain.OutputCamera;

        if (outputCamera == null)
            outputCamera = GetComponentInChildren<Camera>();
    }

    private void Start()
    {
        DontDestroyOnLoad(gameObject);
    }

    private void LateUpdate()
    {
        if (followPivot == null || outputCamera == null)
            return;

        outputCamera.transform.SetPositionAndRotation(followPivot.position, followPivot.rotation);
    }

    /// <summary>Call for the owning player after spawn.</summary>
    public void InitializeForPlayer(PlayerFirstPersonLook firstPersonLook)
    {
        if (firstPersonLook == null || firstPersonLook.PitchPivot == null)
            return;

        followPivot = firstPersonLook.PitchPivot;

        if (vCam != null)
            vCam.enabled = false;

        if (cinemachineBrain != null)
            cinemachineBrain.enabled = false;

        if (outputCamera != null)
        {
            outputCamera.fieldOfView = lensFieldOfView;
        }
    }

    /// <summary>World forward on XZ plane from the active camera (for movement).</summary>
    public Vector3 GetPlanarCameraForward()
    {
        if (outputCamera == null)
            return Vector3.forward;

        Vector3 f = outputCamera.transform.forward;
        f.y = 0f;
        if (f.sqrMagnitude < 0.0001f)
            return Vector3.forward;
        return f.normalized;
    }

    /// <summary>World right on XZ plane from the active camera.</summary>
    public Vector3 GetPlanarCameraRight()
    {
        if (outputCamera == null)
            return Vector3.right;

        Vector3 r = outputCamera.transform.right;
        r.y = 0f;
        if (r.sqrMagnitude < 0.0001f)
            return Vector3.right;
        return r.normalized;
    }
}
