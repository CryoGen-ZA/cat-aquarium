using UnityEngine;
var cycle = Object.FindAnyObjectByType<CatQuarium.Environment.Day.DayCycle>();
int day = cycle.Day;
cycle.Restore(day, cycle.Length - 0.5f);
await Wait.Until(() => cycle.IsNight, 5000);
cycle.RequestEndDay();
await Wait.Until(() => cycle.Day == day + 1, 5000);
return "now day " + cycle.Day;
