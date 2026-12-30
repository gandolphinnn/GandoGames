/* using static Api.Common.Pankov;

namespace Api.Common;

internal sealed class PankovBot
{
	private readonly double distrust, cockiness, consistency, aggression;

	public PankovBot(string id)
	{
		// Same base-36 seed and linear congruential generator as the original bot.
		uint seed = 0;
		foreach (char c in id)
			seed = unchecked(seed * 36 + (uint)(char.IsAsciiDigit(c) ? c - '0' : char.ToUpperInvariant(c) - 'A' + 10));
		double Next()
		{
			seed = unchecked(1664525 * seed + 1013904223);
			return seed / 4294967296d;
		}
		distrust = Next();
		cockiness = Next();
		consistency = Next();
		aggression = Next();
	}

	internal bool Challenge(PankovTurn turn)
	{
		double risk = 1 - SuccessProbability(turn.Declaration, turn.BeatedRoll ?? RollValue.R31);
		return Random.Shared.NextDouble() < (distrust * risk + 1 - risk * cockiness) / 2;
	}

	internal RollValue Declare(RollValue roll, RollValue[] valid)
	{
		if (valid.Contains(roll) && GetRank(roll) >= Math.Round(cockiness * 4)) return roll;
		RollValue[] choices = valid.Where(v => GetRank(v) >= GetRank(roll)).ToArray();
		double[] weights = choices.Select((choice, i) =>
		{
			double distance = i / (double)Math.Max(1, choices.Length - 1);
			double cautious = Math.Pow(1 - distance, 1 + consistency * 4);
			double bold = Math.Pow(distance, 1 + (1 - aggression) * 4);
			return Math.Max(SuccessProbability(choice, roll), 0.01)
				* Math.Max((1 - aggression) * cautious + aggression * bold, 0.01);
		}).ToArray();
		double draw = Random.Shared.NextDouble() * weights.Sum();
		for (int i = 0; i < weights.Length; i++)
			if ((draw -= weights[i]) <= 0) return choices[i];
		return choices[^1];
	}
}
 */