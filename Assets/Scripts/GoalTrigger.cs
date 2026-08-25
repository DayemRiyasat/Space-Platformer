using UnityEngine;

// End of the course.
public class GoalTrigger : MonoBehaviour
{
    bool finished;

    void OnTriggerEnter(Collider other)
    {
        if (finished || !other.CompareTag("Player")) return;

        finished = true;
        GameEvents.RaiseFinished();
    }
}
