using GdUnit4;
using static GdUnit4.Assertions;

[TestSuite]
public class DeterministicRollTest
{
	[TestCase]
	public void SpecExampleGivesOnePassenger()
	{
		var riders = new[] { (0.5, 0.5), (0.7, 0.3), (0.2, 0.6) };
		AssertThat(BusLine.CountPassengers(riders)).IsEqual(1);
	}

	[TestCase]
	public void NoRidersGivesZero()
	{
		AssertThat(BusLine.CountPassengers([])).IsEqual(0);
	}
	[TestCase]
	public void SameInputsGiveSameRoll()
	{
		AssertThat(DeterministicRoll.Roll(7, 3)).IsEqual(DeterministicRoll.Roll(7, 3));
	}

	[TestCase]
	public void RollStaysInRange()
	{
		for (uint h = 1; h <= 10000; h++)
		{
			double r = DeterministicRoll.Roll(h, 1);
			AssertThat(r >= 0.0 && r < 1.0).IsTrue();
		}
	}

	[TestCase]
	public void DifferentDaysGiveDifferentRolls()
	{
		AssertThat(DeterministicRoll.Roll(7, 1)).IsNotEqual(DeterministicRoll.Roll(7, 2));
	}

	[TestCase]
	public void RollsAreRoughlyUniform()
	{
		int below = 0;
		for (uint h = 1; h <= 10000; h++)
			if (DeterministicRoll.Roll(h, 1) < 0.3) below++;
		AssertThat(below).IsBetween(2700, 3300); // ~30%
	}
}
