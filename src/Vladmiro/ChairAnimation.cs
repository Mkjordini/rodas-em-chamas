using System;
using Microsoft.Xna.Framework;

namespace Vladmiro;

internal sealed class ChairAnimation
{
    private float pushPhase;

    public float WheelAngle { get; private set; }

    public void Update(
        float signedTravel,
        float wheelRadius,
        float pushDistance,
        bool isPropelling)
    {
        float radius = MathF.Max(wheelRadius, 1f);
        WheelAngle = MathHelper.WrapAngle(WheelAngle + signedTravel / radius);

        if (isPropelling && signedTravel > 0f)
        {
            pushPhase += signedTravel / MathF.Max(pushDistance, 1f);
            pushPhase -= MathF.Floor(pushPhase);
        }
    }

    // Fase de força com a mão no aro, seguida de retorno por dentro.
    // Os ângulos e o raio usam o espaço local do sprite.
    public Vector2 GetHandPosition(
        Vector2 wheelCenter,
        float pushRimRadius,
        float startAngle,
        float endAngle,
        float armPhaseOffset = 0f)
    {
        float phase = pushPhase + armPhaseOffset;
        phase -= MathF.Floor(phase);
        const float pushPortion = 0.60f;

        bool pushing = phase < pushPortion;
        float t = pushing
            ? phase / pushPortion
            : (phase - pushPortion) / (1f - pushPortion);

        float smooth = t * t * (3f - 2f * t);
        float angle = pushing
            ? MathHelper.Lerp(startAngle, endAngle, smooth)
            : MathHelper.Lerp(endAngle, startAngle, smooth);

        float radius = pushing
            ? pushRimRadius
            : pushRimRadius * (1f - 0.22f * MathF.Sin(MathHelper.Pi * t));

        return wheelCenter + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
    }

    // Retorna o cotovelo e a posição final da mão.
    // bendSign escolhe o lado em que o cotovelo dobra: +1 ou -1.
    public static (Vector2 Elbow, Vector2 Hand) SolveArm(
        Vector2 shoulder,
        Vector2 handTarget,
        float upperArmLength,
        float forearmLength,
        float bendSign)
    {
        Vector2 delta = handTarget - shoulder;
        float rawDistance = delta.Length();
        Vector2 axis = rawDistance > 0.001f
            ? delta / rawDistance
            : Vector2.UnitX;

        float minDistance = MathF.Abs(upperArmLength - forearmLength) + 0.001f;
        float maxDistance = upperArmLength + forearmLength - 0.001f;
        float distance = Math.Clamp(rawDistance, minDistance, maxDistance);

        float along = (upperArmLength * upperArmLength
            - forearmLength * forearmLength
            + distance * distance) / (2f * distance);

        float height = MathF.Sqrt(MathF.Max(
            0f, upperArmLength * upperArmLength - along * along));

        Vector2 perpendicular = new(-axis.Y, axis.X);
        Vector2 elbow = shoulder + axis * along + perpendicular * height * bendSign;
        Vector2 hand = shoulder + axis * distance;
        return (elbow, hand);
    }
}
