using BullerStudio.Services;

var clock = new LocalPageTransitionClock();
if (clock.Begin(1, 2, 0, true) || clock.Active) throw new Exception("Instant transition became active.");
if (!clock.Begin(1, 2, 1, true) || !clock.Active || clock.Progress != 0) throw new Exception("Timed transition did not start.");
if (clock.Advance(.4) || clock.Progress != .4) throw new Exception("Clock advanced incorrectly.");
if (!clock.Advance(.6) || clock.Active) throw new Exception("Clock completed at the wrong boundary.");
if (!clock.Begin(2, 3, 1, true) || clock.Advance(.2)) throw new Exception("Clock completed too early.");
clock.Begin(2, 3, 1, true);
clock.Advance(.2);
clock.Cancel();
if (clock.Active || clock.Progress != 1) throw new Exception("Cancellation left a transition active.");
Console.WriteLine("LOCAL_PAGE_TRANSITION_CLOCK_OK");
