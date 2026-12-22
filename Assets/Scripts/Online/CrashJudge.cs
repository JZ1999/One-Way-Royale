/// <summary>
/// Decides how an online match ends from the moments both runners crashed, read on the clock both devices share.
/// Both devices judge the same two numbers, so both always show the same result, a tie included.
/// The one still running confirms it survived (MatchMessage.Survived) once the tie margin is over, so the one who
/// crashed is never left guessing whether the rival's crash is still on its way.
/// </summary>
public sealed class CrashJudge
{
    /// <summary>
    /// Crashes this close are a tie (Alejandro, 2026-12-21: both see the same tie). Wider than the error between the two
    /// clocks (a few hundredths) plus a slow frame; narrow enough that a fall the player clearly saw first is not a tie.
    /// </summary>
    public const double TieSeconds = 0.25;

    public enum Verdict { Pending, Win, Lose, Tie }

    double mine = -1, rivals = -1;
    bool rivalSurvived;

    public bool ICrashed => mine >= 0;

    public void MyCrash(double at) { if (mine < 0) mine = at; }

    public void RivalCrash(double at) { if (rivals < 0) rivals = at; }

    public void RivalSurvived() => rivalSurvived = true;

    /// <param name="now">The shared clock now.</param>
    public Verdict Judge(double now)
    {
        if (mine >= 0 && rivals >= 0)
        {
            double gap = mine - rivals;
            if (System.Math.Abs(gap) <= TieSeconds) return Verdict.Tie;
            return gap < 0 ? Verdict.Lose : Verdict.Win;
        }
        if (mine >= 0) return rivalSurvived ? Verdict.Lose : Verdict.Pending;
        if (rivals >= 0 && now > rivals + TieSeconds) return Verdict.Win;   // still running past the margin
        return Verdict.Pending;
    }
}
