using System.Threading.Tasks;
using UnityEngine;

/// <summary>Waiting inside async code, frame by frame: Task.Delay needs a timer thread, which browsers do not have.</summary>
public static class FrameWait
{
    public static async Task Seconds(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) await Task.Yield();
    }

    /// <summary>Waits for the task, at most this long. True if it finished; a failure of the task is thrown here.</summary>
    public static async Task<bool> For(Task task, float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!task.IsCompleted && Time.realtimeSinceStartup < end) await Task.Yield();
        if (!task.IsCompleted) return false;
        await task;
        return true;
    }
}
