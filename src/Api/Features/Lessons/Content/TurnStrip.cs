using static Api.Features.Lessons.Say;

namespace Api.Features.Lessons.Content;

internal static class TurnStrip
{
    public static Strip Start(Turn turn)
    {
        var range = turn.Shooting.Attack.Weapon.Range * 3 / 4;
        var enemy = Math.Max(range + turn.Walk, turn.Gap) + 2;
        var near = enemy - range;
        var middle = enemy + 2;

        return new(middle + 2,
        [
            new(Mark.Holder, turn.Holder.Name, near - turn.Walk),
            new(Mark.Fighter, turn.Fighter.Name, enemy - turn.Gap),
            new(Mark.Enemy, turn.Enemy.Name, enemy),
            new(Mark.NearObjective, T("Near objective", "Objetivo cercano"), near),
            new(Mark.MiddleObjective, T("Middle objective", "Objetivo del centro"), middle),
        ]);
    }

    public static Strip TakeObjective(Strip strip) => Move(strip, Mark.Holder, At(strip, Mark.NearObjective));

    public static Strip MoveUp(Strip strip, Turn turn) => Move(strip, Mark.Fighter, At(strip, Mark.Fighter) + turn.Fighter.Stats.Move);

    public static Strip Charge(Strip strip) => Move(strip, Mark.Fighter, At(strip, Mark.Enemy));

    public static Strip TakeMiddle(Strip strip) => Move(strip, Mark.Fighter, At(strip, Mark.MiddleObjective));

    public static Strip Still(Strip strip) => strip with
    {
        Spots = [.. strip.Spots.Select(s => s.From is null ? s : s with { From = null })],
    };

    public static Strip MeasureToEnemy(Strip strip, Mark from) => strip with
    {
        Measure = new(from, Mark.Enemy, At(strip, Mark.Enemy) - At(strip, from)),
    };

    public static Strip AfterLosses(Strip strip, Turn turn, int? fallen) => fallen == turn.Enemy.Models
        ? strip with { Spots = [.. strip.Spots.Select(s => s.Mark == Mark.Enemy ? s with { Gone = true } : s)] }
        : strip;

    private static int At(Strip strip, Mark mark) => strip.Spots.Single(s => s.Mark == mark).At;

    private static Strip Move(Strip strip, Mark mark, int to) => strip with
    {
        Spots = [.. strip.Spots.Select(s => s.Mark == mark ? s with { At = to, From = s.At } : s)],
    };
}
