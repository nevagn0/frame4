using Frame4.Models;

namespace Frame4.StateMachine;

public static class ProcessStateMachine
{
    private static readonly Dictionary<(ProcessState, ProcessStep), ProcessState> Transitions = new()
    {
        { (ProcessState.New, ProcessStep.Accept), ProcessState.Accepted },
        { (ProcessState.Accepted, ProcessStep.Reserve), ProcessState.Reserved },
        { (ProcessState.Reserved, ProcessStep.GrantAccess), ProcessState.AccessGranted },
        { (ProcessState.AccessGranted, ProcessStep.Complete), ProcessState.Completed }
    };

    public static bool TryGetNextState(ProcessState current, ProcessStep step, out ProcessState next)
    {
        return Transitions.TryGetValue((current, step), out next);
    }
}