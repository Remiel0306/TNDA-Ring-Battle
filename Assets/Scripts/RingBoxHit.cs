using UnityEngine;

/// <summary>
/// Planar box hit test for goals and paddles.
/// </summary>
public static class RingBoxHit
{
    public static bool TryHit(Transform box, ref Vector3 ballPosition, float ballRadius, ref Vector3 ballVelocity)
    {
        if (box == null)
        {
            return false;
        }

        Vector3 scale = box.lossyScale;
        Vector3 local = box.InverseTransformPoint(ballPosition);
        float closestX = Mathf.Clamp(local.x, -0.5f, 0.5f);
        float closestZ = Mathf.Clamp(local.z, -0.5f, 0.5f);
        Vector3 closestWorld = box.TransformPoint(new Vector3(closestX, local.y, closestZ));

        Vector3 delta = ballPosition - closestWorld;
        delta.y = 0f;
        float distance = delta.magnitude;

        bool centerInside = Mathf.Abs(local.x) <= 0.5f && Mathf.Abs(local.z) <= 0.5f;
        if (!centerInside && distance >= ballRadius)
        {
            return false;
        }

        Vector3 normal;
        if (centerInside || distance < 0.0001f)
        {
            float pushX = (0.5f - Mathf.Abs(local.x)) * Mathf.Abs(scale.x);
            float pushZ = (0.5f - Mathf.Abs(local.z)) * Mathf.Abs(scale.z);
            if (pushX < pushZ)
            {
                normal = box.right * Mathf.Sign(local.x == 0f ? 1f : local.x);
            }
            else
            {
                normal = box.forward * Mathf.Sign(local.z == 0f ? 1f : local.z);
            }
        }
        else
        {
            normal = delta / distance;
        }

        normal.y = 0f;
        if (normal.sqrMagnitude < 0.0001f)
        {
            normal = box.forward;
        }

        normal.Normalize();
        float penetration = centerInside ? ballRadius : ballRadius - distance;
        ballPosition += normal * (penetration + 0.001f);
        ballVelocity = Vector3.Reflect(ballVelocity, normal);
        ballVelocity.y = 0f;
        return true;
    }

    public static bool Overlaps(Transform box, Vector3 ballPosition, float ballRadius)
    {
        if (box == null)
        {
            return false;
        }

        Vector3 local = box.InverseTransformPoint(ballPosition);
        float closestX = Mathf.Clamp(local.x, -0.5f, 0.5f);
        float closestZ = Mathf.Clamp(local.z, -0.5f, 0.5f);
        Vector3 closestWorld = box.TransformPoint(new Vector3(closestX, local.y, closestZ));
        Vector3 delta = ballPosition - closestWorld;
        delta.y = 0f;
        bool centerInside = Mathf.Abs(local.x) <= 0.5f && Mathf.Abs(local.z) <= 0.5f;
        return centerInside || delta.magnitude < ballRadius;
    }

    // Paddles sit slightly inside the wall. A ball that crosses the inner face
    // can get trapped in that gap, so push it back to the front of the paddle.
    public static bool ReleaseBehind(Transform box, ref Vector3 ballPosition, float ballRadius, ref Vector3 ballVelocity)
    {
        if (box == null)
        {
            return false;
        }

        Vector3 outward = box.forward;
        outward.y = 0f;
        Vector3 right = box.right;
        right.y = 0f;
        if (outward.sqrMagnitude < 0.0001f || right.sqrMagnitude < 0.0001f)
        {
            return false;
        }

        outward.Normalize();
        right.Normalize();

        Vector3 offset = ballPosition - box.position;
        offset.y = 0f;
        float halfWidth = Mathf.Abs(box.lossyScale.x) * 0.5f;
        float halfThickness = Mathf.Abs(box.lossyScale.z) * 0.5f;
        if (Mathf.Abs(Vector3.Dot(offset, right)) > halfWidth)
        {
            return false;
        }

        float along = Vector3.Dot(offset, outward);
        if (along <= -halfThickness)
        {
            return false;
        }

        float targetAlong = -halfThickness - ballRadius - 0.002f;
        ballPosition += outward * (targetAlong - along);
        if (Vector3.Dot(ballVelocity, outward) > 0f)
        {
            ballVelocity = Vector3.Reflect(ballVelocity, -outward);
            ballVelocity.y = 0f;
        }

        return true;
    }
}
