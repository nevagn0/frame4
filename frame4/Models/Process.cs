namespace Frame4.Models;

public class Process
{
    public string ProcessKey { get; init; }
    public ProcessState CurrentState { get; set; } = ProcessState.New;
    public HashSet<string> ProcessedEvents { get; init; } = new();

    public Process(string processKey) => ProcessKey = processKey;
}