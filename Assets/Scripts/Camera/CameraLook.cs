using UnityEngine;
using UnityEngine.InputSystem;

public class CameraLook : MonoBehaviour
{
    [Header("Configuración")]

    [Space(10)]

    [SerializeField] private float touchDegreesPerScreen = 180f; // grados que gira la cámara al arrastrar el ancho completo de la pantalla
    [SerializeField] private float gyroSensitivity = 1f;
    [SerializeField] private float verticalClamp = 80f; // límite de mirar arriba/abajo

    [Header("Detección de agitación")]

    [Space(10)]

    //[SerializeField] private GameObject agitationDetector;

    private float rotationX; // rotación vertical acumulada
    private float rotationY; // rotación horizontal acumulada
    private AttitudeSensor attitude;
    private Quaternion lastFrameAttitude;
    private bool gyroInitialized = false;

    private void Start()
    {
        SyncRotationFromTransform();

        attitude = AttitudeSensor.current;
        if (attitude != null)
            InputSystem.EnableDevice(attitude);
    }

    private void OnDestroy()
    {
        if (attitude != null && attitude.added)
            InputSystem.DisableDevice(attitude);
    }

    private void Update()
    {
        int controlMode = SettingsManager.Instance.CurrentSettings.controlMode;

        if (controlMode == 0)
            HandleTouch();
        else
            HandleGyro();

        DetectAgitation();
    }

    // Toma la rotación actual de la cámara como punto de partida (evita saltos al volver del giroscopio)
    private void SyncRotationFromTransform()
    {
        Vector3 euler = transform.eulerAngles;
        rotationX = euler.x > 180f ? euler.x - 360f : euler.x;
        rotationY = euler.y;
    }

    private void HandleTouch()
    {
        // Pointer cubre el táctil en el móvil y el ratón en el editor
        Pointer pointer = Pointer.current;
        if (pointer == null || !pointer.press.isPressed) return;

        if (pointer.press.wasPressedThisFrame)
        {
            SyncRotationFromTransform();
            return;
        }

        Vector2 delta = pointer.delta.ReadValue();
        float degreesPerPixel = touchDegreesPerScreen / Screen.width; // independiente de la resolución

        rotationY += delta.x * degreesPerPixel;
        rotationX -= delta.y * degreesPerPixel;
        rotationX = Mathf.Clamp(rotationX, -verticalClamp, verticalClamp);

        transform.rotation = Quaternion.Euler(rotationX, rotationY, 0f);
    }

    private void HandleGyro()
    {
        if (attitude == null) return;

        Quaternion raw = attitude.attitude.ReadValue();

        // Convierte la rotación del giroscopio al sistema de coordenadas de Unity
        Quaternion gyroRotation = new Quaternion(raw.x, raw.y, -raw.z, -raw.w);

        // Corrección de ejes para que funcione en orientación horizontal
        Quaternion correction = Quaternion.Euler(90f, 0f, 0f);
        Quaternion target = correction * gyroRotation;

        // --- Clamp del eje X ---
        Vector3 targetEuler = target.eulerAngles;
        float x = targetEuler.x;
        if (x > 180f) x -= 360f; // pasa de 0..360 a -180..180 para poder clampear bien

        x = Mathf.Clamp(x, -verticalClamp, verticalClamp);
        targetEuler.x = x;
        targetEuler.z = 0f; // evita roll no deseado

        target = Quaternion.Euler(targetEuler);
        // -----------------------

        transform.rotation = Quaternion.Slerp(transform.rotation, target, Time.deltaTime * gyroSensitivity);
    }

    private void DetectAgitation()
    {
        if (attitude == null) return;

        Quaternion current = attitude.attitude.ReadValue();

        if (!gyroInitialized)
        {
            lastFrameAttitude = current;
            gyroInitialized = true;
            return;
        }

        float delta = Quaternion.Angle(current, lastFrameAttitude);
        //agitationDetector.SetActive(false);

        if (delta > SettingsManager.Instance.CurrentSettings.agitationThreshold)
        {
            MetricsManager.Instance.RegisterAgitation(delta);
            //agitationDetector.SetActive(true);
        }

        lastFrameAttitude = current;
    }
}
