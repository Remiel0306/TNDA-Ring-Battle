using UnityEngine;

/// <summary>
/// Camera shake for paddle hits and a stronger punch for power shots.
/// </summary>
public class RingCameraShake : MonoBehaviour
{
    public float amplitude = 0.08f;
    public float duration = 0.12f;
    public float powerAmplitude = 0.2f;
    public float powerDuration = 0.22f;

    Vector3 restPosition;
    float shakeUntil;
    float shakeDuration;
    float shakeAmplitude;
    bool powerShake;
    bool restReady;

    void OnEnable()
    {
        restPosition = transform.localPosition;
        restReady = true;
    }

    public void Shake()
    {
        BeginShake(amplitude, duration, false);
    }

    public void ShakePower()
    {
        BeginShake(powerAmplitude, powerDuration, true);
    }

    void BeginShake(float nextAmplitude, float nextDuration, bool power)
    {
        if (!RingMenu.ShakeEnabled) return;
        if (!restReady)
        {
            restPosition = transform.localPosition;
            restReady = true;
        }

        // Keep a stronger power punch if a light paddle shake starts in the same moment.
        if (!power && powerShake && Time.time < shakeUntil)
        {
            return;
        }

        shakeAmplitude = nextAmplitude;
        shakeDuration = Mathf.Max(0.02f, nextDuration);
        shakeUntil = Time.time + shakeDuration;
        powerShake = power;
    }

    public void StopShake()
    {
        shakeUntil = 0;
        powerShake = false;
        if (restReady) transform.localPosition = restPosition;
    }

    void LateUpdate()
    {
        if (!RingMenu.ShakeEnabled) return;
        if (!restReady)
        {
            return;
        }

        if (Time.time >= shakeUntil)
        {
            transform.localPosition = restPosition;
            powerShake = false;
            return;
        }

        float fade = (shakeUntil - Time.time) / shakeDuration;
        Vector3 offset;
        if (powerShake)
        {
            // A short directional punch, then a heavier rattle.
            float punch = Mathf.Sin(fade * Mathf.PI);
            offset = new Vector3(
                Mathf.Sin(Time.time * 78f) * shakeAmplitude * fade,
                punch * shakeAmplitude * 0.85f,
                0f);
        }
        else
        {
            Vector2 light = Random.insideUnitCircle * shakeAmplitude * fade;
            offset = new Vector3(light.x, light.y, 0f);
        }

        transform.localPosition = restPosition + offset;
    }
}
