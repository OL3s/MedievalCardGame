using Godot;

namespace MedievalCardGame.Systems;

public static class ChoiceLayoutResolver
{
    public const int ArrowKeyChoiceLimit = 4;

    public static IReadOnlyList<Vector2> CalculateDirections(int choiceCount)
    {
        if (choiceCount <= 0)
        {
            return Array.Empty<Vector2>();
        }

        float startAngle = choiceCount == 2 ? Mathf.Pi : -Mathf.Pi / 2.0f;
        float angleStep = Mathf.Tau / choiceCount;
        Vector2[] directions = new Vector2[choiceCount];

        for (int index = 0; index < choiceCount; index++)
        {
            directions[index] = Vector2.FromAngle(startAngle + angleStep * index);
        }

        return directions;
    }

    public static int FindClosestChoice(Vector2 dragOffset, IReadOnlyList<Vector2> directions)
    {
        if (dragOffset.IsZeroApprox() || directions.Count == 0)
        {
            return -1;
        }

        Vector2 normalizedOffset = dragOffset.Normalized();
        int closestIndex = 0;
        float closestDot = float.NegativeInfinity;

        for (int index = 0; index < directions.Count; index++)
        {
            float dot = normalizedOffset.Dot(directions[index]);
            if (dot > closestDot)
            {
                closestDot = dot;
                closestIndex = index;
            }
        }

        return closestIndex;
    }

    public static string GetDirectionName(Vector2 direction)
    {
        if (Mathf.Abs(direction.X) > Mathf.Abs(direction.Y))
        {
            return direction.X < 0.0f ? "LEFT" : "RIGHT";
        }

        return direction.Y < 0.0f ? "UP" : "DOWN";
    }
}
